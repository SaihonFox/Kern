using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Ffi.Native;

/// <summary>
/// Обратный вызов C-функции в Kern. Исключение не пробрасывается через нативные кадры:
/// оно запоминается и поднимается после возврата из C-функции.
/// </summary>
internal sealed class CallbackState
{
	private readonly Interpreter _interpreter;
	private readonly KValue _function;
	private readonly NativeSignature _signature;
	private readonly int _ownerThread = Environment.CurrentManagedThreadId;
	private readonly ConcurrentDictionary<int, Interpreter> _forks = new();
	private readonly Lock _gate = new();
	private Exception? _error;

	public CallbackState(Interpreter interpreter, KValue function, NativeSignature signature)
	{
		_interpreter = interpreter;
		_function = function;
		_signature = signature;
	}

	public Exception? Error
	{
		get
		{
			lock (_gate)
				return _error;
		}
	}

	public object? Invoke(object?[] arguments)
	{
		if (Error is not null)
			return DefaultReturn();

		try
		{
			var values = new KValue[arguments.Length];
			for (var index = 0; index < arguments.Length; index++)
				values[index] = NativeMarshal.FromNative(arguments[index], _signature.Params[index].Type);

			Interpreter interpreter = Environment.CurrentManagedThreadId == _ownerThread
				? _interpreter
				: _forks.GetOrAdd(Environment.CurrentManagedThreadId, _ => _interpreter.Fork());
			KValue result = interpreter.RunValue(_function, values);
			return _signature.Return.Kind == NativeKind.Void
				? null
				: NativeMarshal.ToNative(result, _signature.Return);
		}
		catch (Exception exception)
		{
			lock (_gate)
				_error ??= Unwrap(exception);
			return DefaultReturn();
		}
	}

	private object? DefaultReturn()
	{
		if (_signature.Return.Kind == NativeKind.Void)
			return null;
		Type type = _signature.Return.Clr;
		return type.IsValueType ? Activator.CreateInstance(type) : null;
	}

	private static Exception Unwrap(Exception exception) =>
		exception is TargetInvocationException { InnerException: { } inner } ? inner : exception;
}

/// <summary>Создаёт cdecl-делегат и машинный указатель для Kern-функции.</summary>
internal static class NativeCallbackFactory
{
	public static (Delegate Delegate, nint Pointer) Create(
		CallbackState state,
		NativeSignature signature)
	{
		Type delegateType = CallbackDelegateType.For(signature);
		ParameterExpression[] parameters = [.. signature.Params.Select(
			(parameter, index) => Expression.Parameter(parameter.Clr, $"a{index}"))];
		NewArrayExpression boxed = Expression.NewArrayInit(
			typeof(object),
			[.. parameters.Select(parameter => (Expression)Expression.Convert(parameter, typeof(object)))]);
		MethodInfo invoke = typeof(CallbackState).GetMethod(nameof(CallbackState.Invoke))!;
		Expression call = Expression.Call(Expression.Constant(state), invoke, boxed);
		Expression body = signature.Return.Kind == NativeKind.Void
			? Expression.Block(call, Expression.Empty())
			: Expression.Convert(call, signature.Return.Clr);
		Delegate callback = Expression.Lambda(delegateType, body, parameters).Compile();
		nint pointer = Marshal.GetFunctionPointerForDelegate(callback);
		return (callback, pointer);
	}
}

internal static class CallbackDelegateType
{
	private static readonly Type[] Functions =
	[
		typeof(NativeFunc0<>),
		typeof(NativeFunc1<,>),
		typeof(NativeFunc2<,,>),
		typeof(NativeFunc3<,,,>),
		typeof(NativeFunc4<,,,,>),
		typeof(NativeFunc5<,,,,,>),
		typeof(NativeFunc6<,,,,,,>),
		typeof(NativeFunc7<,,,,,,,>),
		typeof(NativeFunc8<,,,,,,,,>),
	];

	private static readonly Type[] Actions =
	[
		typeof(NativeAction0),
		typeof(NativeAction1<>),
		typeof(NativeAction2<,>),
		typeof(NativeAction3<,,>),
		typeof(NativeAction4<,,,>),
		typeof(NativeAction5<,,,,>),
		typeof(NativeAction6<,,,,,>),
		typeof(NativeAction7<,,,,,,>),
		typeof(NativeAction8<,,,,,,,>),
	];

	public static Type For(NativeSignature signature)
	{
		int count = signature.Params.Length;
		if (count >= Functions.Length)
			throw new KernPanic($"ffi: обратный вызов поддерживает не более 8 аргументов, получено {count}");
		Type[] parameters = [.. signature.Params.Select(parameter => parameter.Clr)];
		if (signature.Return.Kind == NativeKind.Void)
			return count == 0 ? Actions[0] : Actions[count].MakeGenericType(parameters);
		return Functions[count].MakeGenericType([.. parameters, signature.Return.Clr]);
	}
}

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate TResult NativeFunc0<TResult>();

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate TResult NativeFunc1<T0, TResult>(T0 a0);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate TResult NativeFunc2<T0, T1, TResult>(T0 a0, T1 a1);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate TResult NativeFunc3<T0, T1, T2, TResult>(T0 a0, T1 a1, T2 a2);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate TResult NativeFunc4<T0, T1, T2, T3, TResult>(T0 a0, T1 a1, T2 a2, T3 a3);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate TResult NativeFunc5<T0, T1, T2, T3, T4, TResult>(
	T0 a0, T1 a1, T2 a2, T3 a3, T4 a4);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate TResult NativeFunc6<T0, T1, T2, T3, T4, T5, TResult>(
	T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate TResult NativeFunc7<T0, T1, T2, T3, T4, T5, T6, TResult>(
	T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5, T6 a6);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate TResult NativeFunc8<T0, T1, T2, T3, T4, T5, T6, T7, TResult>(
	T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5, T6 a6, T7 a7);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void NativeAction0();

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void NativeAction1<T0>(T0 a0);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void NativeAction2<T0, T1>(T0 a0, T1 a1);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void NativeAction3<T0, T1, T2>(T0 a0, T1 a1, T2 a2);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void NativeAction4<T0, T1, T2, T3>(T0 a0, T1 a1, T2 a2, T3 a3);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void NativeAction5<T0, T1, T2, T3, T4>(T0 a0, T1 a1, T2 a2, T3 a3, T4 a4);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void NativeAction6<T0, T1, T2, T3, T4, T5>(
	T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void NativeAction7<T0, T1, T2, T3, T4, T5, T6>(
	T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5, T6 a6);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void NativeAction8<T0, T1, T2, T3, T4, T5, T6, T7>(
	T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5, T6 a6, T7 a7);
