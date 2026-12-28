using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Runtime.Core;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.WasmHost;

internal static class HostRunner
{
	public static async Task<int> RunAsync(string[] args)
	{
		try
		{
			var module = KbcReader.Read(WasmProgram.Read());
			var table = CoreNativeTable.Create();
			table.AddRange(StdNativeTable.Create());
#if KERN_BROWSER
			KernExports.Bind(table);
#else
			table.AddRange(WasiFileTable.Create());
#endif
			var vm = new Interpreter(module, new StaticNativeResolver(table));
			KValue[] values = module.FunctionPool[module.EntryPoint].ParamCount == 1
				? [KValue.Obj(new KList(vm.Types.Prim(PrimKind.Str), args.Select(KValue.Str)))]
				: [];
			// Run блокирует поток на await. Здесь VM возвращает управление хосту.
			var task = vm.StartAsync(KValue.Obj(module.FunctionPool[module.EntryPoint]), values);
			while (!task.IsCompleted)
			{
				vm.Scheduler.RunUntilIdle();
				if (!task.IsCompleted)
					await vm.Scheduler.WaitForExternalAsync();
			}
			var result = task.Unwrap();
			return result.Kind == ValueKind.I32 ? result.AsI32 : 0;
		}
		catch (WasmExitException exit)
		{
			return exit.Code;
		}
		catch (Exception error)
		{
			Console.Error.WriteLine($"ошибка выполнения Kern: {error.Message}");
			return 1;
		}
	}
}
