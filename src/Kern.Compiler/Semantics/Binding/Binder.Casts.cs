using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Semantics.Types.Conversions;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

/// <summary>
/// Явное преобразование <c>expr:>T</c> (spec §3/§10): числа/bool/char, <c>str</c>,
/// nullable, upcast/downcast и контекстные <c>str</c> ↔ <c>list&lt;char&gt;</c>.
/// Неподдерживаемая пара — <c>KRN2102</c>.
/// </summary>
public sealed partial class Binder
{
	private BoundExpression BindCast(CastExpression cast)
	{
		var operand = BindExpression(cast.Operand);
		if (IsError(operand.Type))
			return operand;

		var target = _resolver.Resolve(cast.Target, _typeScope);
		if (IsError(target))
			return new BoundErrorExpression(cast.Span);

		if (!cast.Safe)
			return BindExplicitCast(operand, target, cast.Span);

		BoundExpression Safe(BoundExpression value)
		{
			var result = NullableType.Create(target);
			if (value.Type is NilType)
				return new BoundConversionExpression(value, Conversion.Implicit(ConversionKind.Identity), result, cast.Span);

			var converted = BindExplicitCast(value, target, cast.Span, safe: true);
			if (IsError(converted.Type))
				return converted;
			if (converted.Type == result)
				return converted;
			return new BoundConversionExpression(converted, Conversion.Implicit(ConversionKind.Identity), result, cast.Span);
		}

		return operand.Type is NullableType nullable
			? BindConditionalAccess(operand, nullable, cast.Span, Safe)
			: Safe(operand);
	}

	private BoundExpression BindExplicitCast(BoundExpression operand, KernType target, TextSpan span, bool safe = false)
	{
		if (operand.Type.Equals(target))
			return operand;

		// Пользовательская конверсия `op Owner.:>(S value) -> T` имеет приоритет над
		// встроенными парами (spec §3/§10).
		if (TryBuildUserConversion(operand, target, span) is { } userCast)
			return userCast;

		if (safe && operand.Type == PrimitiveType.Str && IsExplicitScalar(target))
			return new BoundConversionExpression(operand, Conversion.Explicit(ConversionKind.SafeParse), NullableType.Create(target), span);
		if (safe && (CanDowncast(operand.Type, target) || operand.Type == PrimitiveType.Object && target != PrimitiveType.Str))
			return new BoundConversionExpression(operand, Conversion.Explicit(ConversionKind.SafeCast), NullableType.Create(target), span);

		// T -> T? и nil -> T?: обёртка без изменения значения.
		if (target is NullableType)
		{
			if (Conversions.TryClassify(operand.Type, target, out var nullable))
				return new BoundConversionExpression(operand, nullable, target, span);

			Report("KRN2102", $"Нельзя преобразовать '{operand.Type}' в '{target}'", span);
			return new BoundErrorExpression(span);
		}

		// Из T? в T — только через проверку/`!`, а не молчаливым кастом.
		if (operand.Type is NullableType &&
			target is not PrimitiveType { Primitive: PrimitiveKind.Object })
		{
			Report("KRN2102",
				$"Нельзя преобразовать '{operand.Type}' в '{target}': сначала проверьте значение через `!`",
				span);
			return new BoundErrorExpression(span);
		}

		// Любое значение -> str: человекочитаемое представление (как to_str/format).
		if (target is PrimitiveType { Primitive: PrimitiveKind.Str })
		{
			if (Conversions.TryClassifyContextual(operand.Type, target, out var text))
				return new BoundConversionExpression(operand, text, target, span);

			if (FormatFunction(1) is { } format)
				return new BoundCallExpression(format, [operand], PrimitiveType.Str, span);

			Report("KRN2101", "Для преобразования в str не найдена функция format", span);
			return new BoundErrorExpression(span);
		}

		// Числа/bool/char: C#-приведение (усечение/перенос), а не неявное расширение.
		if (IsExplicitScalar(operand.Type) && IsExplicitScalar(target))
			return new BoundConversionExpression(
				operand, Conversion.Explicit(ConversionKind.ExplicitCast), target, span);

		// str <-> list<char> и другие разрешённые контекстные пары.
		if (Conversions.TryClassifyContextual(operand.Type, target, out var contextual))
			return new BoundConversionExpression(
				operand, Conversion.Explicit(contextual.Kind), target, span);

		// Downcast/приведение object -> T: проверка фактического типа в VM.
		if (CanDowncast(operand.Type, target))
			return new BoundConversionExpression(
				operand, Conversion.Explicit(ConversionKind.ExplicitDowncast), target, span);

		Report("KRN2102", $"Нельзя преобразовать '{operand.Type}' в '{target}'", span);
		return new BoundErrorExpression(span);
	}

	/// <summary>
	/// Пользовательская конверсия <c>op Owner.:>(S value) -&gt; T</c> (spec §3/§10).
	/// Владелец — исходный или целевой тип (расширение или член типа); получателя у
	/// вызова нет. При нескольких кандидатах вызов неоднозначен. Допускается
	/// generic-конверсия и подъём <c>S -&gt; T</c> до <c>S -&gt; T?</c>.
	/// </summary>
	private BoundExpression? TryBuildUserConversion(BoundExpression operand, KernType target, TextSpan span)
	{
		var candidates = FindUserConversions(operand.Type, target);
		if (candidates.Count == 0)
			return null;

		if (candidates.Count > 1)
		{
			Report(
				"KRN2102",
				$"Неоднозначная пользовательская конверсия '{operand.Type}' -> '{target}'",
				span);
			return new BoundErrorExpression(span);
		}

		var match = candidates[0];
		RecordCapabilities(match.Function, span);
		WarnDeprecated(match.Function, span);
		BoundExpression call = new BoundCallExpression(match.Function, [operand], match.Result, span)
		{
			TypeArguments = match.TypeArguments,
		};

		// `S -> T` можно использовать там, где ожидается `S -> T?`: значение
		// оборачивается в nullable без изменения представления.
		return match.Lifted
			? new BoundConversionExpression(call, Conversion.Implicit(ConversionKind.NullableWrap), target, span)
			: call;
	}

	private sealed record UserConversionMatch(
		FunctionSymbol Function,
		KernType Result,
		IReadOnlyList<KernType> TypeArguments,
		bool Lifted);

	private List<UserConversionMatch> FindUserConversions(KernType source, KernType target)
	{
		var exact = CollectUserConversions(source, target, lifted: false);
		if (exact.Count > 0)
			return exact;

		// Точная конверсия в `T?` приоритетнее подъёма `T -> T?`.
		if (target is NullableType nullable && source is not NullableType)
			return CollectUserConversions(source, nullable.Underlying, lifted: true);

		return exact;
	}

	private List<UserConversionMatch> CollectUserConversions(KernType source, KernType resultTarget, bool lifted)
	{
		var candidates = new List<UserConversionMatch>();
		var owners = new List<KernType>(2) { source };
		if (!resultTarget.Equals(source))
			owners.Add(resultTarget);

		foreach (var owner in owners)
		{
			foreach (var group in _moduleScope.FindExtensionsFor(owner))
			{
				if (!TypePatternMatcher.TryMatch(group.ReceiverType, owner, out var bindings))
					continue;

				foreach (var function in group.Functions)
					if (MatchUserConversion(function, source, resultTarget, bindings, lifted) is { } match)
						candidates.Add(match);
			}

			if (OwnerOf(owner) is not { } symbol)
				continue;

			var ownerBindings = OwnerBindings(symbol, owner);
			foreach (var function in symbol.Members.Operators)
				if (MatchUserConversion(function, source, resultTarget, ownerBindings, lifted) is { } match)
					candidates.Add(match);
		}

		return candidates;
	}

	/// <summary>
	/// Проверить объявление как конверсию и вывести generic-аргументы из пары
	/// «параметр ← источник» и «результат ← цель». Без этого generic-операторы
	/// (<c>op Box&lt;T&gt;.:>(T) -&gt; Box&lt;T&gt;</c>) не находились.
	/// </summary>
	private static UserConversionMatch? MatchUserConversion(
		FunctionSymbol function,
		KernType source,
		KernType resultTarget,
		IReadOnlyDictionary<string, KernType>? ownerBindings,
		bool lifted)
	{
		if (function.OpSymbol != ":>" ||
			function.Parameters.Count != 1 ||
			function.ReturnType is null)
			return null;

		var substitution = ownerBindings is { Count: > 0 }
			? new Dictionary<string, KernType>(ownerBindings, StringComparer.Ordinal)
			: new Dictionary<string, KernType>(StringComparer.Ordinal);

		var parameter = TypeSubstitution.Apply(function.Parameters[0].Type, substitution);

		if (!TypePatternMatcher.TryMatch(parameter, source, out var parameterBindings) ||
			!MergeBindings(substitution, parameterBindings))
			return null;

		var result = TypeSubstitution.Apply(function.ReturnType, substitution);

		if (!TypePatternMatcher.TryMatch(result, resultTarget, out var resultBindings) ||
			!MergeBindings(substitution, resultBindings))
			return null;

		parameter = TypeSubstitution.Apply(function.Parameters[0].Type, substitution);
		result = TypeSubstitution.Apply(function.ReturnType, substitution);
		if (!parameter.Equals(source) || !result.Equals(resultTarget))
			return null;

		var typeArguments = new KernType[function.GenericParameters.Count];
		for (var index = 0; index < typeArguments.Length; index++)
		{
			if (!substitution.TryGetValue(function.GenericParameters[index].Name, out var inferred))
				return null;
			typeArguments[index] = inferred;
		}

		return new UserConversionMatch(function, result, typeArguments, lifted);
	}

	private static bool MergeBindings(
		Dictionary<string, KernType> substitution,
		Dictionary<string, KernType> inferred)
	{
		foreach (var (name, type) in inferred)
		{
			if (substitution.TryGetValue(name, out var existing))
			{
				if (!existing.Equals(type))
					return false;
				continue;
			}

			substitution[name] = type;
		}

		return true;
	}

	/// <summary>Аргументы generic-владельца для подстановки в параметры конверсии.</summary>
	private static IReadOnlyDictionary<string, KernType>? OwnerBindings(TypeSymbol owner, KernType ownerType)
	{
		IReadOnlyList<KernType>? arguments = ownerType switch
		{
			ClassType @class when ReferenceEquals(@class.Symbol, owner) => @class.Arguments,
			UnitType unit when ReferenceEquals(unit.Symbol, owner) => unit.Arguments,
			_ => null
		};
		if (arguments is null || arguments.Count == 0)
			return null;

		var bindings = new Dictionary<string, KernType>(StringComparer.Ordinal);
		for (var index = 0; index < owner.GenericParameterNames.Count && index < arguments.Count; index++)
			bindings[owner.GenericParameterNames[index]] = arguments[index];
		return bindings;
	}

	bool IUserConversionProvider.HasConversion(KernType source, KernType target) =>
		FindUserConversions(source, target).Count > 0;

	private static bool IsExplicitScalar(KernType type) =>
		type is PrimitiveType { Primitive: var primitive } &&
		primitive is
			PrimitiveKind.I8 or PrimitiveKind.I16 or PrimitiveKind.I32 or PrimitiveKind.I64 or
			PrimitiveKind.U8 or PrimitiveKind.U16 or PrimitiveKind.U32 or PrimitiveKind.U64 or
			PrimitiveKind.F16 or PrimitiveKind.F32 or PrimitiveKind.F64 or
			PrimitiveKind.Bool or PrimitiveKind.Char;

	private static bool CanDowncast(KernType source, KernType target) =>
		target is ClassType or UnitType &&
		(source is ClassType or UnitType ||
			source is PrimitiveType { Primitive: PrimitiveKind.Object });
}
