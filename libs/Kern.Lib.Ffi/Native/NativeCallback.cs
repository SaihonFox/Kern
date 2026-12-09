using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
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
	private static readonly ModuleBuilder Module = AssemblyBuilder.DefineDynamicAssembly(
		new AssemblyName("Kern.Lib.Ffi.Callbacks"), AssemblyBuilderAccess.Run)
		.DefineDynamicModule("Kern.Lib.Ffi.Callbacks");
	private static readonly ConstructorInfo ConventionConstructor =
		typeof(UnmanagedFunctionPointerAttribute).GetConstructor([typeof(CallingConvention)])!;
	private static readonly Lock Gate = new();
	private static readonly Dictionary<string, Type> Types = new(StringComparer.Ordinal);

	public static Type For(NativeSignature signature)
	{
		int count = signature.Params.Length;
		if (count > 8)
			throw new KernPanic($"ffi: обратный вызов поддерживает не более 8 аргументов, получено {count}");

		string key = signature.ToString();
		lock (Gate)
		{
			if (!Types.TryGetValue(key, out Type? type))
			{
				type = Build(signature);
				Types.Add(key, type);
			}

			return type;
		}
	}

	private static Type Build(NativeSignature signature)
	{
		// Marshal.GetFunctionPointerForDelegate требует делегат без generic-параметров.
		TypeBuilder builder = Module.DefineType(
			$"KernFfiCallback_{Types.Count}",
			TypeAttributes.Public | TypeAttributes.Sealed,
			typeof(MulticastDelegate));
		builder.SetCustomAttribute(new CustomAttributeBuilder(
			ConventionConstructor, [CallingConvention.Cdecl]));

		ConstructorBuilder constructor = builder.DefineConstructor(
			MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName,
			CallingConventions.Standard,
			[typeof(object), typeof(nint)]);
		constructor.SetImplementationFlags(MethodImplAttributes.Runtime);

		MethodBuilder invoke = builder.DefineMethod(
			"Invoke",
			MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.NewSlot,
			signature.Return.Clr,
			[.. signature.Params.Select(parameter => parameter.Clr)]);
		invoke.SetImplementationFlags(MethodImplAttributes.Runtime);
		return builder.CreateType()!;
	}
}
