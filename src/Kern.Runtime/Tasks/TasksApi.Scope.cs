using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Tasks;

public static partial class TasksApi
{
	/// <summary>Выполняет тело области и дожидается всех её задач.</summary>
	[KernStatic]
	[KernReturn("task<void>")]
	public static KValue Scope(Interpreter interpreter, [KernParameterType("fun(task_group)->task<void>")] KValue body) =>
		KValue.Obj(TaskGroup.Run(interpreter, body, parent: null));

	/// <summary>Выполняет область с кооперативной отменой от родительского токена.</summary>
	[KernStatic]
	[KernReturn("task<void>")]
	public static KValue Scope(Interpreter interpreter, [KernParameterType("fun(task_group)->task<void>")] KValue body,
		[KernParameterType("cancel_token")] KValue parent) =>
		KValue.Obj(TaskGroup.Run(interpreter, body, CancelTokenApi.RequireValue(parent)));
}
