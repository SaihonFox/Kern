using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Semantics.Types.Conversions;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

/// <summary>
/// Неявные и константные преобразования (spec §3/§9/§15): <c>T? → object</c>, числовое
/// расширение, <c>u8 small = 5</c> для литералов; ошибка — <c>KRN2102</c>.
/// </summary>
public sealed partial class Binder
{
	private BoundExpression Convert(BoundExpression expression, KernType target, TextSpan span)
	{
		if (TryConvert(expression, target, span) is { } converted)
			return converted;

		Report("KRN2102", $"Нельзя преобразовать '{expression.Type}' в '{target}'", span);
		return new BoundErrorExpression(span);
	}

	private BoundExpression? TryConvert(BoundExpression expression, KernType target, TextSpan span)
	{
		if (IsError(expression.Type) || IsError(target) || target.Equals(PrimitiveType.Void))
			return expression;
		if (expression.Type.Equals(target))
			return expression;
		// Контекстные конверсии spec §3: `str` ↔ `list<char>` (только по ожидаемому типу).
		if (Conversions.TryClassifyContextual(expression.Type, target, out var contextual))
			return new BoundConversionExpression(expression, contextual, target, span);
		// C#-подобное константное преобразование: `u8 small = 5` (spec §3/§15).
		// Идёт после обычных неявных преобразований, чтобы расширение литерала
		// по-прежнему оставалось NumericWidening.
		if (expression is BoundLiteralExpression { Numeric: { } numeric } &&
			target is PrimitiveType primitive &&
			Conversions.TryClassifyConstant(numeric, primitive.Primitive, out var constant))
		{
			return new BoundConversionExpression(expression, constant, target, span);
		}

		return TryBuildUserConversion(expression, target, span);
	}

	private BoundExpression ConvertWithConversion(
		BoundExpression expression,
		KernType target,
		Conversion conversion,
		TextSpan span)
	{
		if (conversion.Kind == ConversionKind.Identity || expression.Type.Equals(target))
			return expression;

		if (conversion.Kind == ConversionKind.UserDefined)
		{
			if (TryBuildUserConversion(expression, target, span) is { } call)
				return call;

			Report(
				"KRN2102",
				$"Неоднозначная пользовательская конверсия '{expression.Type}' -> '{target}'",
				span);
			return new BoundErrorExpression(span);
		}

		return new BoundConversionExpression(expression, conversion, target, span);
	}

	private BoundExpression ConvertWithConversion(BoundExpression expression, KernType target, TextSpan span) =>
		Convert(expression, target, span);
}
