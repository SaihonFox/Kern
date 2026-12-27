using System.Text.RegularExpressions;
using Kern.Compiler.Lexing;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private BoundPattern BindRegexPattern(RegexPattern pattern, KernType? subject, List<BoundPatternBinding> bindings)
	{
		var literal = pattern.Literal;
		CheckPatternCompatible(subject, PrimitiveType.Str, literal.Span, "регулярного выражения");
		if (!StringLiteralText.TryDecode(literal.Text, out var text, out var error))
		{
			Report("KRN2101", error ?? "Некорректный строковый литерал", literal.Span);
			return new BoundUnsupportedPattern(pattern.Span);
		}

		try
		{
			_ = new Regex(text, RegexOptions.CultureInvariant);
		}
		catch (ArgumentException)
		{
			Report("KRN2101", $"Неверный шаблон регулярного выражения '{text}'", literal.Span);
			return new BoundUnsupportedPattern(pattern.Span);
		}

		var regex = BindRegexCall(new BoundLiteralExpression(text, null, PrimitiveType.Str, literal.Span), literal.Span);
		if (IsError(regex.Type))
			return new BoundUnsupportedPattern(pattern.Span);

		string method = pattern.Binding is { Name: not "_" } ? "find_match" : "is_match";
		var member = NativeMembers(regex.Type, method).FirstOrDefault(f => f.Parameters.Count == 1);
		if (member?.ReturnType is not { } result)
		{
			Report("KRN2103", $"Регулярное выражение требует метода 'regex.{method}'", literal.Span);
			return new BoundUnsupportedPattern(pattern.Span);
		}

		BoundBindingPattern? binding = null;
		if (pattern.Binding is { Name: not "_" } name)
		{
			var type = result is NullableType nullable ? nullable.Underlying : result;
			int slot = DeclarePatternBinding(name.Name, type, name.Span, bindings);
			binding = new BoundBindingPattern(name.Name, slot, type, name.Span);
		}
		var input = new BoundVariableExpression("#regex", _nextSlot++, PrimitiveType.Str, literal.Span);
		var test = new BoundCallExpression(member, [input], result, literal.Span, regex);
		return new BoundRegexPattern(text, input.Slot, test, binding, pattern.Span);
	}
}
