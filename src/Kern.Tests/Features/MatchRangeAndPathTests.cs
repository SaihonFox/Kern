using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class MatchRangeAndPathTests
{
	[Fact]
	public void Constant_bounds_and_range_coverage_use_unguarded_arms()
	{
		const string source = """
			i32! minimum = 1
			fun run() -> i32 {
				i32! maximum = 5
				match 3 {
					minimum..=maximum if false => 0
					1..3 => 1
					3..6 => 2
					2..=4 => 3
					_ => 4
				}
			}
			""";

		Assert.NotNull(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Single(diagnostics, diagnostic => diagnostic.Code == "KRN2111");
		Assert.Equal(KValue.I32(2), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Negative_global_and_local_constants_preserve_their_values()
	{
		const string source = """
			i32! minimum = -3
			fun pick(i32 value) -> i32 {
				i32! maximum = -1
				match value {
					minimum..=maximum => 1
					_ => 0
				}
			}
			fun run() -> i32 { pick(-4) * 1000 + pick(-3) * 100 + pick(-1) * 10 + pick(0) }
			""";
		Assert.Equal(KValue.I32(110), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Range_accepts_signed_literals_at_both_ends()
	{
		const string source = """
			fun pick(i32 value) -> i32 {
				match value {
					-5..-2 => 1
					-2..=+2 => 2
					-8 => 3
					_ => 0
				}
			}
			fun run() -> i32 { pick(-3) * 100 + pick(-2) * 10 + pick(-8) }
			""";
		Assert.Equal(KValue.I32(123), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Boolean_range_is_rejected_before_execution()
	{
		const string source = """
			fun pick(bool value) -> i32 {
				bool! low = false
				bool! high = true
				match value {
					low..=high => 1
					_ => 0
				}
			}
			""";
		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Contains(diagnostics, diagnostic => diagnostic.Code == "KRN2114" && diagnostic.IsError);
	}

	[Theory]
	[InlineData("3", 1)]
	[InlineData("3 | 7", 1)]
	[InlineData("3 if false", 0)]
	[InlineData("4", 0)]
	public void Range_coverage_combines_literals_and_intervals(string pattern, int warnings)
	{
		string source = $$"""
			fun pick(i32 value) -> i32 {
				match value {
					1..=2 => 1
					{{pattern}} => 2
					2..=3 => 3
					_ => 0
				}
			}
			""";
		Assert.NotNull(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Equal(warnings, diagnostics.Count(diagnostic => diagnostic.Code == "KRN2111"));
	}

	[Fact]
	public void Path_operations_work_via_the_standard_module()
	{
		const string source = """
			fun relative_path() -> str { path.relative("base", path.join("base", "file.txt")) }
			fun extension() -> str { path.with_extension("file.txt", "json") }
			fun remove_extension() -> str { path.with_extension("file.txt", "") }
			""";

		Assert.Equal(KValue.Str("file.txt"), StdPipeline.Run(source, "relative_path"));
		Assert.Equal(KValue.Str("file.json"), StdPipeline.Run(source, "extension"));
		Assert.Equal(KValue.Str("file"), StdPipeline.Run(source, "remove_extension"));
	}
}
