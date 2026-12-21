using System.Globalization;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using Kern.Binding.Attributes;
using Kern.Lib.Backend.Http;
using Kern.Vm.Execution;

namespace Kern.Lib.Backend.Middleware;

public static partial class MiddlewareApi
{
	/// <summary>Общий лимит для серверов с одинаковым префиксом. Redis без AUTH и TLS в доверенной сети.</summary>
	[KernStatic]
	[KernName("rate_limit_redis")]
	public static KernMiddleware RateLimitRedis(string host, int port, string prefix, int max, int seconds)
	{
		if (string.IsNullOrWhiteSpace(host) || port is < 1 or > 65535 || string.IsNullOrWhiteSpace(prefix))
			throw new KernPanic("middleware.rate_limit_redis: нужны хост, порт 1..65535 и непустой префикс");
		if (max < 1 || seconds < 1)
			throw new KernPanic("middleware.rate_limit_redis: лимит и длительность окна должны быть положительными");

		return CreateRedisLimit(prefix, max, seconds, new RedisEndpoint(host, port));
	}

	/// <summary>
	/// Общий лимит через Redis по URL <c>redis://[user:password@]host[:port][/db]</c>
	/// или <c>rediss://...</c> с TLS и проверкой сертификата.
	/// </summary>
	[KernStatic]
	[KernName("rate_limit_redis")]
	public static KernMiddleware RateLimitRedis(string url, string prefix, int max, int seconds)
	{
		if (string.IsNullOrWhiteSpace(prefix))
			throw new KernPanic("middleware.rate_limit_redis: нужен непустой префикс");
		if (max < 1 || seconds < 1)
			throw new KernPanic("middleware.rate_limit_redis: лимит и длительность окна должны быть положительными");

		return CreateRedisLimit(prefix, max, seconds, ParseRedisUrl(url));
	}

	private static KernMiddleware CreateRedisLimit(string prefix, int max, int seconds, RedisEndpoint endpoint)
	{
		return new KernMiddleware((ctx, next) =>
		{
			int retry;
			try
			{
				string key = FormattableString.Invariant($"kern:limit:{prefix.Length}:{prefix}:{ctx.Ip}");
				using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
				retry = CheckLimitAsync(endpoint, key, max, seconds, deadline.Token).GetAwaiter().GetResult();
			}
			catch (Exception e) when (IsRedisUnavailable(e))
			{
				// После потери ответа нельзя повторять INCR: запрос мог быть уже учтён.
				return KernRes.Error(503, "проверка лимита запросов недоступна");
			}
			return retry == 0 ? next.Next() : KernRes.Error(429, "слишком много запросов")
				.WithHeader("Retry-After", retry.ToString(CultureInfo.InvariantCulture));
		});
	}

	private static bool IsRedisUnavailable(Exception exception) =>
		exception is IOException or SocketException or OperationCanceledException or ArgumentException or
			AuthenticationException or CryptographicException;

	private static RedisEndpoint ParseRedisUrl(string url)
	{
		if (string.IsNullOrWhiteSpace(url) ||
			!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ||
			uri.Scheme is not ("redis" or "rediss"))
			throw new KernPanic(
				"middleware.rate_limit_redis: ожидается URL вида redis://[user:password@]host[:port][/db] или rediss://...");
		string host = uri.DnsSafeHost;
		if (string.IsNullOrWhiteSpace(host) || uri.Query.Length > 0 || uri.Fragment.Length > 0)
			throw new KernPanic("middleware.rate_limit_redis: URL должен содержать хост без query и fragment");
		int port = uri.Port < 0 ? 6379 : uri.Port;
		if (port is < 1 or > 65535)
			throw new KernPanic("middleware.rate_limit_redis: порт Redis должен быть в диапазоне 1..65535");

		string username = "";
		string? password = null;
		if (uri.UserInfo.Length > 0)
		{
			string userInfo = uri.UserInfo;
			int colon = userInfo.IndexOf(':');
			if (colon < 0)
				throw new KernPanic(
					"middleware.rate_limit_redis: логин и пароль Redis в URL задаются через двоеточие user:password");
			username = Uri.UnescapeDataString(userInfo[..colon]);
			password = Uri.UnescapeDataString(userInfo[(colon + 1)..]);
			if (password.Length == 0)
				throw new KernPanic("middleware.rate_limit_redis: пароль Redis не может быть пустым");
		}

		int database = 0;
		string path = uri.AbsolutePath;
		if (path is not ("" or "/"))
		{
			if (!path.StartsWith('/') ||
				!int.TryParse(path[1..], NumberStyles.None, CultureInfo.InvariantCulture, out database) ||
				database < 0)
				throw new KernPanic("middleware.rate_limit_redis: номер базы Redis в URL должен быть неотрицательным целым");
		}

		return new RedisEndpoint(host, port, username, password, database, uri.Scheme == "rediss");
	}

	// Окно начинается с первого запроса. Для всех серверов проверка и установка срока жизни атомарны.
	private const string LimitScript = """
		local n = redis.call('INCR', KEYS[1])
		if n == 1 then redis.call('EXPIRE', KEYS[1], ARGV[2]) end
		if n <= tonumber(ARGV[1]) then return 0 end
		return math.max(1, redis.call('TTL', KEYS[1]))
		""";

	private static async Task<int> CheckLimitAsync(RedisEndpoint endpoint, string key, int max, int seconds,
		CancellationToken token)
	{
		using var client = new TcpClient();
		await client.ConnectAsync(endpoint.Host, endpoint.Port, token).ConfigureAwait(false);
		using var network = client.GetStream();
		using SslStream? secure = endpoint.Tls
			? new SslStream(network, leaveInnerStreamOpen: false)
			: null;
		Stream stream = secure ?? (Stream)network;
		if (secure is not null)
		{
			await secure.AuthenticateAsClientAsync(
				new SslClientAuthenticationOptions { TargetHost = endpoint.Host }, token).ConfigureAwait(false);
		}
		using var reader = new StreamReader(
			stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
			detectEncodingFromByteOrderMarks: false, bufferSize: 256, leaveOpen: true);

		if (endpoint.Password is not null)
		{
			string[] auth = endpoint.Username.Length == 0
				? ["AUTH", endpoint.Password]
				: ["AUTH", endpoint.Username, endpoint.Password];
			await SendCommandAsync(stream, auth, token).ConfigureAwait(false);
			await ExpectOkAsync(reader, "AUTH", token).ConfigureAwait(false);
		}
		if (endpoint.Database != 0)
		{
			await SendCommandAsync(
				stream, ["SELECT", endpoint.Database.ToString(CultureInfo.InvariantCulture)], token).ConfigureAwait(false);
			await ExpectOkAsync(reader, "SELECT", token).ConfigureAwait(false);
		}

		// Единственная основная команда RESP2. Длина задаётся в байтах, данные не подставляются в Lua.
		string[] args = ["EVAL", LimitScript, "1", key, max.ToString(CultureInfo.InvariantCulture),
			seconds.ToString(CultureInfo.InvariantCulture)];
		await SendCommandAsync(stream, args, token).ConfigureAwait(false);
		string? line = await reader.ReadLineAsync(token).ConfigureAwait(false);
		if (line is null)
			throw new IOException("Redis закрыл соединение до ответа на проверку лимита");
		if (line.StartsWith('-'))
			throw new IOException($"Redis отклонил проверку лимита: {line[1..]}");
		if (line.Length > 1 && line[0] == ':' &&
			int.TryParse(line.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int retry))
			return retry;
		throw new IOException("Некорректный ответ Redis на проверку лимита");
	}

	private static async Task SendCommandAsync(Stream stream, string[] args, CancellationToken token)
	{
		var request = new StringBuilder();
		request.Append('*').Append(args.Length).Append("\r\n");
		foreach (string arg in args)
			request.Append('$').Append(Encoding.UTF8.GetByteCount(arg).ToString(CultureInfo.InvariantCulture))
				.Append("\r\n").Append(arg).Append("\r\n");
		byte[] bytes = Encoding.UTF8.GetBytes(request.ToString());
		await stream.WriteAsync(bytes, token).ConfigureAwait(false);
		await stream.FlushAsync(token).ConfigureAwait(false);
	}

	private static async Task ExpectOkAsync(StreamReader reader, string command, CancellationToken token)
	{
		string? line = await reader.ReadLineAsync(token).ConfigureAwait(false);
		if (line == "+OK")
			return;
		if (line is null)
			throw new IOException($"Redis закрыл соединение во время {command}");
		if (line.StartsWith('-'))
			throw new IOException($"Redis отклонил {command}: {line[1..]}");
		throw new IOException($"Redis вернул неожиданный ответ на {command}");
	}

	private sealed record RedisEndpoint(
		string Host, int Port, string Username = "", string? Password = null, int Database = 0, bool Tls = false);
}
