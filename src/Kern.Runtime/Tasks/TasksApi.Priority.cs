using Kern.Binding.Attributes;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Tasks;

public static partial class TasksApi
{
	/// <summary>Создаёт очередь отложенных вызовов. Больший приоритет выполняется первым.</summary>
	[KernStatic]
	public static TaskQueue PriorityQueue() => new();
}

[KernType("task_queue")]
public sealed class TaskQueue
{
	private sealed record Work(KValue Callback, ExecutionContext? Context);
	private readonly PriorityQueue<Work, (long, long)> _queue = new();
	private long _order;
	private bool _running;

	internal int Count => _queue.Count;

	internal void Enqueue(int priority, KValue callback) =>
		_queue.Enqueue(new Work(callback, ExecutionContext.Capture()), (-(long)priority, _order++));

	internal KTask Run(Interpreter vm)
	{
		if (_running)
			throw new KernPanic("task_queue.run: обработка очереди уже запущена");
		_running = true;
		var result = new KTask();
		vm.Scheduler.Post(Next);
		return result;

		void Next()
		{
			if (result.IsCompleted || !_queue.TryDequeue(out var work, out _))
			{
				_running = false;
				result.Complete(KValue.Void);
				return;
			}

			try
			{
				KValue value = KValue.Void;
				if (work.Context is null)
					value = vm.RunValue(work.Callback);
				else
					ExecutionContext.Run(work.Context, _ => value = vm.RunValue(work.Callback), null);

				if (value.Ref is KTask task)
					task.OnCompleted(Finish, vm.Scheduler);
				else
					vm.Scheduler.Post(Next);
			}
			catch (KernPanic panic)
			{
				_running = false;
				result.Fail(panic);
			}
		}

		void Finish(KTask completed)
		{
			if (completed.IsSucceeded)
			{
				Next();
				return;
			}
			_running = false;
			TasksApi.Forward(result, completed);
		}
	}
}

[KernType("task_queue")]
public static class TaskQueueMembers
{
	[KernProperty]
	public static int Count(KNativeBox self) => ((TaskQueue)self.Value).Count;

	/// <summary>Добавляет функцию в очередь. При одинаковом приоритете сохраняется порядок добавления.</summary>
	[KernMember]
	public static void Enqueue(KNativeBox self, int priority, [KernParameterType("fun()->void")] KValue callback) =>
		((TaskQueue)self.Value).Enqueue(priority, callback);

	/// <summary>Добавляет асинхронную функцию, завершения которой очередь дождётся перед следующим вызовом.</summary>
	[KernMember]
	public static void EnqueueAsync(KNativeBox self, int priority, [KernParameterType("fun()->task<void>")] KValue callback) =>
		((TaskQueue)self.Value).Enqueue(priority, callback);

	/// <summary>Последовательно опустошает очередь. При панике оставшиеся задания сохраняются до следующего запуска.</summary>
	[KernMember]
	[KernReturn("task<void>")]
	public static KValue Run(Interpreter vm, KNativeBox self) => KValue.Obj(((TaskQueue)self.Value).Run(vm));
}
