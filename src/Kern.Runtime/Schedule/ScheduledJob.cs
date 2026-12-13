using System.Runtime.CompilerServices;
using Cronos;
using Kern.Binding.Attributes;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Schedule;

[KernType("scheduled_job")]
public sealed class ScheduledJob
{
	// Активные задания живут вместе с VM. Системный таймер не удерживает завершившуюся программу.
	private static readonly ConditionalWeakTable<Interpreter, HashSet<ScheduledJob>> Active = new();
	// Обработчик наследует ограничения файловой системы места регистрации.
	private readonly ExecutionContext? _context = ExecutionContext.Capture();
	private readonly Interpreter _vm;
	private readonly KValue _callback;
	private readonly long _interval;
	private readonly CronExpression? _rule;
	private readonly KTask _completion;
	private Timer? _timer;
	private DateTime _next;
	private long _started;
	private bool _running;

	internal ScheduledJob(Interpreter vm, KValue callback, long interval, CronExpression? rule = null)
	{
		_vm = vm;
		_callback = callback;
		_interval = interval;
		_rule = rule;
		_completion = new KTask(Cancel);
		Start();
	}

	internal bool Paused { get; private set; }
	internal bool Cancelled { get; private set; }
	internal long Runs { get; private set; }
	internal KTask Completion => _completion;

	internal void Pause()
	{
		if (_completion.IsCompleted || Cancelled)
			return;
		Paused = true;
		Disarm();
	}

	internal void Resume()
	{
		if (!Paused || Cancelled || _completion.IsCompleted)
			return;
		Paused = false;
		if (!_running)
			Start();
	}

	internal void Cancel()
	{
		if (_completion.IsCompleted || Cancelled)
			return;
		Cancelled = true;
		Paused = false;
		Disarm();
		if (!_running)
			_completion.Complete(KValue.Void);
	}

	private void Start()
	{
		if (_rule is not null)
			_next = ScheduleApi.Next(_rule, DateTime.UtcNow);
		_started = Environment.TickCount64;
		Active.GetOrCreateValue(_vm).Add(this);
		Arm();
	}

	private void Disarm()
	{
		_timer?.Dispose();
		_timer = null;
		Active.GetOrCreateValue(_vm).Remove(this);
	}

	private long Remaining => _rule is null
		? _interval - (Environment.TickCount64 - _started)
		: (long)System.Math.Ceiling((_next - DateTime.UtcNow).TotalMilliseconds);

	private void Arm()
	{
		// Периодически сверяем календарное время с системными часами.
		long delay = System.Math.Clamp(Remaining, 1, _rule is null ? int.MaxValue : 60_000);
		var wake = new Wake(new WeakReference<ScheduledJob>(this));
		_timer = wake.Timer = new Timer(static state => ((Wake)state!).Post(), wake, Timeout.Infinite, Timeout.Infinite);
		_timer.Change(delay, Timeout.Infinite);
	}

	private sealed class Wake(WeakReference<ScheduledJob> target)
	{
		public Timer Timer { get; set; } = null!;

		public void Post()
		{
			if (target.TryGetTarget(out var job))
				job._vm.Scheduler.Post(() => job.Tick(Timer));
		}
	}

	private void Tick(Timer timer)
	{
		// Пауза или отмена могла обогнать уже поставленный в очередь вызов.
		if (!ReferenceEquals(_timer, timer))
			return;
		timer.Dispose();
		_timer = null;
		if (Remaining > 0)
		{
			Arm();
			return;
		}

		_running = true;
		Runs++;
		try
		{
			if (_context is null)
				_vm.RunValue(_callback);
			else
				ExecutionContext.Run(_context, _ => _vm.RunValue(_callback), null);
			_running = false;
			if (Cancelled)
				_completion.Complete(KValue.Void);
			else if (!Paused)
				Start();
		}
		catch (KernPanic panic)
		{
			_running = false;
			Disarm();
			_completion.Fail(panic);
		}
	}
}

[KernType("scheduled_job")]
public static class ScheduledJobMembers
{
	private static ScheduledJob Job(KNativeBox self) => (ScheduledJob)self.Value;

	[KernProperty]
	public static bool Paused(KNativeBox self) => Job(self).Paused;

	[KernProperty]
	public static bool Cancelled(KNativeBox self) => Job(self).Cancelled;

	[KernProperty]
	public static long Runs(KNativeBox self) => Job(self).Runs;

	/// <summary>Останавливает таймер, пропуская запуски на время паузы.</summary>
	[KernMember]
	public static void Pause(KNativeBox self) => Job(self).Pause();

	/// <summary>Возобновляет отсчёт с полного интервала либо следующего календарного события.</summary>
	[KernMember]
	public static void Resume(KNativeBox self) => Job(self).Resume();

	/// <summary>Отменяет все последующие запуски. Повторный вызов безопасен.</summary>
	[KernMember]
	public static void Cancel(KNativeBox self) => Job(self).Cancel();

	/// <summary>Завершается при отмене задания или передаёт панику обработчика.</summary>
	[KernMember]
	[KernReturn("task<void>")]
	public static KValue Wait(KNativeBox self) => KValue.Obj(Job(self).Completion);
}
