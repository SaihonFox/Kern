using System.Runtime.InteropServices;
using System.Text;
using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Vm;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Tiny.Std;

/// <summary>Точка входа линковки std. Главная функция, кадры и замыкания остаются в C++.</summary>
internal static unsafe class Program
{
	[DllImport("kern_tiny", EntryPoint = "tiny_start")]
	private static extern int Start(int argc, nint* argv,
		delegate* unmanaged<nint, int, nint, nint, int> dispatch, delegate* unmanaged<nint, void> release);

	private static readonly StaticNativeResolver Functions = new(Library.Create());

	private static readonly KbcModule Schema = Library.Metadata();

	// Типы и планировщик нужны API библиотеки. В контексте нет исполняемых функций.
	[ThreadStatic] private static Interpreter? _context;
	internal static Interpreter Context => _context ??= CreateContext();

	private static Interpreter CreateContext()
	{
		return new Interpreter(Schema, Functions);
	}

	private static int Main(string[] args)
	{
		_ = Functions;
		Console.OutputEncoding = new UTF8Encoding(false);
		var argv = new nint[args.Length + 1];
		try
		{
			argv[0] = Marshal.StringToCoTaskMemUni(Environment.ProcessPath);
			for (int i = 0; i < args.Length; i++)
				argv[i + 1] = Marshal.StringToCoTaskMemUni(args[i]);
			fixed (nint* first = argv)
				return Start(argv.Length, first, &Dispatch, &Release);
		}
		finally
		{
			foreach (nint item in argv) Marshal.FreeCoTaskMem(item);
		}
	}

	[UnmanagedCallersOnly]
	private static void Release(nint handle) => GCHandle.FromIntPtr(handle).Free();

	[UnmanagedCallersOnly]
	private static int Dispatch(nint access, int id, nint arguments, nint result)
	{
		using var bridge = new Bridge(access);
		var previous = _context?.TinyInvoke;
		try
		{
			KValue[] args = bridge.ReadArguments(arguments);
			KValue value;
			if (id == -2)
				value = KValue.Str(Kern.Binding.Formatting.KernFormat.Value(args[0]));
			else if (id == -3 && args[0].Ref is KClrDelegate callable)
				value = callable.Invoke(Context, args[1..]);
			else if (id == -4)
				value = KValue.Bool(Context.MatchesNativeMemberType(args[0], Context.Types.FromSig(Schema.TypeSigPool[args[1].AsI32])));
			else if (id <= -5 && args[0].Ref is KObject { Native: IKProxyHandler handler } proxy)
				value = handler.Invoke(Context, proxy, Schema.FunctionPool[-5 - id], args);
			else if (id == -1 && args[0].Ref is KTask task)
			{
				while (!task.IsCompleted)
				{
					if (Context.Scheduler.HasWork) Context.Scheduler.RunUntilIdle();
					else Context.Scheduler.WaitForWork(TimeSpan.FromMilliseconds(50));
				}
				value = task.Unwrap();
			}
			else
			{
				var function = Schema.FunctionPool[id];
				string key = function.NativeKey!;
				if (!Functions.TryResolve(key, out var binding) || binding.ParameterCount != args.Length)
					throw new KernPanic($"Неизвестный вызов std: {key}");
				var types = bridge.TypeArguments(arguments);
				int list = function.NativeTypeArgs;
				if (types.Length == 0 && list >= 0)
					types = [.. Context.Module.TypeSigListPool[list].Select(i => Context.Types.FromSig(Context.Module.TypeSigPool[i]))];
				Context.TinyInvoke = bridge.InvokeMethod;
				value = key == "method_info|expression|g|1|method_info" &&
					args[0].Ref is KNativeBox { Value: Kern.Runtime.Reflection.KernMethodInfo { Method: { } method } }
					? Library.Expression(Schema.FunctionPool.IndexOf(method))
					: Context.RunNativeMethod(function, args, types);
			}
			bridge.WriteBack();
			bridge.Write(result, value);
			return 1;
		}
		catch (Exception ex)
		{
			bridge.WriteText(result, ex.Message);
			return 0;
		}
		finally
		{
			if (_context != null) _context.TinyInvoke = previous;
		}
	}
}
