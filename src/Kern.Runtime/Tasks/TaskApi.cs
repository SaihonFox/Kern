using Kern.Binding.Attributes;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Tasks;

/// <summary>Члены <c>task&lt;T&gt;</c> (spec round 23).</summary>
[KernType("task", GenericArity = 1)]
public static class TaskApi
{
	[KernProperty]
	public static bool Done(KValue self) => Require(self).IsCompleted;

	[KernProperty]
	public static bool Failed(KValue self) => Require(self).IsFaulted;

	[KernProperty]
	public static bool Cancelled(KValue self) => Require(self).IsCanceled;

	[KernProperty]
	[KernReturn("str?")]
	public static KValue Error(KValue self) =>
		Require(self).Error is { } error ? KValue.Str(error.Message) : KValue.Nil;

	[KernMember]
	public static void Cancel(KValue self) => Require(self).Cancel();

	[KernProperty]
	[KernReturn("T")]
	public static KValue Result(Interpreter interpreter, KValue self) => Require(self).GetResult(interpreter);

	private static KTask Require(KValue self) => self.Ref as KTask
		?? throw new KernPanic($"task: ожидалась задача, получено {self.TypeName}");
}
