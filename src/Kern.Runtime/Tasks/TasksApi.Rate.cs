using Kern.Binding.Attributes;
using Kern.Runtime.Time;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Tasks;

public static partial class TasksApi
{
	/// <summary>Пропускает последнее событие после периода тишины.</summary>
	[KernStatic]
	public static DebounceGate Debounce(KernDuration interval) => new(Interval(interval));

	/// <summary>Пропускает одно событие за интервал, начиная с первого.</summary>
	[KernStatic]
	public static RateLimiter Throttle(KernDuration interval) => RateLimit(1, interval);

	/// <summary>Ограничивает число событий в скользящем окне. Ожидающие обслуживаются в порядке поступления.</summary>
	[KernStatic]
	public static RateLimiter RateLimit(int count, KernDuration interval) =>
		count > 0 ? new(count, Interval(interval)) : throw new KernPanic("tasks.rate_limit: лимит должен быть положительным");

	private static int Interval(KernDuration interval) =>
		interval.Milliseconds is > 0 and <= int.MaxValue
			? (int)interval.Milliseconds
			: throw new KernPanic("tasks: длительность должна быть от 1 до 2147483647 мс");
}

[KernType("debounce_gate")]
public sealed class DebounceGate(int interval)
{
	private readonly Lock _gate = new();
	private Timer? _timer;
	private KTask? _pending;

	internal KTask Trigger()
	{
		lock (_gate)
		{
			Finish(false);
			var task = new KTask();
			_pending = task;
			_timer = new Timer(_ =>
			{
				lock (_gate)
				{
					if (_pending == task)
						Finish(true);
				}
			}, null, interval, Timeout.Infinite);
			return task;
		}
	}

	internal void Cancel()
	{
		lock (_gate)
			Finish(false);
	}

	private void Finish(bool accepted)
	{
		_timer?.Dispose();
		_timer = null;
		_pending?.Complete(KValue.Bool(accepted));
		_pending = null;
	}
}

[KernType("debounce_gate")]
public static class DebounceMembers
{
	/// <summary>Возвращает true после интервала тишины. Повторный запуск или cancel завершают предыдущее ожидание с false.</summary>
	[KernMember]
	[KernReturn("task<bool>")]
	public static KValue Trigger(KNativeBox self) => KValue.Obj(((DebounceGate)self.Value).Trigger());

	[KernMember]
	public static void Cancel(KNativeBox self) => ((DebounceGate)self.Value).Cancel();
}

[KernType("rate_limiter")]
public sealed class RateLimiter(int count, int interval)
{
	private readonly Lock _gate = new();
	private readonly Queue<long> _admitted = [];
	private readonly Queue<KTask> _waiting = [];
	private Timer? _timer;

	internal bool TryAcquire()
	{
		lock (_gate)
		{
			Drain();
			if (_admitted.Count >= count)
				return false;
			_admitted.Enqueue(Environment.TickCount64);
			return true;
		}
	}

	internal KTask Wait()
	{
		lock (_gate)
		{
			var task = new KTask();
			_waiting.Enqueue(task);
			Drain();
			return task;
		}
	}

	private void Drain()
	{
		long now = Environment.TickCount64;
		while (_admitted.TryPeek(out long oldest) && now - oldest >= interval)
			_admitted.Dequeue();

		while (_waiting.TryPeek(out var task))
		{
			if (task.IsCompleted)
			{
				_waiting.Dequeue();
				continue;
			}

			if (_admitted.Count == count)
			{
				_timer ??= new Timer(_ =>
				{
					lock (_gate)
					{
						_timer?.Dispose();
						_timer = null;
						Drain();
					}
				}, null, interval - (now - _admitted.Peek()), Timeout.Infinite);
				return;
			}

			_waiting.Dequeue();
			if (task.TrySetResult(KValue.Void))
				_admitted.Enqueue(now);
		}
	}
}

[KernType("rate_limiter")]
public static class RateLimiterMembers
{
	/// <summary>Немедленно резервирует место, если оно доступно.</summary>
	[KernMember]
	public static bool TryAcquire(KNativeBox self) => ((RateLimiter)self.Value).TryAcquire();

	/// <summary>Ожидает места без блокировки потока VM.</summary>
	[KernMember]
	[KernReturn("task<void>")]
	public static KValue Wait(KNativeBox self) => KValue.Obj(((RateLimiter)self.Value).Wait());
}
