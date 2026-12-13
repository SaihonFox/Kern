using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Cache;

/// <summary>Ограниченный кеш с общим для всех записей сроком хранения с момента записи.</summary>
[KernType("cache", GenericArity = 2)]
internal sealed class KernCache
{
	private sealed class Entry
	{
		public Entry(KValue key, KValue value, long written, bool expires)
		{
			Key = key;
			Value = value;
			Written = written;
			Recent = new(this);
			Expiration = expires ? new(this) : null;
		}

		public KValue Key { get; }
		public KValue Value { get; }
		public long Written { get; }
		public long Frequency { get; set; } = 1;
		public LinkedListNode<Entry> Recent { get; }
		public LinkedListNode<Entry>? Expiration { get; }
	}

	internal sealed class Load
	{
		public int Pending { get; set; }
	}

	private readonly Lock _gate = new();
	private readonly Func<long> _now;
	private readonly Dictionary<KValue, Entry> _entries = [];
	private readonly LinkedList<Entry> _recent = [];
	private readonly LinkedList<Entry> _expiration = [];
	private readonly Dictionary<KValue, Load> _loading = [];
	private long _hits;
	private long _misses;
	private long _evictions;
	private long _expired;

	internal KernCache(int capacity, long? ttl, string policy, Func<long>? now = null)
	{
		if (capacity < 1)
			throw new KernPanic("cache: вместимость должна быть больше нуля");
		if (ttl is <= 0)
			throw new KernPanic("cache: срок хранения должен быть больше нуля");
		if (policy is not ("lru" or "lfu"))
			throw new KernPanic("cache: допустимые стратегии вытеснения — lru и lfu");
		Capacity = capacity;
		Ttl = ttl;
		Policy = policy;
		_now = now ?? (() => Environment.TickCount64);
	}

	internal int Capacity { get; }
	internal long? Ttl { get; }
	internal string Policy { get; }

	internal long Hits => Interlocked.Read(ref _hits);
	internal long Misses => Interlocked.Read(ref _misses);
	internal long Evictions => Interlocked.Read(ref _evictions);
	internal long Expired
	{
		get
		{
			lock (_gate)
			{
				Purge(_now());
				return _expired;
			}
		}
	}

	internal int Count
	{
		get
		{
			lock (_gate)
			{
				Purge(_now());
				return _entries.Count;
			}
		}
	}

	internal bool Has(KValue key)
	{
		lock (_gate)
		{
			Purge(_now());
			return _entries.ContainsKey(key);
		}
	}

	internal bool TryGet(KValue key, out KValue value)
	{
		lock (_gate)
		{
			Purge(_now());
			if (!_entries.TryGetValue(key, out Entry? entry))
			{
				_misses++;
				value = KValue.Nil;
				return false;
			}

			_hits++;
			entry.Frequency++;
			_recent.Remove(entry.Recent);
			_recent.AddLast(entry.Recent);
			value = entry.Value;
			return true;
		}
	}

	internal void Set(KValue key, KValue value)
	{
		lock (_gate)
		{
			_loading.Remove(key);
			long now = _now();
			Purge(now);
			if (_entries.TryGetValue(key, out Entry? existing))
				Drop(existing);

			if (_entries.Count == Capacity)
			{
				// При одинаковой частоте побеждает давно не использованная запись.
				Entry victim = Policy == "lfu" ? _recent.MinBy(item => item.Frequency)! : _recent.First!.Value;
				Drop(victim);
				_evictions++;
			}

			var entry = new Entry(key, value, now, Ttl.HasValue);
			_entries.Add(key, entry);
			_recent.AddLast(entry.Recent);
			if (entry.Expiration is not null)
				_expiration.AddLast(entry.Expiration);
		}
	}

	internal bool Remove(KValue key)
	{
		lock (_gate)
		{
			_loading.Remove(key);
			Purge(_now());
			if (!_entries.TryGetValue(key, out Entry? entry))
				return false;
			Drop(entry);
			return true;
		}
	}

	internal void Clear()
	{
		lock (_gate)
		{
			_loading.Clear();
			_entries.Clear();
			_recent.Clear();
			_expiration.Clear();
		}
	}

	// Загрузчик вызывается вне блокировки. Явные set, remove и clear имеют
	// приоритет над результатом любой уже начатой загрузки.
	internal Load? BeginLoad(KValue key, out KValue value)
	{
		lock (_gate)
		{
			if (TryGet(key, out value))
				return null;
			if (!_loading.TryGetValue(key, out Load? token))
				_loading.Add(key, token = new Load());
			token.Pending++;
			return token;
		}
	}

	internal KValue FinishLoad(KValue key, Load token, KValue value)
	{
		lock (_gate)
		{
			if (_loading.TryGetValue(key, out Load? current) && token == current)
				Set(key, value);
			else
				Purge(_now());
			return _entries.TryGetValue(key, out Entry? entry) ? entry.Value : value;
		}
	}

	internal void AbortLoad(KValue key, Load token)
	{
		lock (_gate)
			if (_loading.TryGetValue(key, out Load? current) && token == current && --token.Pending == 0)
				_loading.Remove(key);
	}

	private void Purge(long now)
	{
		if (Ttl is not long ttl)
			return;
		// Срок у всех записей одинаковый, достаточно проверять голову очереди.
		while (_expiration.First is { Value: var entry } && now - entry.Written >= ttl)
		{
			Drop(entry);
			_expired++;
		}
	}

	private void Drop(Entry entry)
	{
		_entries.Remove(entry.Key);
		_recent.Remove(entry.Recent);
		if (entry.Expiration is not null)
			_expiration.Remove(entry.Expiration);
	}
}
