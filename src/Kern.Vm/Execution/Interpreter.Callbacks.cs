using Kern.Bytecode;
using Kern.Vm.Async;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

public sealed partial class Interpreter
{
#if KERN_TINY
	// Для вызовов через рефлексию в статической сборке std исполнять тело может только Tiny.
	public Func<FunctionDef, KValue[], KValue>? TinyInvoke { get; set; }

	public static object TinyRange(KValue[] items) => new KRange(items[0], items[1], items[2], items[3].AsBool);
#endif

	/// <summary>
	/// Вызвать функцию-значение (функцию или замыкание) — используется нативами
	/// (<c>list.map</c>, комбинаторы задач) и тестами.
	/// </summary>
	public KValue RunValue(KValue callable, params KValue[] args)
	{
		args ??= [];
		EnsureStaticInitialized();
		if (callable.Ref is KClrDelegate clrDelegate)
			return clrDelegate.Invoke(this, args);
		if (callable.Ref is FunctionDef { IsNative: true } nativeTarget)
		{
			if (args.Length != nativeTarget.ParamCount)
				throw new KernPanic(
					$"функция '{nativeTarget.Name}' ожидает {nativeTarget.ParamCount} аргументов, передано {args.Length}");
			return InvokeNative(nativeTarget, args);
		}
#if KERN_TINY
		if (callable.Ref is FunctionDef method && TinyInvoke != null) return TinyInvoke(method, args);
		throw new KernPanic("Ожидалась функция Tiny VM");
#else
		ExecutionState state = callable.Ref switch
		{
			KClosure closure => CreateState(closure.Function, args, closure.Captures, closure.TypeArgs),
			FunctionDef function => CreateState(function, args, null),
			_ => throw new KernPanic($"RunValue: ожидалась функция, получено {callable.TypeName}"),
		};
		return ExecuteToCompletion(state);
#endif
	}

	/// <summary>
	/// Синоним <see cref="RunValue(KValue, KValue[])"/> для рантайма: выполнить
	/// функцию-значение в этой VM (в том числе в форке рабочего потока).
	/// </summary>
	public KValue CallFunction(KValue callable, params KValue[] args) => RunValue(callable, args);

	/// <summary>
	/// Запустить функцию-значение как отдельную задачу в этой VM (spec round 23):
	/// корутина выполняется до первого <c>await</c>, дальше её ведёт планировщик.
	/// Нужен комбинаторам (<c>tasks.run</c>, <c>tasks.retry</c>) и пулам.
	/// </summary>
	public KTask StartAsync(KValue callable, params KValue[] args) => StartAsync(callable, args, null);

	private KTask StartAsync(KValue callable, KValue[] args, KType[]? typeArgs)
	{
		args ??= [];
		EnsureStaticInitialized();
		if (callable.Ref is KClrDelegate clrDelegate)
		{
#if KERN_TINY
			var result = clrDelegate.Invoke(this, args);
			return result.Ref as KTask ?? KTask.FromResult(result);
#else
			return KTask.FromResult(clrDelegate.Invoke(this, args));
#endif
		}
#if KERN_TINY
		throw new KernPanic("Ожидалась асинхронная функция Tiny VM");
#else
		ExecutionState state = callable.Ref switch
		{
			KClosure closure => CreateState(closure.Function, args, closure.Captures, closure.TypeArgs),
			FunctionDef { IsNative: true } native => throw new KernPanic(
				$"StartAsync: нативную функцию '{native.Name}' нельзя запустить как задачу"),
			FunctionDef function => CreateState(function, args, null, typeArgs),
			_ => throw new KernPanic($"StartAsync: ожидалась функция, получено {callable.TypeName}"),
		};
		var task = new KTask();
		state.CompletionTask = task;
		Pump(state);
		return task;
#endif
	}
}
