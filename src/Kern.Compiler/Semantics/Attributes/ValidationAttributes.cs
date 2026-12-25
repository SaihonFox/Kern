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
			"range" or "length" => CheckBounds(attribute.Name, args),
			"pattern" when attribute.Arguments.Count != 1 || !AttributeValidation.IsStringLiteral(attribute.Arguments[0]) =>
				"#[pattern] требует строку с регулярным выражением",
			"pattern" => CheckPattern(args[0].AsStr),
			"one_of" when args.Count == 0 => "#[one_of] требует хотя бы один литерал",
			_ => null
		};
		return error is null;
	}

	private static string? CheckBounds(string name, IReadOnlyList<KConst> args)
	{
		if (args.Count is not (2 or 3 or 6))
			return $"#[{name}] требует диапазон или две границы";
		var start = args[0];
		var end = args.Count == 2 ? args[1] : args[2];
		bool includeEnd = args.Count == 2 || args[1].AsStr == "..=";
		bool includeStart = args.Count != 6 || args[5].AsBool;
		if (start.Kind == KConstKind.Nil && (end.Kind == KConstKind.Nil || args.Count == 6))
			return $"#[{name}]: укажите начальную границу";
		if (end.Kind == KConstKind.Nil && includeEnd)
			return $"#[{name}]: после ..= нужна конечная граница";
		bool Valid(KConst bound) => bound.Kind == KConstKind.Nil || (name == "length" ? ValidLength(bound) : Numeric(bound));
		if (!Valid(start) || !Valid(end))
			return name == "length" ? "#[length] требует неотрицательные целые границы" : "#[range] требует числовые границы";
		if (start.Kind != KConstKind.Nil && end.Kind != KConstKind.Nil)
		{
			int order = Compare(start, end);
			if (order > 0 || order == 0 && !(includeStart && includeEnd))
				return $"#[{name}]: пустой диапазон";
		}
		if (name == "length" && (start.Kind == KConstKind.Nil ? 0 : start.AsI64 + (includeStart ? 0 : 1)) >
			(end.Kind == KConstKind.Nil ? int.MaxValue : end.AsI64 - (includeEnd ? 0 : 1)))
			return "В указанном диапазоне нет допустимой длины";
		return null;
	}

	private static bool ValidLength(KConst value) => value.Kind == KConstKind.I64 && value.AsI64 is >= 0 and <= int.MaxValue;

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
