using Kern.Binding.Attributes;
using Kern.Runtime.Time;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Cache;

/// <summary>Кеш <c>cache&lt;K,V&gt;</c>. По умолчанию вытесняется давно не использованная запись (LRU).</summary>
[KernType("cache", GenericArity = 2)]
public static class CacheApi
{
	/// <summary>Без ограничения срока хранения.</summary>
	[KernCtor, KernName("cache"), KernReturn("cache<T1,T2>")]
	public static KValue Create(int capacity) => New(capacity, null, "lru");

	/// <summary>Без ограничения срока хранения, стратегия <c>lru</c> или <c>lfu</c>.</summary>
	[KernCtor, KernName("cache"), KernReturn("cache<T1,T2>")]
	public static KValue Create(int capacity, string policy) => New(capacity, null, policy);

	/// <summary>Срок хранения отсчитывается от записи, чтение не продлевает его.</summary>
	[KernCtor, KernName("cache"), KernReturn("cache<T1,T2>")]
	public static KValue Create(int capacity, KernDuration ttl) => New(capacity, ttl.Milliseconds, "lru");

	/// <summary>Положительные вместимость и срок хранения, стратегия <c>lru</c> или <c>lfu</c>.</summary>
	[KernCtor, KernName("cache"), KernReturn("cache<T1,T2>")]
	public static KValue Create(int capacity, KernDuration ttl, string policy) => New(capacity, ttl.Milliseconds, policy);

	private static KValue New(int capacity, long? milliseconds, string policy) =>
		KValue.Obj(new KNativeBox(new KernCache(capacity, milliseconds, policy)));

	/// <summary>Число актуальных записей.</summary>
	[KernProperty]
	public static int Len(KNativeBox self) => Require(self).Count;

	[KernProperty]
	public static int Capacity(KNativeBox self) => Require(self).Capacity;

	[KernProperty]
	public static string Policy(KNativeBox self) => Require(self).Policy;

	/// <summary>Успешные обращения через get, get_or, get_or_add и get_or_add_async.</summary>
	[KernProperty]
	public static long Hits(KNativeBox self) => Require(self).Hits;

	/// <summary>Обращения, для которых не нашлось актуальной записи.</summary>
	[KernProperty]
	public static long Misses(KNativeBox self) => Require(self).Misses;

	/// <summary>Число вытеснений из-за нехватки места.</summary>
	[KernProperty]
	public static long Evictions(KNativeBox self) => Require(self).Evictions;

	/// <summary>Число записей, удалённых по истечении срока хранения.</summary>
	[KernProperty]
	public static long Expired(KNativeBox self) => Require(self).Expired;

	/// <summary>Записать значение, обновив срок хранения.</summary>
	[KernMember]
	public static void Set(KNativeBox self, [KernParameterType("T1")] KValue key, [KernParameterType("T2")] KValue value) =>
		Require(self).Set(key, value);

	/// <summary>При отсутствии вернуть nil.</summary>
	[KernMember, KernReturn("T2?")]
	public static KValue Get(KNativeBox self, [KernParameterType("T1")] KValue key) =>
		Require(self).TryGet(key, out var value) ? value : KValue.Nil;

	/// <summary>Запасное значение не записывается в кеш.</summary>
	[KernMember, KernReturn("T2")]
	public static KValue GetOr(KNativeBox self, [KernParameterType("T1")] KValue key, [KernParameterType("T2")] KValue fallback) =>
		Require(self).TryGet(key, out var value) ? value : fallback;

	/// <summary>Проверить наличие без изменения статистики и приоритета.</summary>
	[KernMember]
	public static bool Has(KNativeBox self, [KernParameterType("T1")] KValue key) => Require(self).Has(key);

	/// <summary>Удалить запись. Возвращает true, если запись ещё действовала.</summary>
	[KernMember]
	public static bool Remove(KNativeBox self, [KernParameterType("T1")] KValue key) => Require(self).Remove(key);

	/// <summary>Очистить кеш с сохранением накопленной статистики.</summary>
	[KernMember]
	public static void Clear(KNativeBox self) => Require(self).Clear();

	/// <summary>Получить значение или вычислить и записать его. При одновременных запросах фабрика может вызываться несколько раз.</summary>
	[KernMember, KernReturn("T2")]
	public static KValue GetOrAdd(Interpreter interpreter, KNativeBox self,
		[KernParameterType("T1")] KValue key, [KernParameterType("fun(T1)->T2")] KValue factory)
	{
		var cache = Require(self);
		var token = cache.BeginLoad(key, out var value);
		if (token is null)
			return value;
		try
		{
			return cache.FinishLoad(key, token, interpreter.RunValue(factory, key));
		}
		catch
		{
			cache.AbortLoad(key, token);
			throw;
		}
	}

	/// <summary>Записать только успешный результат асинхронной фабрики. Срок хранения начинается после завершения.</summary>
	[KernMember, KernReturn("task<T2>")]
	public static KValue GetOrAddAsync(Interpreter interpreter, KNativeBox self,
		[KernParameterType("T1")] KValue key, [KernParameterType("fun(T1)->task<T2>")] KValue factory)
	{
		var cache = Require(self);
		var token = cache.BeginLoad(key, out var value);
		if (token is null)
			return KValue.Obj(KTask.FromResult(value));

		var result = new KTask();
		try
		{
			KValue pending = interpreter.RunValue(factory, key);
			KTask task = pending.Ref as KTask ?? KTask.FromResult(pending);
			task.OnCompleted(completed =>
			{
				if (completed.IsSucceeded && !result.IsCanceled)
					result.Complete(cache.FinishLoad(key, token, completed.Result));
				else
				{
					cache.AbortLoad(key, token);
					if (completed.IsFaulted)
						result.Fail(completed.Error!);
					else
						result.Cancel();
				}
			}, interpreter.Scheduler);
		}
		catch (KernPanic failure)
		{
			cache.AbortLoad(key, token);
			result.Fail(failure);
		}
		return KValue.Obj(result);
	}

	private static KernCache Require(KNativeBox self) =>
		self.Value as KernCache ?? throw new KernPanic("ожидался cache");
}
