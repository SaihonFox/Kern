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
	private Stack<(BoundVariable Variable, int Frame)>? _lintLoops;
	private HashSet<(string, TextSpan)>? _lintReported;

	private void LintWarning(string code, string message, TextSpan span)
	{
		if ((_lintReported ??= []).Add((code, span)))
			Warn(code, message, span);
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
		if (syntax is IfExpression branch)
		{
			LintBlock(branch.Then);
			LintBlock(branch.Else);
		}
		if (syntax is StringLiteralExpression literal && literal.Text.StartsWith('"'))
			LintString(literal);
		if (bound is BoundBinaryExpression { Operator: "&&" or "||" } logical)
			LintCondition(logical);

		if (_lintLoops is not { Count: > 0 } || bound is not BoundCallExpression)
			return;
		var target = syntax switch
		{
			CallExpression call => call.Target,
			StructuredCallExpression call => call.Target,
			_ => null
		};
		if (target is not MemberAccessExpression { Target: IdentifierExpression name } member ||
			_scope.Lookup(name.Name) is not { Type: BuiltinGenericType type } variable ||
			!_lintLoops.Contains((variable, _frame)))
			return;
		bool changes = type.BuiltinKind switch
		{
			BuiltinGenericKind.List => member.Member is "add" or "insert" or "remove" or "remove_at" or "clear" or "pop",
			BuiltinGenericKind.Dict => member.Member is "remove" or "clear",
			_ => false
		};
		if (changes)
			LintWarning("KRN2602", $"Вызов '{member.Member}' может изменить коллекцию '{name.Name}' во время обхода.", member.Span);
	}

	private void LintString(StringLiteralExpression literal)
	{
		string text = literal.Text;
		for (int i = 1; i + 3 < text.Length; i++)
		{
			if (text[i] == '\\')
			{
				i++;
				continue;
			}
			if (text[i] != '$' || text[i + 1] != '{')
				continue;
			int end = i + 2;
			while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_'))
				end++;
			if (end == i + 2 || end >= text.Length || text[end] != '}')
				continue;
			string name = text[(i + 2)..end];
			if (_scope.Lookup(name) is null)
				continue;
			LintWarning("KRN2603", $"В строке найдено имя '{name}'. Возможно, пропущен префикс интерполяции f.", literal.Span);
			return;
		}
	}

	// Только прямые сравнения целого слота с литералами. Вызовы могут изменить
	// значение между чтениями, а у вещественных чисел особые правила для NaN.
	private void LintCondition(BoundBinaryExpression logical)
	{
		if (logical.Left is not BoundBinaryExpression
			{
				Left: BoundVariableExpression { Type: PrimitiveType type } x,
				Right: BoundLiteralExpression { Numeric: { IsFloat: false } a }
			} first ||
			logical.Right is not BoundBinaryExpression
			{
				Left: BoundVariableExpression y,
				Right: BoundLiteralExpression { Numeric: { IsFloat: false } b }
			} second ||
			x.Slot != y.Slot || !NumericRules.IsIntegral(type.Primitive))
			return;
		if (first.Operator is not ("==" or "!=" or "<" or "<=" or ">" or ">=") ||
			second.Operator is not ("==" or "!=" or "<" or "<=" or ">" or ">="))
			return;

		// Результат сравнений меняется только на границах и сразу после них.
		BigInteger left = a.IntegerValue, right = b.IntegerValue;
		bool? previous = null;
		BigInteger[] points = [left - 1, left, left + 1, right - 1, right, right + 1];
		foreach (var point in points)
		{
			if (type.Primitive != PrimitiveKind.Inum && !NumericRules.FitsInteger(point, type.Primitive))
				continue;
			bool p = Compare(point, first.Operator, left);
			bool q = Compare(point, second.Operator, right);
			bool value = logical.Operator == "&&" ? p && q : p || q;
			if (previous.HasValue && previous != value)
				return;
			previous = value;
		}
		if (previous.HasValue)
			LintWarning("KRN2604", previous.Value ? "Условие всегда истинно." : "Условие всегда ложно.", logical.Span);

		static bool Compare(BigInteger x, string op, BigInteger n) => op switch
		{
			"<" => x < n,
			"<=" => x <= n,
			">" => x > n,
			">=" => x >= n,
			"==" => x == n,
			_ => x != n
		};
	}
}
