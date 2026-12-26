using Kern.Bytecode;
using Kern.Vm.Native;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

public sealed partial class Interpreter
{
	// Список неизменяемый: дочерние корутины сохраняют ограничения вызывающей функции
	// даже после возврата из неё. Вызовы без ограничений узлов не создают.
	internal sealed record PathScope(FunctionDef Owner, PathScope? Parent);
	private readonly AsyncLocal<PathScope?> _pathScope = new();
	private PathScope? InheritedScope { get; init; }
	internal PathScope? CurrentPathScope => _pathScope.Value ?? InheritedScope;

	private static bool HasScope(FunctionDef function) =>
		function.Attributes.Exists(a => a.Name is "needs" or AttributeUse.PackagePermissions or AttributeUse.PackageBoundary);

	private static PathScope? EnterScope(FunctionDef function, PathScope? parent) =>
		HasScope(function) ? new PathScope(function, parent) : parent;

	private void EnterScope(FunctionDef function)
	{
		if (HasScope(function))
			_pathScope.Value = new PathScope(function, CurrentPathScope);
	}

	private static void CheckPackages(PathScope? scope, string capability, string function)
	{
		for (; scope is not null; scope = scope.Parent)
		{
			foreach (var marker in scope.Owner.Attributes)
			{
				bool boundary = marker.Name == AttributeUse.PackageBoundary;
				if (!boundary && marker.Name != AttributeUse.PackagePermissions)
					continue;
				int start = boundary ? 1 : 0;
				if (marker.Args.Count > start && marker.Args.FindIndex(start,
					arg => arg.Kind == KConstKind.Str && arg.AsStr == capability) >= 0)
					continue;
				var origin = boundary ? marker : scope.Owner.Attributes.Find(a => a.Name == AttributeUse.Package);
				string name = origin?.Args is [{ Kind: KConstKind.Str } first, ..] ? first.AsStr : scope.Owner.Name;
				throw new KernPanic($"пакет '{name}' не разрешает capability '{capability}' для вызова '{function}'");
			}
		}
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
		var scopes = EnterScope(function, CurrentPathScope);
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
		// Каталог дополняет требования старого .kbc, включая индексы аргументов с путями.
		if (scopes is not null || Capabilities is not null)
		{
			var requirements = function.Attributes;
			foreach (var requirement in binding.Requirements)
			{
				if (function.Attributes.Exists(a => a.Name == requirement.Name && a.Args.SequenceEqual(requirement.Args)))
					continue;
				Capabilities?.Check(requirement, function.Name);
				if (ReferenceEquals(requirements, function.Attributes))
					requirements = [.. function.Attributes];
				requirements.Add(requirement);
			}
			if (scopes is not null)
			{
				foreach (var attribute in requirements)
					if (attribute.Name == "kern.capability" && attribute.Args.Count > 0)
						CheckPackages(scopes, attribute.Args[0].AsStr, function.Name);
				for (var scope = scopes; scope is not null; scope = scope.Parent)
					if (scope.Owner.Attributes.Exists(a => a.Name == "needs"))
						FileCapabilityScope.Check(function, scope.Owner, arguments, _capabilityRoot, requirements);
			}
		}
		return TagNativeResult(binding.Invoke(this, arguments, typeArguments), function.ReturnType);
	}
}
