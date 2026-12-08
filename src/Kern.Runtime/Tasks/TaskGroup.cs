using Kern.Binding.Attributes;
using Kern.Bytecode;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Tasks;

/// <summary>Группа, владеющая задачами до их завершения.</summary>
[KernType("task_group")]
public sealed class TaskGroup
{
	private readonly Interpreter _interpreter;
	private readonly KernCancelToken _token = new();
	private readonly KernCancelToken? _parent;
	private readonly CancellationTokenRegistration _parentRegistration;
	private readonly KTask _completion;
	private int _pending = 1;
	private bool _closed;
	private bool _cancellationRequested;
	private KernPanic? _failure;

	private TaskGroup(Interpreter interpreter, KernCancelToken? parent)
	{
		_interpreter = interpreter;
		_parent = parent;
		_completion = new KTask(RequestCancellation);
		_parentRegistration = parent?.SubscribeCancellation(RequestCancellation) ?? default;
	}

	internal static KTask Run(Interpreter interpreter, KValue body, KernCancelToken? parent)
	{
		var group = new TaskGroup(interpreter, parent);
		if (parent?.IsCancelled == true)
		{
			group.Cancel();
			group.ParticipantFinished(KTask.Canceled(), body: true);
		}
		else
		{
			group.StartParticipant(body, KValue.Obj(new KNativeBox(group)), body: true);
		}
		return group._completion;
	}

	internal KValue Token => KValue.Obj(new KNativeBox(_token));

	internal void Start(KValue factory)
	{
		if (_closed)
			throw new KernPanic("task_group.start: группа уже закрыта");
		_pending++;
		StartParticipant(factory, Token, body: false);
	}

	private void RequestCancellation() => _interpreter.Scheduler.Post(Cancel);

	private void Cancel()
	{
		if (_completion.IsCompleted)
			return;
		_closed = true;
		_cancellationRequested = true;
		_token.Cancel();
	}

	private void StartParticipant(KValue callable, KValue argument, bool body)
	{
		KTask task;
		try
		{
			if (callable.Ref is KClrDelegate or FunctionDef { IsNative: true })
			{
				KValue result = _interpreter.RunValue(callable, argument);
				task = result.Ref as KTask ?? KTask.FromResult(result);
			}
			else
			{
				task = _interpreter.StartAsync(callable, argument);
			}
		}
		catch (KernPanic failure)
		{
			task = KTask.FromError(failure);
		}

		if (task.IsCompleted)
			ParticipantFinished(task, body);
		else
			task.OnCompleted(completed => ParticipantFinished(completed, body), _interpreter.Scheduler);
	}

	private void ParticipantFinished(KTask task, bool body)
	{
		if (body)
			_closed = true;
		if (task.IsFaulted && !_cancellationRequested)
		{
			_failure = task.Error;
			Cancel();
		}
		else if (task.IsCanceled)
		{
			Cancel();
		}

		if (--_pending != 0)
			return;

		_parentRegistration.Dispose();
		if (_failure is not null)
			_completion.Fail(_failure);
		else if (_cancellationRequested || _parent?.IsCancelled == true)
			_completion.TrySetCanceled();
		else
			_completion.Complete(KValue.Void);
	}
}

[KernType("task_group")]
public static class TaskGroupMembers
{
	/// <summary>Токен отмены области, доступный телу группы.</summary>
	[KernProperty]
	[KernReturn("cancel_token")]
	public static KValue Token(KNativeBox self) => ((TaskGroup)self.Value).Token;

	/// <summary>Запускает дочернюю задачу и передаёт ей токен группы.</summary>
	[KernMember]
	public static void Start(KNativeBox self, [KernParameterType("fun(cancel_token)->task<void>")] KValue factory) =>
		((TaskGroup)self.Value).Start(factory);

	/// <summary>Запускает дочернюю задачу с результатом и передаёт ей токен группы.</summary>
	[KernMember]
	public static void Start<T>(KNativeBox self, [KernParameterType("fun(cancel_token)->task<T>")] KValue factory) =>
		((TaskGroup)self.Value).Start(factory);
}
