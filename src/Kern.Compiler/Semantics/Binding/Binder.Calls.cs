using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Modules;
using Kern.Compiler.Semantics.Overloads;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	/// <summary>
	/// Вызов без приёмника: модульная функция, встроенная функция prelude или статический
	/// метод. У статического метода нет приёмника-экземпляра, поэтому
	/// <see cref="BoundCallExpression.Receiver"/> остаётся null, а в байткод уходят только
	/// аргументы из параметров (M3-D3b). Этим же путём идут <c>T.method(...)</c> и вызов
	/// статического метода без квалификации внутри своего типа.
	/// </summary>
	private BoundExpression BindTargetlessCall(
		List<FunctionSymbol> candidates,
		string name,
		IReadOnlyList<CallArgumentNode> arguments,
		IReadOnlyList<TypeSyntax> typeArguments,
		TextSpan span,
		IReadOnlySet<FunctionSymbol>? preferred = null,
		TypeSymbol? clrOwner = null,
		TextSpan? memberSpan = null,
		ModuleScope? qualifier = null)
	{
		// Аргументы связываются до проверки кандидатов: иначе ошибки внутри аргументов
		// терялись бы при неизвестном имени функции.
		IReadOnlyList<KernType>? explicitTypes = null;
		if (typeArguments.Count > 0)
			explicitTypes = _resolver.ResolveAll(typeArguments, _typeScope);

		var (_, callArguments, byCallArgument) = BindArguments(arguments, candidates, null, explicitTypes, preferred);
		if (candidates.Count == 0)
		{
			Report("KRN2103", $"Неизвестная функция '{name}'", span);
			return new BoundErrorExpression(span);
		}

		var call = new CallArguments(callArguments, receiverType: null, explicitTypes, span, name);
		var resolution = OverloadResolver.Resolve(candidates, call, this, preferred);
		if (!resolution.Success)
		{
			if (clrOwner is null && candidates.Any(c => c.Kind == FunctionKind.Constructor))
				clrOwner = VisibleType(name);
			ReportCallFailure(resolution.Diagnostics, ClrHint(clrOwner, name, true, arguments.Count));
			return new BoundErrorExpression(span);
		}

		var ordered = BindResolvedArguments(resolution, byCallArgument, span);
		if (ordered is null)
			return new BoundErrorExpression(span);

		CheckPreconditions(resolution.Function!, ordered, span);
		RecordCapabilities(resolution.Function!, span);
		var returnType = CallResultType(resolution.Function!, resolution.ReturnType);
		WarnDeprecated(resolution.Function!, span, call, memberSpan, qualifier);
		return new BoundCallExpression(resolution.Function!, ordered, returnType, span)
		{
			TypeArguments = resolution.TypeArguments,
		};
	}

	private static string ClrHint(TypeSymbol? owner, string name, bool isStatic, int? arity = null)
	{
		if (owner is null || owner.SkippedMembers.Count == 0)
			return "";
		var matches = owner.SkippedMembers.Where(m => m.Name == name && m.Static == isStatic &&
			(arity is null || m.Arity == arity)).Select(m => m.Description).Take(3).ToArray();
		return matches.Length == 0 ? "" : ". Пропущено при use dotnet: " + string.Join("; ", matches);
	}

	private void ReportCallFailure(IReadOnlyList<Diagnostic> diagnostics, string hint)
	{
		for (int index = 0; index < diagnostics.Count; index++)
		{
			var diagnostic = diagnostics[index];
			_diagnostics.Add(index == 0 && hint.Length > 0
				? diagnostic with { Message = diagnostic.Message + hint }
				: diagnostic);
		}
	}

	/// <summary>
	/// Видимый тип результата вызова: у <c>async fun</c> тело возвращает <c>T</c>, а вызов
	/// даёт <c>task&lt;T&gt;</c> (spec §16). Для обычных функций тип не меняется.
	/// </summary>
	private static KernType CallResultType(FunctionSymbol function, KernType? returnType) =>
		CallResultTypeForAsync(function.IsAsync, returnType ?? PrimitiveType.Void);

	/// <summary>Тот же маппинг для локальной async-функции, у которой нет символа вызова.</summary>
	private static KernType CallResultTypeForAsync(bool isAsync, KernType body) =>
		isAsync ? new BuiltinGenericType(BuiltinGenericKind.Task, [body]) : body;
}
