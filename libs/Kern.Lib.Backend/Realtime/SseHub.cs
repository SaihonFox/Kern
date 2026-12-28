using System.Globalization;
using System.Text.Json;
using Kern.Lib.Backend.Redis;

namespace Kern.Lib.Backend.Realtime;

internal sealed record SseEvent(long Id, string Event, string Data);

/// <summary>
/// История событий одного SSE-маршрута. По <c>Last-Event-ID</c> клиент получает
/// пропущенные события; хранится последнее окно (256 записей).
/// </summary>
internal sealed class SseHub(RedisEndpoint? endpoint = null, string key = "")
{
	// Номер и данные хранятся вместе, один список на маршрут.
	private const string Append = """
		local last = redis.call('LINDEX', KEYS[1], -1)
		local id = last and tonumber(string.match(last, '^(%d+):')) + 1 or 1
		redis.call('RPUSH', KEYS[1], string.format('%.0f:', id) .. ARGV[1])
		redis.call('LTRIM', KEYS[1], -tonumber(ARGV[2]), -1)
		return id
		""";
	private const string Current = """
		local last = redis.call('LINDEX', KEYS[1], -1)
		return last and tonumber(string.match(last, '^(%d+):')) or 0
		""";
	private const int ReplayLimit = 256;
	private readonly List<SseEvent> _events = [];
	private long _lastId;

	public long LastId => endpoint is null ? _lastId : RedisPool.Integer(endpoint, "EVAL", Current, "1", key);

	public long Next(string eventName, string data)
	{
		if (endpoint is not null)
			return RedisPool.Integer(endpoint, "EVAL", Append, "1", key,
				JsonSerializer.Serialize(new[] { eventName, data }), ReplayLimit.ToString(CultureInfo.InvariantCulture));
		long id = ++_lastId;
		_events.Add(new SseEvent(id, eventName, data));
		if (_events.Count > ReplayLimit)
			_events.RemoveRange(0, _events.Count - ReplayLimit);
		return id;
	}

	public IReadOnlyList<SseEvent> After(long id)
	{
		if (endpoint is null) return [.. _events.Where(item => item.Id > id)];
		List<SseEvent> events = [];
		foreach (string entry in RedisPool.Array(endpoint, "LRANGE", key, "0", "-1"))
		{
			int colon = entry.IndexOf(':');
			if (colon <= 0 || !long.TryParse(entry.AsSpan(0, colon), NumberStyles.None,
				CultureInfo.InvariantCulture, out long number)) throw new RedisFailure();
			if (number <= id) continue;
			try
			{
				if (JsonSerializer.Deserialize<string[]>(entry[(colon + 1)..]) is not [string name, string data])
					throw new RedisFailure();
				events.Add(new(number, name, data));
			}
			catch (JsonException) { throw new RedisFailure(); }
		}
		return events;
	}
}
