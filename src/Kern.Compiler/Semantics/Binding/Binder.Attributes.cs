using Kern.Bytecode;
using Kern.Compiler.Semantics.Attributes;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Modules;
using Kern.Compiler.Semantics.Overloads;
using Kern.Compiler.Semantics.Types;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	/// <summary>
	/// KRN2306: вызов функции, помеченной <c>#[deprecated]</c>. Диагностика выдаётся на
	/// каждый успешно разрешённый вызов (не на объявление); первый аргумент атрибута, если он
	/// есть, добавляется к сообщению как причина/замена. Атрибуты читаются с символа
	/// (<see cref="FunctionSymbol.Attributes"/>), который заполняет сборщик объявлений.
	/// </summary>
	private void WarnDeprecated(FunctionSymbol function, TextSpan span, CallArguments? call = null,
		TextSpan? memberSpan = null, ModuleScope? qualifier = null)
	{
		if (AttributeCatalog.Find(function.Attributes, "deprecated") is not { } attribute)
			return;
		var diagnostic = Deprecation(attribute, $"Функция '{function.Name}' устарела", span);
		if (call is not null && ReplacementName(attribute) is { } name &&
			CanReplace(function, name, call, qualifier))
		{
			var before = call.Name!;
			var start = memberSpan is { } target ? target.End - before.Length : span.Start;
			diagnostic = diagnostic with { SuggestedEdits = [(new TextSpan(start, before.Length), before, name)] };
		}
		_diagnostics.Add(diagnostic);
	}

	/// <summary>KRN2306 для создания значения типа, помеченного <c>#[deprecated]</c>.</summary>
	private void WarnDeprecatedType(TypeSymbol type, TextSpan span)
	{
		if (AttributeCatalog.Find(type.Attributes, "deprecated") is not { } attribute)
			return;
		_diagnostics.Add(Deprecation(attribute, $"Тип '{type.Name}' устарел", span));
	}

	/// <summary>
	/// Потерянное значение помечено <c>#[must_use]</c>: у вызова смотрим на атрибуты функции,
	/// у значения — на атрибуты его типа (unit/type, включая создание объекта).
	/// </summary>
	private static bool IsMustUse(BoundExpression expression)
	{
		if (expression is BoundCallExpression call && AttributeCatalog.Has(call.Function.Attributes, "must_use"))
			return true;
		return expression.Type switch
		{
			UnitType unit => AttributeCatalog.Has(unit.Symbol.Attributes, "must_use"),
			ClassType type => AttributeCatalog.Has(type.Symbol.Attributes, "must_use"),
			_ => false
		};
	}

	// В .kbc после необязательной строки идут тройки «имя», «=», значение.
	private static KConst? DeprecatedOption(AttributeUse attribute, string name)
	{
		var args = attribute.Args;
		for (int i = args.Count % 3; i + 2 < args.Count; i += 3)
			if (args[i].Kind == KConstKind.Str && args[i].AsStr == name)
				return args[i + 2];
		return null;
	}

	private static Diagnostic Deprecation(AttributeUse attribute, string subject, TextSpan span)
	{
		var reason = attribute.Args.Count % 3 == 1 && attribute.Args[0].Kind == KConstKind.Str
			? $": {attribute.Args[0].AsStr}" : "";
		var severity = DeprecatedOption(attribute, "error") is { Kind: KConstKind.Bool, AsBool: true }
			? DiagnosticSeverity.Error : DiagnosticSeverity.Warning;
		return new Diagnostic("KRN2306", $"{subject} (#[deprecated]){reason}", span, severity);
	}
}
