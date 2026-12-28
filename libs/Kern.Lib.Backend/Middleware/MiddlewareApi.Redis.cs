using System.Globalization;
using Kern.Lib.Backend.Redis;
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

		return CreateRedisLimit(prefix, max, seconds, RedisEndpoint.Parse(url, prefix));
	}

	private static KernMiddleware CreateRedisLimit(string prefix, int max, int seconds, RedisEndpoint endpoint)
	{
		return new KernMiddleware((ctx, next) =>
		{
			int retry;
			try
			{
				string key = FormattableString.Invariant($"kern:limit:{prefix.Length}:{prefix}:{ctx.Ip}");
				long value = RedisPool.Integer(endpoint, "EVAL", LimitScript, "1", key,
					max.ToString(CultureInfo.InvariantCulture), seconds.ToString(CultureInfo.InvariantCulture));
				if (value is < 0 or > int.MaxValue) throw new RedisFailure();
				retry = (int)value;
			}
			catch (RedisFailure)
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
}
