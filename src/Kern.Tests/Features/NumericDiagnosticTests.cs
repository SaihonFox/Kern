using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Точные диагностики <c>LEX005</c> (spec §3): подчёркивается конкретный символ, а текст
/// объясняет правило записи числа, а не сообщает общую «некорректность».
/// </summary>
public sealed class NumericDiagnosticTests
{
	[Theory]
	[InlineData("0b102", 4, "допустимы 0 и 1")]
	[InlineData("0b2", 2, "допустимы 0 и 1")]
	[InlineData("0bfoo", 2, "допустимы 0 и 1")]
	[InlineData("0x1G", 3, "допустимы 0–9 и a–f")]
	[InlineData("0h19", 3, "допустимы 0–7")]
	[InlineData("1e+", 2, "После знака экспоненты требуется цифра")]
	[InlineData("1e", 1, "После 'e' требуется цифра экспоненты")]
	[InlineData("1.5e-x", 5, "получено 'x'")]
	[InlineData("1_", 1, "не может завершать")]
	[InlineData("1__0", 2, "не могут идти подряд")]
	[InlineData("1q", 1, "Неизвестный суффикс")]
	public void Malformed_numbers_point_at_the_offending_character(
		string literal,
		int offset,
		string message)
	{
		Diagnostic diagnostic = SingleNumberDiagnostic(literal);

		Assert.Equal(offset, diagnostic.Span.Start);
		Assert.Equal(1, diagnostic.Span.Length);
		Assert.Contains(message, diagnostic.Message, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("0x")]
	[InlineData("0h")]
	[InlineData("0B")]
	public void Prefix_without_digits_highlights_the_prefix(string literal)
	{
		Diagnostic diagnostic = SingleNumberDiagnostic(literal);

		Assert.Equal(0, diagnostic.Span.Start);
		Assert.Equal(2, diagnostic.Span.Length);
		Assert.Contains("требуется хотя бы одна цифра", diagnostic.Message, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("0b")]
	[InlineData("0xFF_FF")]
	[InlineData("0h17")]
	[InlineData("1_000e-3")]
	[InlineData("1.5e2f32")]
	public void Valid_numbers_have_no_LEX005(string literal) =>
		Assert.DoesNotContain(
			Parser.ParseExpression(literal).Diagnostics,
			diagnostic => diagnostic.Code == "LEX005");

	private static Diagnostic SingleNumberDiagnostic(string literal)
	{
		var diagnostics = Parser.ParseExpression(literal).Diagnostics
			.Where(diagnostic => diagnostic.Code == "LEX005")
			.ToList();
		return Assert.Single(diagnostics);
	}
}
