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
