using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class RangeValueTests
{
	[Theory]
	[InlineData("5 in 1..10")]
	[InlineData("('a'..='z').length == 26")]
	[InlineData("((1..5).start ?: 0) == 1")]
	[InlineData("((1..5).end ?: 0) == 5")]
	[InlineData("(1..=5).inclusive")]
	[InlineData("(1..5:2).step == 2")]
	[InlineData("10 !in 1..10")]
	[InlineData("10 in 1..=10")]
	[InlineData("20 in 18..")]
	[InlineData("-1 in ..0")]
	[InlineData("3 in 5..0:-2")]
	[InlineData("4 !in 5..0:-2")]
	[InlineData("(5..=1:-2).len == 3")]
	[InlineData("\"abcde\"[::-1] == \"edcba\"")]
	[InlineData("\"abcde\"[4..=0:-2] == \"eca\"")]
	[InlineData("[1, 2, 3][::2][1] == 3")]
	public void Expressions(string expr) =>
		Assert.Equal(KValue.Bool(true), StdPipeline.Run("fun test() -> bool " + expr, "test"));

	[Fact]
	public void Passed_range_drives_loop_and_slice() =>
		Assert.Equal(KValue.Str("eca"), StdPipeline.Run("""
			fun pick(range<i32> r) -> str {
				var xs = loop i32 i in r { i }
				"abcde"[r]
			}
			fun test() -> str pick(4..=0:-2)
			""", "test"));

	[Theory]
	[InlineData("var n = (18..).len")]
	[InlineData("var n = (..0).length")]
	[InlineData("loop var i in 18.. { println(i) }")]
	public void Open_ranges_require_context(string body)
	{
		StdPipeline.CompileOrNull("fun test() { " + body + " }", out var diagnostics);
		Assert.Contains(diagnostics, d => d.IsError && d.Message.Contains("обе границы"));
	}

	[Fact]
	public void Open_value_rejected_at_runtime() =>
		Assert.Contains("обе границы", StdPipeline.RunPanics("""
			fun size(range<i32> r) -> i32 r.len
			fun test() -> i32 size(18..)
			""", "test").Message);

	[Fact]
	public void Descending_loop() =>
		Assert.Equal(KValue.I32(531), StdPipeline.Run("""
			fun test() -> i32 {
				var r = 5..=1:-2
				var result = 0
				loop i32 i in r { result = result * 10 + i }
				result
			}
			""", "test"));

	[Fact]
	public void Open_patterns() =>
		Assert.Equal(KValue.I32(1), StdPipeline.Run("""
			fun test() -> i32 match 5 {
				..0 => 0
				0.. => 1
			}
			""", "test"));
}
