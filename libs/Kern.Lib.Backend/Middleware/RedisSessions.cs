using System.Globalization;
using System.Security.Cryptography;
using Kern.Lib.Backend.Http;
using Kern.Lib.Backend.Redis;

namespace Kern.Lib.Backend.Middleware;

internal sealed class RedisSessions(RedisEndpoint endpoint, string prefix, int ttlSeconds)
{
	private readonly string _ttl = ttlSeconds.ToString(CultureInfo.InvariantCulture);
	private string Key(string id) => FormattableString.Invariant($"kern:session:{prefix.Length}:{prefix}:{id}");

	// Поле ! отличает пустую сессию от истёкшей. Пользовательские поля начинаются с точки.
	private const string Load = """
		if redis.call('EXPIRE', KEYS[1], ARGV[1]) == 0 then return {} end
		return redis.call('HGETALL', KEYS[1])
		""";

	// Объединяем независимые изменения. Запоздалый запрос не воскрешает удалённый ключ.
	private const string Save = """
		local key = KEYS[1]
		if ARGV[2] == 'new' then
			if redis.call('EXISTS', key) == 1 then return 0 end
		elseif redis.call('HEXISTS', key, '!') == 0 then return 0 end
		if ARGV[2] == 'clear' then redis.call('DEL', key) end
		redis.call('HSET', key, '!', '1')
		redis.call('EXPIRE', key, ARGV[1])
		for i = 3, #ARGV, 3 do
			if ARGV[i] == 'set' then redis.call('HSET', key, ARGV[i+1], ARGV[i+2])
			else redis.call('HDEL', key, ARGV[i+1]) end
		end
		return 1
		""";

	public KernSession GetOrCreate(string? id, out bool created)
	{
		if (id is { Length: 32 } && id.All(char.IsAsciiHexDigit))
		{
			string[] fields = RedisPool.Array(endpoint, "EVAL", Load, "1", Key(id), _ttl);
			if (fields.Length != 0)
			{
				if (fields.Length % 2 != 0) throw new RedisFailure();
				var session = new KernSession(id) { Changes = [] };
				for (int i = 0; i < fields.Length; i += 2)
					if (fields[i].StartsWith('.')) session.Data[fields[i][1..]] = fields[i + 1];
				created = false;
				return session;
			}
		}
		created = true;
		string fresh = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
		if (RedisPool.Integer(endpoint, "EVAL", Save, "1", Key(fresh), _ttl, "new") != 1)
			throw new RedisFailure();
		return new KernSession(fresh) { Changes = [] };
	}

	public void Finish(KernSession session)
	{
		string key = Key(session.Id);
		if (session.Destroyed)
		{
			RedisPool.Integer(endpoint, "DEL", key);
			return;
		}
		if (!session.Cleared && session.Changes!.Count == 0) return;
		List<string> args = ["EVAL", Save, "1", key, _ttl, session.Cleared ? "clear" : "update"];
		foreach (string name in session.Changes!)
		{
			bool exists = session.Data.TryGetValue(name, out string? value);
			args.AddRange([exists ? "set" : "remove", "." + name, value ?? ""]);
		}
		if (RedisPool.Integer(endpoint, [.. args]) != 1) throw new RedisFailure();
	}
}
