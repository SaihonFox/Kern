using Kern.Bytecode;
using Kern.Vm.Native;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

public sealed partial class Interpreter
{
	private readonly System.Threading.AsyncLocal<FunctionDef?> _nativeCaller = new();

	/// <summary>Снять аргументы со стека и вызвать нативную привязку, положив результат на их место.</summary>
	private void InvokeNative(FunctionDef function, int argc, ref OperandStack stack, FunctionDef caller)
	{
		KValue[] arguments = new KValue[argc];
		for (int i = argc - 1; i >= 0; i--)
			arguments[i] = stack.Pop();
		stack.Push(InvokeNative(function, arguments, caller));
	}

	/// <summary>
	/// Вызов нативного члена через <see cref="INativeResolver"/>; результат кэшируется по
	/// <see cref="FunctionDef.NativeKey"/>. Reified-аргументы берутся из пула подписей.
	/// </summary>
	public KValue RunNativeMethod(FunctionDef function, KValue[] arguments, KType[] typeArguments)
	{
		if (!function.IsNative)
			throw new KernPanic($"функция '{function.Name}' не является нативной");
		return InvokeNative(function, arguments, typeArgumentsOverride: typeArguments);
	}

	/// <summary>Проверяет тип аргумента, переданного рефлексией в нативный член.</summary>
	public bool MatchesNativeMemberType(KValue value, KType expected) => expected switch
	{
		KPrimType { Prim: PrimKind.Object } => true,
		KPrimType { Prim: PrimKind.Type } => value.Ref is KType,
		KNullableType nullable => value.Kind == ValueKind.Nil || MatchesNativeMemberType(value, nullable.Inner),
		KUnionType union => union.Members.Any(member => MatchesNativeMemberType(value, member)),
		_ => IsInstanceOf(InferType(value), expected),
	};

	private KValue InvokeNative(
		FunctionDef function, KValue[] arguments, FunctionDef? caller = null, KType[]? typeArgumentsOverride = null)
	{
		Capabilities?.Check(function);
		if (_natives is null)
			throw new KernPanic(
				$"нативная функция '{function.Name}' не может быть вызвана: резолвер нативов не подключён");
		string key = function.NativeKey ?? throw new KernPanic(
			$"нативная функция '{function.Name}' без NativeKey");
		if (!_nativeCache.TryGetValue(key, out NativeBinding? binding))
		{
			if (!_natives.TryResolve(key, out binding))
				throw new KernPanic($"нативная привязка '{key}' не найдена среди загруженных сборок");
			_nativeCache[key] = binding;
		}
		if (binding.ParameterCount != 0 && binding.ParameterCount != arguments.Length)
			throw new KernPanic(
				$"нативная функция '{key}' ожидает {binding.ParameterCount} аргументов, передано {arguments.Length}");

		KType[] typeArguments = typeArgumentsOverride ?? (function.NativeTypeArgs >= 0
			? [.. _module.TypeSigListPool[function.NativeTypeArgs].Select(index => _types.FromSig(_module.TypeSigPool[index]))]
			: []);
		FunctionDef? previousCaller = _nativeCaller.Value;
		caller ??= previousCaller;
		FileCapabilityScope.Check(function, caller, arguments, _capabilityRoot);
		_nativeCaller.Value = caller;
		try
		{
			return TagNativeResult(binding.Invoke(this, arguments, typeArguments), function.ReturnType);
		}
		finally
		{
			_nativeCaller.Value = previousCaller;
		}
	}
}
