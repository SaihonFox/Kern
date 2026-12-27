using System.Numerics;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Semantics.Types.Conversions;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	internal string? LintSource { get; init; }
	private Dictionary<TextSpan, int>? _lintLoops;
	private HashSet<(string, TextSpan)>? _lintReported;

	private void LintWarning(string code, string message, TextSpan span, IReadOnlyList<(TextSpan, string, string)>? edits = null, DiagnosticNote? note = null)
	{
		if ((_lintReported ??= []).Add((code, span)))
			_diagnostics.Add(new Diagnostic(code, message, span, DiagnosticSeverity.Warning, note is null ? null : [note]) { SuggestedEdits = edits });
	}

	private void LintBlock(SyntaxNode? node)
	{
		if (node is BlockExpression expression)
			node = expression.Block;
		if (LintSource is null || node is not BlockStatement { Statements.Count: 0 } block)
			return;

		var span = block.Span;
		if (span.Length < 2 || span.End > LintSource.Length)
			return;
		var text = LintSource.AsSpan(span.Start, span.Length);
		if (text[0] == '{' && text[^1] == '}' && text[1..^1].Trim().IsEmpty)
			LintWarning("KRN2601", "Пустой блок. Если это намеренно, добавьте поясняющий комментарий.", span);
	}

	private void LintExpression(ExpressionNode syntax, BoundExpression bound)
	{
		LintValue(syntax, bound);
		if (syntax is IfExpression branch)
		{
			LintBlock(branch.Then);
			LintBlock(branch.Else);
		}
		if (syntax is StringLiteralExpression literal && literal.Text.StartsWith('"'))
			LintString(literal);
		if (bound is BoundBinaryExpression { Operator: "&&" or "||" } logical)
			LintCondition(logical);
	}

	private void LintString(StringLiteralExpression literal)
	{
		string text = literal.Text;
		if (!text.Contains("${", StringComparison.Ordinal))
			return;
		var (expression, errors) = Parser.ParseExpression("f" + text);
		if (errors.Count != 0 || expression is not InterpolatedStringExpression interpolated)
			return;
		var parts = interpolated.Parts.OfType<InterpolationExpressionPart>().ToArray();
		if (parts.Length == 0 || !parts.All(p => IsKnown(p.Expression, 0)))
			return;
		bool simple = parts.All(p => p.Expression is IdentifierExpression);
		LintWarning("KRN2603", "В строке найдено выражение. Возможно, пропущен префикс интерполяции f.", literal.Span,
			simple ? [(literal.Span, text, "f" + text)] : null);

		bool IsKnown(ExpressionNode? node, int depth) => depth < 32 && node switch
		{
			IdentifierExpression id => _scope.Lookup(id.Name) is not null,
			MemberAccessExpression member => IsKnown(member.Target, depth + 1),
			CallExpression call => (call.Target is IdentifierExpression fn && _module.GetFunctions(fn.Name).Count > 0 ||
				IsKnown(call.Target, depth + 1)) && call.Arguments.All(a => IsKnown(a, depth + 1)),
			IndexExpression index => IsKnown(index.Target, depth + 1) && index.Arguments.All(a => IsKnown(a, depth + 1)),
			BinaryExpression binary => IsKnown(binary.Left, depth + 1) && IsKnown(binary.Right, depth + 1),
			IntegerLiteralExpression or NumberLiteralExpression => depth > 0,
			_ => false
		};
	}

	// Только сравнения одного целого слота. Вызовы могут изменить значение
	// между чтениями, а у вещественных чисел особые правила для NaN.
	private void LintCondition(BoundBinaryExpression logical)
	{
		BoundVariableExpression? variable = null;
		var points = new HashSet<BigInteger>();
		if (!Collect(logical, 0) || variable?.Type is not PrimitiveType type)
			return;

		bool? previous = null;
		foreach (var point in points)
		{
			if (!NumericRules.FitsInteger(point, type.Primitive))
				continue;
			bool value = Evaluate(logical, point);
			if (previous.HasValue && previous != value)
				return;
			previous = value;
		}
		if (previous.HasValue)
			LintWarning("KRN2604", previous.Value ? "Условие всегда истинно." : "Условие всегда ложно.", logical.Span);

		bool Collect(BoundExpression expression, int depth)
		{
			if (expression is not BoundBinaryExpression test || depth > 24 || points.Count > 96)
				return false;
			if (test.Operator is "&&" or "||")
				return Collect(test.Left, depth + 1) && Collect(test.Right, depth + 1);
			if (test.Operator is not ("==" or "!=" or "<" or "<=" or ">" or ">=") ||
				test.Left is not BoundVariableExpression { Type: PrimitiveType p } x ||
				!NumericRules.IsIntegral(p.Primitive) || test.Right is not BoundLiteralExpression { Numeric: { IsFloat: false } number })
				return false;
			variable ??= x;
			// Между соседними границами все сравнения имеют постоянный результат.
			points.Add(number.IntegerValue - 1);
			points.Add(number.IntegerValue);
			points.Add(number.IntegerValue + 1);
			return x.Slot == variable.Slot;
		}

		static bool Evaluate(BoundExpression expression, BigInteger point)
		{
			var test = (BoundBinaryExpression)expression;
			if (test.Operator == "&&")
				return Evaluate(test.Left, point) && Evaluate(test.Right, point);
			if (test.Operator == "||")
				return Evaluate(test.Left, point) || Evaluate(test.Right, point);
			var n = ((BoundLiteralExpression)test.Right).Numeric!.IntegerValue;
			return test.Operator switch
			{
				"<" => point < n,
				"<=" => point <= n,
				">" => point > n,
				">=" => point >= n,
				"==" => point == n,
				_ => point != n
			};
		}
	}
}
