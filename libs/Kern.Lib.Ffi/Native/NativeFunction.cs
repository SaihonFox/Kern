using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Ffi.Native;

/// <summary>
/// Найденная функция библиотеки: <c>f.call([...])</c>. Типы задаются сигнатурой
/// <c>"i64(str)"</c>; вызов идёт через P/Invoke-переходник, построенный по сигнатуре,
/// с соглашением из сигнатуры (по умолчанию <c>cdecl</c>).
/// </summary>
[KernType("native_fn")]
public sealed class KernNativeFn
{
	private delegate object? Caller(Delegate target, object?[] arguments);

	private readonly KernNativeLib _library;
	private readonly string _name;
	private readonly NativeSignature _signature;
	private readonly Delegate _target;
	private readonly Caller _caller;

	internal KernNativeFn(
		KernNativeLib library,
		string name,
		nint address,
		NativeSignature signature)
	{
		_library = library;
		_name = name;
		_signature = signature;
		_target = Marshal.GetDelegateForFunctionPointer(
			address, NativeDelegateType.For(signature));
		_caller = Build(signature, _target.GetType());
	}

	public string Name => _name;

	public string Signature => _signature.ToString();

	internal KValue Call(Interpreter? interpreter, KValue value)
	{
		_library.ThrowIfClosed();
		if (value.Ref is not KList list)
			throw new KernPanic("ffi: call ожидает list аргументов");
		if (list.Count != _signature.Params.Length)
			throw new KernPanic(
				$"ffi: '{_name}' ожидает {_signature.Params.Length} аргументов, передано {list.Count}");

		var context = new NativeCallContext(interpreter);
		var native = new object?[list.Count];
		try
		{
			for (var index = 0; index < list.Count; index++)
				native[index] = context.MarshalArgument(list[index], _signature.Params[index]);

			object? returned = _caller(_target, native);
			context.ThrowCallbackError();
			context.WriteBack();
			return NativeMarshal.FromNative(returned, _signature.Return);
		}
		finally
		{
			context.Dispose();
		}
	}

	private static Caller Build(NativeSignature signature, Type delegateType)
	{
		Type[] parameters = [.. signature.Params.Select(parameter => parameter.Clr)];
		Type result = signature.Return.Clr;
		var method = new DynamicMethod(
			"ffi_invoke",
			typeof(object),
			[typeof(Delegate), typeof(object[])],
			typeof(KernNativeFn).Module,
			skipVisibility: true);
		ILGenerator il = method.GetILGenerator();
		il.Emit(OpCodes.Ldarg_0);
		il.Emit(OpCodes.Castclass, delegateType);
		for (var index = 0; index < parameters.Length; index++)
		{
			il.Emit(OpCodes.Ldarg_1);
			il.Emit(OpCodes.Ldc_I4, index);
			il.Emit(OpCodes.Ldelem_Ref);
			il.Emit(OpCodes.Unbox_Any, parameters[index]);
		}

		il.Emit(OpCodes.Callvirt, delegateType.GetMethod("Invoke")!);
		if (result == typeof(void))
		{
			il.Emit(OpCodes.Ldnull);
		}
		else
		{
			il.Emit(OpCodes.Box, result);
		}

		il.Emit(OpCodes.Ret);
		return (Caller)method.CreateDelegate(typeof(Caller));
	}

	internal static KernNativeFn Require(KNativeBox self) => self.Value switch
	{
		KernNativeFn function => function,
		_ => throw new KernPanic($"native_fn: ожидалась функция, получено {self.Value.GetType().Name}"),
	};
}

/// <summary>Члены типа <c>native_fn</c>.</summary>
[KernType("native_fn")]
public static class NativeFnApi
{
	[KernProperty]
	public static string Name(KNativeBox self) => KernNativeFn.Require(self).Name;

	[KernProperty]
	public static string Signature(KNativeBox self) => KernNativeFn.Require(self).Signature;

	/// <summary>
	/// <c>f.call([args])</c>: аргументы передаются списком. Для примитивного параметра
	/// <c>*T</c> используется <c>shared&lt;T&gt;</c>, в который записывается результат.
	/// </summary>
	[KernMember]
	public static KValue Call(KNativeBox self, Interpreter interpreter, KValue arguments) =>
		KernNativeFn.Require(self).Call(interpreter, arguments);

	/// <summary>Прямой вызов из C#-тестов, где интерпретатор не нужен (без callbacks).</summary>
	[KernIgnore]
	public static KValue Call(KNativeBox self, KValue arguments) =>
		KernNativeFn.Require(self).Call(null, arguments);
}
