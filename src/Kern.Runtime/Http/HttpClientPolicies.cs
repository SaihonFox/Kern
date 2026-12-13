using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Kern.Binding.Attributes;
using Kern.Runtime.Cache;
using Kern.Runtime.Time;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Http;

public sealed partial class KernHttpClient
{
	private int _attempts = 1;
	private int _delay;
	private KernCache? _cache;
	private readonly List<KValue> _beforeSend = [];
	private readonly List<KValue> _afterReceive = [];

	internal void Retry(int attempts, KernDuration delay)
	{
		if (attempts < 1 || delay.Milliseconds is < 0 or > int.MaxValue)
			throw new KernPanic("http_client.retry: нужно положительное число попыток и задержка от 0 до 2147483647 мс");
		_attempts = attempts;
		_delay = (int)delay.Milliseconds;
	}

	internal void BeforeSend(KValue callback) => _beforeSend.Add(callback);
	internal void AfterReceive(KValue callback) => _afterReceive.Add(callback);

	internal void CacheResponses(int capacity, KernDuration ttl) =>
		_cache = new KernCache(capacity, ttl.Milliseconds, "lru");

	internal void ClearCache() => _cache?.Clear();

	// Колбэки Kern вызываем только на потоке VM. Фоновая отправка получает снимок заголовков.
	internal (IReadOnlyDictionary<string, string> Headers, HttpClientPolicy Policy) Prepare(
		Interpreter interpreter, string method, string url)
	{
		var headers = new Dictionary<string, string>(_headers, StringComparer.OrdinalIgnoreCase);
		if (_beforeSend.Count > 0)
		{
			var values = new KDict();
			foreach (var pair in headers)
				values.Set(KValue.Str(pair.Key), KValue.Str(pair.Value));

			foreach (var callback in _beforeSend.ToArray())
				interpreter.RunValue(callback, KValue.Str(method), KValue.Str(url), KValue.Obj(values));

			headers.Clear();
			foreach (var pair in values.Items)
			{
				if (pair.Key.Kind != ValueKind.Str || pair.Value.Kind != ValueKind.Str)
					throw new KernPanic("http_client.before_send: нужны строковые имена и значения заголовков");
				headers[pair.Key.AsStr] = pair.Value.AsStr;
			}
		}

		bool read = method == "GET";
		var policy = new HttpClientPolicy(read ? _attempts : 1, _delay, [.. _afterReceive],
			_cache, read && headers.Count == 0 ? url : null);
		return (headers, policy);
	}
}

internal sealed class HttpClientPolicy(int attempts, int delay, KValue[] callbacks, KernCache? cache, string? url)
{
	// Запросы для публичного кеша не должны использовать cookies общего клиента.
	private static readonly HttpClient PublicClient = new(new HttpClientHandler { UseProxy = false, UseCookies = false })
	{
		Timeout = TimeSpan.FromSeconds(30),
	};

	private sealed record Cached(KernHttpReply Reply, long ExpiresAt);

	private KernCache.Load? _load;
	private readonly KValue _key = url is null ? KValue.Nil : KValue.Str(url);

	internal static HttpClientPolicy Default { get; } = new(1, 0, [], null, null);

	internal KernHttpReply Transform(Interpreter interpreter, KernHttpReply reply)
	{
		foreach (var callback in callbacks)
		{
			KValue text = interpreter.RunValue(callback, KValue.Obj(new KNativeBox(reply)));
			if (text.Kind != ValueKind.Str)
				throw new KernPanic("http_client.after_receive: ожидалась строка ответа");
			reply = new KernHttpReply(reply.Status, text.AsStr, reply.Headers);
		}
		return reply;
	}

	internal async Task<KernHttpReply> Send(string method, string address, string? body,
		IReadOnlyDictionary<string, string>? headers, Func<bool> canceled)
	{
		bool canCache = cache is not null && url is not null && Uri.TryCreate(url, UriKind.Absolute, out var uri)
			&& uri.UserInfo.Length == 0;
		if (canCache)
		{
			_load = cache!.BeginLoad(_key, out KValue found);
			if (_load is null && found.Ref is Cached cached)
			{
				if (cached.ExpiresAt > Environment.TickCount64)
					return cached.Reply;
				cache.Remove(_key);
				_load = cache.BeginLoad(_key, out _);
			}
		}

		try
		{
			for (int attempt = 1; ; attempt++)
			{
				if (canceled())
					throw new TaskCanceledException();
				try
				{
					using var request = new HttpRequestMessage(new HttpMethod(method), address);
					if (body is not null)
						request.Content = new StringContent(body, Encoding.UTF8, "application/json");
					if (headers is not null)
						foreach (var (name, value) in headers)
							request.Headers.TryAddWithoutValidation(name, value);

					var sender = canCache ? PublicClient : HttpApi.Shared;
					using var response = await sender.SendAsync(request).ConfigureAwait(false);
					if (attempt >= attempts || !Retryable(response))
					{
						string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
						var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
						foreach (var pair in response.Headers.Concat(response.Content.Headers))
							fields[pair.Key] = string.Join(", ", pair.Value);
						var reply = new KernHttpReply((int)response.StatusCode, text, fields);
						if (_load is not null && !canceled() && FreshFor(response) is { } lifetime)
							cache!.FinishLoad(_key, _load, KValue.Obj(new Cached(reply, Environment.TickCount64 + lifetime)));
						if (method != "GET" && response.IsSuccessStatusCode)
							cache?.Clear();
						return reply;
					}
				}
				catch (Exception error) when (attempt < attempts && error is HttpRequestException or TaskCanceledException)
				{
					// Для GET временный сбой допускает повторную отправку.
				}
				await Task.Delay(delay).ConfigureAwait(false);
			}
		}
		finally
		{
			if (_load is not null)
				cache!.AbortLoad(_key, _load);
		}
	}

	private bool Retryable(HttpResponseMessage response)
	{
		if ((int)response.StatusCode is not (408 or 429 or 500 or 502 or 503 or 504))
			return false;
		RetryConditionHeaderValue? retry = response.Headers.RetryAfter;
		TimeSpan? minimum = retry?.Delta ?? retry?.Date - DateTimeOffset.UtcNow;
		// Если сервер просит подождать дольше настроенной задержки, отказываемся от повтора.
		return minimum is null || minimum.Value.TotalMilliseconds <= delay;
	}

	private static long? FreshFor(HttpResponseMessage response)
	{
		if (response.StatusCode != HttpStatusCode.OK ||
			response.Headers.CacheControl is not { Public: true, NoStore: false, Private: false, NoCache: false, MaxAge: { } max } ||
			response.Headers.Contains("Set-Cookie") || response.Headers.Vary.Count != 0)
			return null;
		double age = System.Math.Max(response.Headers.Age?.TotalMilliseconds ?? 0,
			(DateTimeOffset.UtcNow - (response.Headers.Date ?? DateTimeOffset.UtcNow)).TotalMilliseconds);
		double remaining = max.TotalMilliseconds - age;
		return remaining >= 1 ? (long)remaining : null;
	}
}

public static partial class HttpClientApi
{
	/// <summary>Число попыток GET с учётом первой и пауза между ними. Остальные методы не повторяются.</summary>
	[KernMember]
	public static void Retry(KNativeBox self, int attempts, KernDuration delay) => Require(self).Retry(attempts, delay);

	/// <summary>Перед отправкой обработчик получает метод, URL и изменяемый словарь заголовков одного запроса.</summary>
	[KernMember]
	public static void BeforeSend(KNativeBox self, [KernParameterType("fun(str,str,dict<str,str>)->void")] KValue callback) =>
		Require(self).BeforeSend(callback);

	/// <summary>Преобразовать тело ответа до разбора. Обработчики вызываются в порядке регистрации.</summary>
	[KernMember]
	public static void AfterReceive(KNativeBox self, [KernParameterType("fun(http_reply)->str")] KValue callback) =>
		Require(self).AfterReceive(callback);

	/// <summary>Кеш GET без пользовательских заголовков. Нужен ответ 200 с public и max-age без Vary и Set-Cookie.</summary>
	[KernMember]
	public static void CacheResponses(KNativeBox self, int capacity, KernDuration ttl) =>
		Require(self).CacheResponses(capacity, ttl);

	/// <summary>Сбросить сохранённые ответы этого клиента.</summary>
	[KernMember]
	public static void ClearCache(KNativeBox self) => Require(self).ClearCache();
}
