using System.Runtime.InteropServices;
using Kern.Binding.Attributes;
using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Ffi.Native;

/// <summary>Явное владение указателем. До close() сборщик мусора не вправе освобождать делегат.</summary>
[KernType("native_callback")]
public sealed class KernNativeCallback : IDisposable
{
	private GCHandle _root;
	private readonly nint _pointer;

	internal KernNativeCallback(Interpreter interpreter, string signature, KValue function)
	{
		var parsed = NativeSignature.ParseCallback(signature);
		var definition = function.Ref switch
		{
			FunctionDef direct => direct,
			KClosure closure => closure.Function,
			KClrDelegate => null,
			_ => throw new KernPanic("ffi.callback: нужна функция"),
		};
		if (definition is not null)
		{
			if ((definition.Flags & (MemberFlags.Async | MemberFlags.Generator)) != 0)
				throw new KernPanic("ffi.callback: нужна синхронная функция");
			if (definition.ParamCount != parsed.Params.Length)
				throw new KernPanic("ffi.callback: число параметров не совпадает с сигнатурой");
		}
		State = new CallbackState(interpreter, function, parsed);
		Signature = parsed.ToString();
		var callback = NativeCallbackFactory.Create(State, parsed);
		_pointer = callback.Pointer;
		// Только C-библиотека знает, когда кончились регистрации. Финализатор здесь небезопасен.
		_root = GCHandle.Alloc(callback.Delegate);
	}

	internal CallbackState State { get; }
	internal string Signature { get; }
	internal nint Pointer => !State.Closed ? _pointer : throw new KernPanic("ffi: обратный вызов уже закрыт");

	public void Dispose()
	{
		if (State.Close())
			_root.Free();
	}
}

[KernType("native_callback")]
public static class NativeCallbackApi
{
	private static KernNativeCallback Get(KNativeBox self) => (KernNativeCallback)self.Value;

	[KernProperty]
	public static string Signature(KNativeBox self) => Get(self).Signature;

	[KernProperty]
	public static bool Closed(KNativeBox self) => Get(self).State.Closed;

	/// <summary>Указатель для параметров ptr. После close() запрещено использовать ранее полученные адреса.</summary>
	[KernProperty]
	public static long Pointer(KNativeBox self) => Get(self).Pointer;

	/// <summary>Поднять первую сохранённую ошибку, если обработчик завершился паникой.</summary>
	[KernMember]
	public static void Check(KNativeBox self) => Get(self).State.Check();

	/// <summary>Освободить делегат после отмены регистрации и завершения всех нативных вызовов.</summary>
	[KernMember]
	public static void Close(KNativeBox self) => Get(self).Dispose();
}
