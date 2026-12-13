using System.Text.RegularExpressions;
using Kern.Bytecode;
using Kern.Compiler.Syntax;

namespace Kern.Compiler.Semantics.Attributes;

internal static class ValidationAttributes
{
	public static bool Check(AttributeNode attribute, out string? error)
	{
		var args = AttributeValues.Build([attribute])[0].Args;
		error = attribute.Name switch
		{
			"range" when args.Count != 2 || !args.All(Numeric) || Compare(args[0], args[1]) > 0 =>
				"#[range] требует две числовые границы в порядке возрастания",
			"length" when args.Count != 2 || args.Any(x => x.Kind != KConstKind.I64 || x.AsI64 is < 0 or > int.MaxValue)
				|| args[0].AsI64 > args[1].AsI64 =>
				"#[length] требует две неотрицательные границы длины в порядке возрастания",
			"pattern" when attribute.Arguments.Count != 1 || !AttributeValidation.IsStringLiteral(attribute.Arguments[0]) =>
				"#[pattern] требует строку с регулярным выражением",
			"pattern" => CheckPattern(args[0].AsStr),
			"one_of" when args.Count == 0 => "#[one_of] требует хотя бы один литерал",
			_ => null
		};
		return error is null;
	}

	private static bool Numeric(KConst value) =>
		value.Kind == KConstKind.I64 || value.Kind == KConstKind.F64 && double.IsFinite(value.AsF64);

	private static int Compare(KConst first, KConst second)
	{
		if (first.Kind == KConstKind.I64 && second.Kind == KConstKind.I64)
			return first.AsI64.CompareTo(second.AsI64);
		double a = first.Kind == KConstKind.I64 ? first.AsI64 : first.AsF64;
		double b = second.Kind == KConstKind.I64 ? second.AsI64 : second.AsF64;
		return a.CompareTo(b);
	}

	private static string? CheckPattern(string text)
	{
		try
		{
			_ = new Regex(text, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));
			return null;
		}
		catch (ArgumentException)
		{
			return "Некорректное регулярное выражение в #[pattern]";
		}
	}
}
