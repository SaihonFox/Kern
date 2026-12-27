using Kern.Bytecode;
using Kern.Compiler.Semantics.Attributes;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Modules;
using Kern.Compiler.Semantics.Overloads;
using Kern.Compiler.Semantics.Types;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	internal IReadOnlyDictionary<string, ModuleScope>? ProjectScopes { get; init; }

	private static string? ReplacementName(AttributeUse attribute) =>
		DeprecatedOption(attribute, "replace") is { Kind: KConstKind.Str } name ? name.AsStr : null;

	private void ValidateDeprecatedReplacements()
	{
		var functions = _module.Functions.Values.SelectMany(group => group)
			.Concat(_module.Extensions.Values.SelectMany(group => group.Functions))
			.Concat(_module.Types.Values.SelectMany(type => type.Members.Functions.Values
				.SelectMany(group => group).Where(method => method.Owner == type)));
		foreach (var function in functions)
		{
			if (function.Declaration is null ||
				AttributeCatalog.Find(function.Attributes, "deprecated") is not { } attribute ||
				ReplacementName(attribute) is not { } name)
				continue;

			if (FindReplacement(function, name) is null)
			{
				var node = ConditionalCompilation.AttributesOf(function.Declaration)
					.FirstOrDefault(item => item.Name == "deprecated");
				Report("KRN2101", $"В #[deprecated] для '{function.Name}' требуется единственная совместимая функция замены '{name}'",
					node?.Span ?? function.Declaration.Span);
			}
		}
	}

	// Ищем замену в модуле объявления, а не в модуле вызова. Порядок привязки файлов не важен.
	private FunctionSymbol? FindReplacement(FunctionSymbol old, string name)
	{
		if (old.Name == name)
			return null;
		IEnumerable<FunctionSymbol> candidates;
		if (old.Owner is { } owner)
			candidates = owner.Members.GetFunctions(name);
		else
		{
			bool Declares(ModuleScope scope) => old.ReceiverType is { } receiver
				? scope.Module.FindExtensions(receiver)?.Functions.Contains(old) == true
				: scope.Module.GetFunctions(old.Name).Contains(old);
			var scope = Declares(_moduleScope) ? _moduleScope : ProjectScopes?.Values.FirstOrDefault(Declares);
			if (scope is null)
				return null;
			candidates = old.ReceiverType is { } receiver
				? scope.FindExtensionsFor(receiver).SelectMany(group => group.GetFunctions(name))
				: scope.GetFunctions(name);
		}
		var matches = candidates.Where(candidate => CompatibleReplacement(old, candidate)).Take(2).ToArray();
		return matches.Length == 1 ? matches[0] : null;
	}

	private static bool CompatibleReplacement(FunctionSymbol old, FunctionSymbol target)
	{
		if (old.Kind != target.Kind || old.IsStatic != target.IsStatic || old.IsAsync != target.IsAsync ||
			old.GenericArity != target.GenericArity || old.Parameters.Count != target.Parameters.Count)
			return false;
		var substitution = new Dictionary<string, KernType>(StringComparer.Ordinal);
		for (int i = 0; i < target.GenericArity; i++)
			substitution[target.GenericParameters[i].Name] = old.GenericParameters[i];
		KernType? Map(KernType? type) => type is null ? null : TypeSubstitution.Apply(type, substitution);

		if (old.ReturnType != Map(target.ReturnType) || old.ReceiverType != Map(target.ReceiverType))
			return false;
		for (int i = 0; i < old.GenericArity; i++)
		{
			var from = old.GenericParameters[i];
			var to = target.GenericParameters[i];
			if (to.Constraints.Any(type => !from.Constraints.Contains(Map(type)!)) ||
				to.RequiresConstructor && (!from.RequiresConstructor ||
					!from.ConstructorParameters.SequenceEqual(to.ConstructorParameters.Select(Map))))
				return false;
		}
		for (int i = 0; i < old.Parameters.Count; i++)
		{
			var from = old.Parameters[i];
			var to = target.Parameters[i];
			if (from.Type != Map(to.Type) || from.Passing != to.Passing || from.IsVararg != to.IsVararg ||
				from.HasDefault && !to.HasDefault)
				return false;
		}
		return true;
	}

	// Проверяем выбор перегрузки ещё раз с исходными именованными аргументами. Привязку
	// самих выражений не повторяем: она могла бы продублировать диагностику и захваты.
	private bool CanReplace(FunctionSymbol old, string name, CallArguments call, ModuleScope? qualifier)
	{
		if (call.Name is null || call.Arguments.Any(arg => IsError(arg.Type)) ||
			FindReplacement(old, name) is not { } replacement)
			return false;

		IReadOnlyList<FunctionSymbol> visible;
		if (qualifier is not null)
			visible = qualifier.GetFunctions(name);
		else if (old.Owner is { } owner)
			visible = [.. (call.ReceiverType is { } receiver ? OwnerOf(receiver) ?? owner : owner)
				.Members.GetFunctions(name).Where(method => method.IsStatic == old.IsStatic)];
		else if (call.ReceiverType is { } receiver)
		{
			if (OwnerOf(receiver)?.Members.GetFunctions(name).Count > 0 || NativeMembers(receiver, name).Any())
				return false;
			visible = [.. _moduleScope.FindExtensionsFor(receiver).SelectMany(group => group.GetFunctions(name))];
		}
		else
		{
			if (_scope.Lookup(name) is not null || VisibleType(name) is not null || VisibleGlobal(name) is not null ||
				_current?.Owner?.Members.GetFunctions(name).Count > 0 || BuiltinCatalog.Any(f => f.Name == name))
				return false;
			visible = VisibleFunctions(name);
		}

		var updated = new CallArguments(call.Arguments, call.ReceiverType, call.ExplicitTypeArguments, call.Span, name);
		var result = OverloadResolver.Resolve(visible, updated, this);
		return result.Success && result.Function == replacement &&
			result.Arguments.All(arg => arg.Argument?.Name is not { } argumentName ||
				old.Parameters[arg.ParameterIndex].Name == argumentName);
	}
}
