using Kern.Compiler.Semantics.Attributes;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private readonly Dictionary<BoundExpression, Dimension> _dimensions = new(ReferenceEqualityComparer.Instance);

	private static Dimension? ResultUnit(FunctionSymbol function) =>
		AttributeCatalog.Find(function.Attributes, "unit")?.Args is [{ Ref: string unit }] ? Dimension.Parse(unit) : null;

	private void ValidateResultUnit(FunctionSymbol function)
	{
		if (ResultUnit(function) is null)
			return;
		if (!IsNumeric(_returnType) || function.Attributes.Count(a => a.Name == "unit") > 1)
			Report("KRN2101", "#[unit] требует числовой результат с одной размерностью", DeclarationSpan(function));
	}

	private void SetDimension(BoundExpression expression, Dimension? dimension)
	{
		if (dimension is not null)
			_dimensions[expression] = dimension;
	}

	private Dimension? GetDimension(BoundExpression? expression)
	{
		while (expression is BoundConversionExpression conversion)
			expression = conversion.Operand;
		return expression is null || _dimensions.Count == 0 ? null : _dimensions.GetValueOrDefault(expression);
	}

	private void CheckDimension(Dimension? expected, Dimension? actual, TextSpan span)
	{
		if (expected is not null && actual is not null && !expected.Matches(actual))
			Report("KRN2102", $"Несовместимые размерности '{expected}' и '{actual}'", span);
	}

	private void TrackDimension(BoundExpression expression)
	{
		if (expression is BoundCallExpression call)
		{
			for (int i = 0; i < call.Arguments.Count && i < call.Function.Parameters.Count; i++)
				if (call.Function.Parameters[i].Dimension is { } expected)
					CheckDimension(expected, GetDimension(call.Arguments[i]), call.Arguments[i].Span);
			SetDimension(call, ResultUnit(call.Function));
			return;
		}
		if (_dimensions.Count == 0 || _dimensions.ContainsKey(expression))
			return;
		switch (expression)
		{
			case BoundUnaryExpression unary when IsNumeric(unary.Type):
				SetDimension(unary, GetDimension(unary.Operand));
				break;
			case BoundBlockExpression block:
				SetDimension(block, GetDimension(block.Value));
				break;
			case BoundIfExpression conditional:
				var thenUnit = GetDimension(conditional.Then);
				var elseUnit = GetDimension(conditional.Else);
				CheckDimension(thenUnit, elseUnit, conditional.Span);
				SetDimension(conditional, thenUnit ?? elseUnit);
				break;
			case BoundBinaryExpression binary:
				var left = GetDimension(binary.Left);
				var right = GetDimension(binary.Right);
				if (binary.Operator is "*" or "/")
					SetDimension(binary, Dimension.Combine(left, right, binary.Operator == "/"));
				else if (binary.Operator is "+" or "-" or "%" or "<" or "<=" or ">" or ">=" or "==" or "!=")
				{
					CheckDimension(left, right, binary.Span);
					if (IsNumeric(binary.Type))
						SetDimension(binary, left ?? right);
				}
				break;
		}
	}
}
