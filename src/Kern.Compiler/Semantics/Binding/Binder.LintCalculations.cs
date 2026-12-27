using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	// Сравниваем операции и слоты, а не текст. Разные типы и порядок операндов значимы.
	private sealed record LintCalculation(KernType Type, string Op, object? Value = null,
		LintCalculation? Left = null, LintCalculation? Right = null);

	private void LintCalculationRepeat(BoundExpression init, LintFacts facts)
	{
		if (init is not (BoundBinaryExpression { Operator: "**" or "/" or "%" } or
			BoundBinaryExpression { Operator: "+", Type: PrimitiveType { Primitive: PrimitiveKind.Str } } or
			BoundSliceExpression { Target.Type: PrimitiveType { Primitive: PrimitiveKind.Str } }))
			return;
		var budget = 48;
		if (Key(init) is not { } key)
			return;
		if (!facts.Computations.TryAdd(key, init.Span))
			LintWarning("KRN2611", "Повторное вычисление. Можно сохранить и использовать предыдущий результат.", init.Span,
				note: new DiagnosticNote("первое вычисление здесь", facts.Computations[key]));

		LintCalculation? Key(BoundExpression node)
		{
			if (--budget < 0 || node.Type is not PrimitiveType type)
				return null;
			switch (node)
			{
				case BoundVariableExpression variable:
					return new(type, "slot", variable.Slot);
				case BoundLiteralExpression literal:
					return new(type, "literal", literal.Value);
				case BoundConversionExpression { Conversion.IsImplicit: true } conversion when Key(conversion.Operand) is { } operand:
					return new(type, "convert", conversion.Conversion, operand);
				case BoundBinaryExpression { Operator: "+" or "-" or "*" or "/" or "%" or "**" } binary
					when Key(binary.Left) is { } left && Key(binary.Right) is { } right:
					return new(type, binary.Operator, null, left, right);
				case BoundSliceExpression slice when Key(slice.Target) is { } target && Key(slice.Start) is { } start:
					var end = slice.End is null ? null : Key(slice.End);
					var step = slice.Step is null ? null : Key(slice.Step);
					if (slice.End is not null && end is null || slice.Step is not null && step is null)
						return null;
					return new(type, "slice", (slice.Inclusive, end, step), target, start);
				default:
					return null;
			}
		}
	}
}
