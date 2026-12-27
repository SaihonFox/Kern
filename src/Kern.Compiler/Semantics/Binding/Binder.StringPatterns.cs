using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Kern.Compiler.Lexing;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private BoundPattern BindStringPattern(ConstructorPattern pattern, KernType? subject, List<BoundPatternBinding> bindings)
	{
		CheckPatternCompatible(subject, PrimitiveType.Str, pattern.Span, "строкового паттерна");
		if (pattern.Arguments is not [LiteralPattern { Kind: TokenKind.StringLiteral } literal, ..] ||
			!StringLiteralText.TryReadHeader(literal.Text, out var header, out _) ||
			header.Interpolated || header.Regex || header.Prefix == "b" ||
			!StringLiteralText.TryDecode(literal.Text, out var template, out _))
		{
			Report("KRN2101", "В начале паттерна scan ожидается постоянная строка", pattern.Span);
			return new BoundUnsupportedPattern(pattern.Span);
		}
		var pieces = template.Split("{}", StringSplitOptions.None);
		if (pieces.Length != pattern.Arguments.Count)
		{
			Report("KRN2101", "Число заполнителей {} в scan должно совпадать с числом захватов", literal.Span);
			return new BoundUnsupportedPattern(pattern.Span);
		}
		if (pieces.Length == 1)
			return BindLiteralValuePattern(new BoundLiteralExpression(template, null, PrimitiveType.Str, pattern.Span),
				subject, pattern.Span);

		// Атомарные группы фиксируют первый разделитель, не перебирая все варианты разбиения.
		// Последний захват ограничен суффиксом в конце всей строки.
		var expression = new StringBuilder(@"(?s)\A").Append(Regex.Escape(pieces[0]));
		for (int i = 1; i < pieces.Length - 1; i++)
		{
			if (pieces[i].Length == 0)
			{
				Report("KRN2101", "Между захватами строкового паттерна нужен разделитель", literal.Span);
				return new BoundUnsupportedPattern(pattern.Span);
			}
			expression.Append("(?>(.*?)").Append(Regex.Escape(pieces[i])).Append(')');
		}
		expression.Append("(.*)").Append(Regex.Escape(pieces[^1]));

		var span = pattern.Span;
		string regexText = expression.Append(@"\z").ToString();
		var regex = BindRegexCall(new BoundLiteralExpression(regexText, null, PrimitiveType.Str, span), span);
		if (IsError(regex.Type))
			return new BoundUnsupportedPattern(span);
		var find = NativeMembers(regex.Type, "find_match").FirstOrDefault(f => f.Parameters.Count == 1);
		if (find?.ReturnType is not NullableType result ||
			NativeMembers(result.Underlying, "group").FirstOrDefault(f => f.Parameters.Count == 1 &&
				f.Parameters[0].Type.Equals(PrimitiveType.I32)) is not { } group)
		{
			Report("KRN2103", "Строковый паттерн требует методов 'regex.find_match' и 'regex_match.group'", span);
			return new BoundUnsupportedPattern(span);
		}

		var input = new BoundVariableExpression("#input", _nextSlot++, PrimitiveType.Str, span);
		var match = new BoundVariableExpression("#match", _nextSlot++, result.Underlying, span);
		var test = new BoundCallExpression(find, [input], result, span, regex);
		var assignments = new List<BoundStringCapture>();
		for (int i = 1; i < pattern.Arguments.Count; i++)
		{
			if (pattern.Arguments[i] is not TypePattern { Name.Length: > 0,
				Type: NamedTypeSyntax { Name: var typeName, Arguments.Count: 0, IsNullable: false } } capture)
			{
				Report("KRN2101", "В захвате scan ожидаются тип и имя переменной", pattern.Arguments[i].Span);
				return new BoundUnsupportedPattern(span);
			}
			var index = BindNumericLiteral(i.ToString(CultureInfo.InvariantCulture), capture.Span);
			// Каждый захват обязателен, номер группы известен при компиляции.
			var value = new BoundCallExpression(group, [index], PrimitiveType.Str, capture.Span, match);
			KernType type = PrimitiveType.Str;
			if (typeName != "str")
			{
				if (typeName is not ("i32" or "i64" or "f64" or "bool") ||
					NativeMembers(PrimitiveType.Str, "to_" + typeName).FirstOrDefault(f => f.Parameters.Count == 0)
						is not { ReturnType: NullableType parsed } parse)
				{
					Report("KRN2101", $"Тип '{typeName}' не поддерживается в строковом паттерне. Допустимы str, i32, i64, f64, bool", capture.Span);
					return new BoundUnsupportedPattern(span);
				}
				type = parsed.Underlying;
				value = new BoundCallExpression(parse, [], parsed, capture.Span, value);
			}
			int slot = capture.Name == "_" ? _nextSlot++ : DeclarePatternBinding(capture.Name, type, capture.Span, bindings);
			assignments.Add(new BoundStringCapture(capture.Name, slot, value));
		}
		return new BoundStringPattern(input.Slot, match.Slot, test, assignments, span);
	}
}
