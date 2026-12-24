using Kern.Bytecode;
using Kern.Vm.Native;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

public sealed partial class Interpreter
{
	// Список неизменяемый: дочерние корутины сохраняют ограничения вызывающей функции
	// даже после возврата из неё. Обычные вызовы без #[needs] узлов не создают.
	internal sealed record PathScope(FunctionDef Owner, PathScope? Parent);
	private readonly AsyncLocal<PathScope?> _pathScope = new();
	internal PathScope? CurrentPathScope => _pathScope.Value;

	private static PathScope? EnterScope(FunctionDef function, PathScope? parent) =>
		function.Attributes.Exists(a => a.Name == "needs") ? new PathScope(function, parent) : parent;

	private void EnterScope(FunctionDef function)
	{
		if (function.Attributes.Count > 0 && function.Attributes.Exists(a => a.Name == "needs"))
			_pathScope.Value = new PathScope(function, _pathScope.Value);
	}


	/// <summary>Снять аргументы со стека и вызвать нативную привязку, положив результат на их место.</summary>
	private void InvokeNative(FunctionDef function, int argc, ref OperandStack stack, KType[]? typeArgs)
	{
		KValue[] arguments = new KValue[argc];
		for (int i = argc - 1; i >= 0; i--)
			arguments[i] = stack.Pop();
		stack.Push(InvokeNative(function, arguments, typeArgs));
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
		FunctionDef function, KValue[] arguments, KType[]? typeArgumentsOverride = null)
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
		for (var scope = _pathScope.Value; scope is not null; scope = scope.Parent)
			FileCapabilityScope.Check(function, scope.Owner, arguments, _capabilityRoot);
		return TagNativeResult(binding.Invoke(this, arguments, typeArguments), function.ReturnType);
	}
}
