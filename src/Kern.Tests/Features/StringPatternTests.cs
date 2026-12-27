using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class StringPatternTests
{
	[Theory]
	[InlineData("1,-2", -1)]
	[InlineData("none,2", 0)]
	[InlineData("1,2147483648", 0)]
	[InlineData("1,2,3", 0)]
	[InlineData("1:2", 0)]
	public void Numeric_pairs_fall_through_on_mismatch_or_overflow(string input, int expected)
	{
		const string source = """
			fun run(str value) -> i32 match value {
				scan("{},{}", i32 x, i32 y) if x > 0 => x + y
				_ => 0
			}
			""";
		Assert.Equal(KValue.I32(expected), StdPipeline.Run(source, "run", KValue.Str(input)));
	}

	[Fact]
	public void Literal_delimiters_and_suffix_are_not_regexes()
	{
		const string source = """
			fun run(str value) -> str match value {
				scan("[{}.*{}]-{}!", str name, bool flag, f64 amount) => f"${name}/${flag}/${amount}"
				_ => "нет"
			}
			""";
		Assert.Equal(KValue.Str("а\nб/false/1.5"), StdPipeline.Run(source, "run", KValue.Str("[а\nб.*false]-1.5!")));
		Assert.Equal(KValue.Str("нет"), StdPipeline.Run(source, "run", KValue.Str("[а-false]-1.5!")));
	}

	[Fact]
	public void Alternatives_share_bindings_and_non_strings_do_not_match()
	{
		const string source = """
			fun run(object value) -> i64 match value {
				scan("a={}", i64 x) | scan("b={}", i64 x) => x
				_ => 0
			}
			""";
		Assert.Equal(KValue.I64(9), StdPipeline.Run(source, "run", KValue.Str("b=9")));
		Assert.Equal(KValue.I64(0), StdPipeline.Run(source, "run", KValue.I32(9)));
	}

	[Fact]
	public void A_visible_unit_named_scan_keeps_its_constructor_pattern()
	{
		const string source = """
			unit scan(i32 n)
			fun run() -> i32 match scan(5) {
				scan(x) => x
				_ => 0
			}
			""";
		Assert.Equal(KValue.I32(5), StdPipeline.Run(source, "run"));
	}

	[Theory]
	[InlineData("\"{}{}\", i32 a, str b", "KRN2101")]
	[InlineData("\"{}\", unknown a", "KRN2101")]
	[InlineData("\"{},{}\", i32 a, str a", "KRN2106")]
	[InlineData("\"{}\", name", "KRN2101")]
	[InlineData("\"{},{}\", str name", "KRN2101")]
	public void Invalid_captures_are_diagnosed(string text, string code)
	{
		StdPipeline.CompileOrNull("fun run(str value) -> bool match value { scan(" + text + ") => true; _ => false }", out var diagnostics);
		Assert.Contains(diagnostics, d => d.Code == code);
	}
}
