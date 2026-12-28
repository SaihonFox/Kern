using Kern.Binding.Attributes;
using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Runtime.Core;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Js;

[KernModule("kern.js")]
public static class JsApi
{
	[KernMember]
	[KernReturn("result<str, str>")]
	public static KValue Call(Interpreter interpreter, string name, string json) =>
		Reply(interpreter, "1Для js.call нужен браузерный хост Kern");

	[KernMember]
	[KernReturn("result<str, str>")]
	public static KValue Register(Interpreter interpreter, string name,
		[KernParameterType("fun(str)->result<str,str>")] KValue handler) =>
		Reply(interpreter, "1Для js.register нужен браузерный хост Kern");

	// Первым символом передаём тег результата, остальное — JSON или текст ошибки.
	private static KValue Reply(Interpreter vm, string response)
	{
		var type = vm.Types.Prim(PrimKind.Str);
		var text = KValue.Str(response[1..]);
		return response[0] == '0' ? KernResults.Ok(vm, type, text) : KernResults.Err(vm, type, text);
	}

	public static void Bind(NativeTable table, Func<string, string, string> call,
		Func<string, Interpreter, KValue, string> register)
	{
		table.Add("kern.js|call|m|1|str,str", 2, (vm, args, _) =>
			Reply(vm, call(args[0].AsStr, args[1].AsStr)));
		table.Add("kern.js|register|m|1|str,fun(str)->result<str,str>", 2, (vm, args, _) =>
			Reply(vm, register(args[0].AsStr, vm, args[1])));
	}
}
