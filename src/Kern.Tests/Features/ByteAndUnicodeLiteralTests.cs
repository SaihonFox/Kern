using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class ByteAndUnicodeLiteralTests
{
	[Fact]
	public void Byte_strings_mix_utf8_with_exact_bytes_and_preserve_the_element_type()
	{
		const string source = """
			fun bytes() -> list<u8> b"ABCЯ\x00\xFF\r\n\\x41"
			fun check() -> bool {
				var xs = bytes()
				ret xs.len == 13 && xs[0] == 65u8 && xs[1] == 66u8 && xs[2] == 67u8 &&
					xs[3] == 208u8 && xs[4] == 175u8 && xs[5] == 0u8 && xs[6] == 255u8 &&
					xs[7] == 13u8 && xs[8] == 10u8 && xs[9] == 92u8 && xs[12] == 49u8
			}
			fun empty() -> i32 b"".len
			fun arrow() -> u8 b"\N{RIGHTWARDS ARROW}"[0]
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "check"));
		Assert.Equal(KValue.I32(0), StdPipeline.Run(source, "empty"));
		Assert.Equal(KValue.U8(226), StdPipeline.Run(source, "arrow"));
	}

	[Fact]
	public void Unicode_names_support_supplementary_characters_and_leave_raw_text_intact()
	{
		const string source = """
			fun normal() -> str "\N{RIGHTWARDS ARROW}\N{GRINNING FACE}"
			fun interpolated() -> str f"\N{LATIN CAPITAL LETTER A}42"
			fun raw_text() -> str r"\N{NOT A NAME}"
			""";
		Assert.Equal(KValue.Str("→😀"), StdPipeline.Run(source, "normal"));
		Assert.Equal(KValue.Str("A42"), StdPipeline.Run(source, "interpolated"));
		Assert.Equal(KValue.Str(@"\N{NOT A NAME}"), StdPipeline.Run(source, "raw_text"));
	}

	[Theory]
	[InlineData(@"b""\xF""")]
	[InlineData(@"b""\xG0""")]
	[InlineData(@"b""\q""")]
	[InlineData(@"""\N{MISSING CHARACTER NAME}""")]
	[InlineData(@"""\N{UNCLOSED""")]
	[InlineData(@"""\N""")]
	public void Bad_escapes_report_a_literal_error(string literal)
	{
		StdPipeline.CompileOrNull($"fun check() -> str {literal}", out var diagnostics);
		Assert.Contains(diagnostics, diagnostic => diagnostic.Code == "KRN2101");
	}
}
