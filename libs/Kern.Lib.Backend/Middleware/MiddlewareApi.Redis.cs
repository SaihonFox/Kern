using System.Globalization;
using System.Net.Sockets;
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

		return new KernMiddleware((ctx, next) =>
		{
			int retry;
			try
			{
				string key = FormattableString.Invariant($"kern:limit:{prefix.Length}:{prefix}:{ctx.Ip}");
				using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
				retry = CheckLimitAsync(host, port, key, max, seconds, deadline.Token).GetAwaiter().GetResult();
			}
			catch (Exception e) when (e is IOException or SocketException or OperationCanceledException or ArgumentException)
			{
				// После потери ответа нельзя повторять INCR: запрос мог быть уже учтён.
				return KernRes.Error(503, "проверка лимита запросов недоступна");
			}
			return retry == 0 ? next.Next() : KernRes.Error(429, "слишком много запросов")
				.WithHeader("Retry-After", retry.ToString(CultureInfo.InvariantCulture));
		});
	}

	// Окно начинается с первого запроса. Для всех серверов проверка и установка срока жизни атомарны.
	private const string LimitScript = """
		local n = redis.call('INCR', KEYS[1])
		if n == 1 then redis.call('EXPIRE', KEYS[1], ARGV[2]) end
		if n <= tonumber(ARGV[1]) then return 0 end
		return math.max(1, redis.call('TTL', KEYS[1]))
		""";

	private static async Task<int> CheckLimitAsync(string host, int port, string key, int max, int seconds,
		CancellationToken token)
	{
		// Единственная команда RESP2. Длина задаётся в байтах, данные никогда не подставляются в Lua.
		string[] args = ["EVAL", LimitScript, "1", key, max.ToString(CultureInfo.InvariantCulture),
			seconds.ToString(CultureInfo.InvariantCulture)];
		var request = new StringBuilder("*6\r\n");
		foreach (string arg in args)
			request.Append('$').Append(Encoding.UTF8.GetByteCount(arg).ToString(CultureInfo.InvariantCulture))
				.Append("\r\n").Append(arg).Append("\r\n");

		using var client = new TcpClient();
		await client.ConnectAsync(host, port, token).ConfigureAwait(false);
		using var stream = client.GetStream();
		await stream.WriteAsync(Encoding.UTF8.GetBytes(request.ToString()), token).ConfigureAwait(false);
		byte[] response = new byte[16];
		int size = 0;
		while (size < response.Length)
		{
			int n = await stream.ReadAsync(response.AsMemory(size), token).ConfigureAwait(false);
			if (n == 0 || response[0] != ':') break;
			size += n;
			if (size >= 4 && response.AsSpan(0, size).EndsWith("\r\n"u8))
			{
				if (int.TryParse(response.AsSpan(1, size - 3), NumberStyles.None, CultureInfo.InvariantCulture, out int retry))
					return retry;
				break;
			}
		}
		throw new IOException("Некорректный ответ Redis на проверку лимита");
	}
}
