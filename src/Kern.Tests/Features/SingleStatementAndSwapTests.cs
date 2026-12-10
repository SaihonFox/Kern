using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class SingleStatementAndSwapTests
{
	[Fact]
	public void Loop_and_if_can_both_omit_blocks()
	{
		const string source = """
			fun sum() -> i32 {
				var total = 0
				loop var n in [1, 2, 3]
					if n > 1 total += n
					else total += 10
				total
			}
			""";

		Assert.Equal(KValue.I32(15), StdPipeline.Run(source, "sum"));
	}

	[Fact]
	public void Parenthesized_swap_preserves_destructuring_and_evaluates_discarded_values()
	{
		const string source = """
			fun swap() -> i32 {
				var (a, b) = (2, 3)
				(a, b) = (b, a)
				var effects = 0
				fun tick() -> i32 {
					effects += 1
					effects
				}
				(a, _) = (a + tick(), tick())
				a * 100 + b * 10 + effects
			}
			""";

		Assert.Equal(KValue.I32(422), StdPipeline.Run(source, "swap"));
	}

	[Fact]
	public void Tuple_assignment_cannot_reassign_a_single_assignment_variable()
	{
		const string source = """
			fun invalid {
				i32! a = 1
				var b = 2
				(a, b) = (b, a)
			}
			""";
		StdPipeline.CompileOrNull(source, out var diagnostics);
		Assert.Contains(diagnostics, diagnostic => diagnostic.Code == "KRN2105" && diagnostic.Message.Contains("'a'"));
	}
}
