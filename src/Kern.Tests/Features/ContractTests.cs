using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class ContractTests
{
	[Fact]
	public void Checks_preconditions_and_all_returns()
	{
		const string code = """
			#[requires(x > 0), ensures(result >= 0)]
			fun f(i32 x) -> i32 {
				if x == 1 { ret x - 2 }
				5 - x
			}
			fun before() -> i32 { var n = 0
				f(n) }
			fun early() -> i32 f(1)
			fun late() -> i32 f(6)
			""";
		Assert.Equal(KValue.I32(3), StdPipeline.Run(code, "f", KValue.I32(2)));
		Assert.Contains("requires", StdPipeline.RunPanics(code, "before").Message);
		Assert.Contains("ensures", StdPipeline.RunPanics(code, "early").Message);
		Assert.Contains("ensures", StdPipeline.RunPanics(code, "late").Message);
	}

	[Theory]
	[InlineData("#[requires(x > 0)] fun f(i32 x) {} fun run() { f(-1) }")]
	[InlineData("#[ensures(result >= 0)] fun f() -> i32 -1")]
	[InlineData("#[ensures(result >= 0)] fun f() -> i32 { ret -1 }")]
	[InlineData("#[requires(false)] fun f() {}")]
	public void Constant_violation(string code)
	{
		Assert.Null(StdPipeline.CompileOrNull(code, out var diagnostics));
		Assert.Contains(diagnostics, x => x.Message.Contains("Нарушен контракт"));
	}

	[Fact]
	public void Conditional_skips_argument_evaluation()
	{
		const string code = """
			#[conditional("kern_disabled_test")]
			fun trace(i32 n) { panic("вызов") }
			fun argument() -> i32 { panic("аргумент") }
			fun run() -> i32 {
				trace(argument())
				42
			}
			""";
		Assert.Equal(KValue.I32(42), StdPipeline.Run(code, "run"));
	}

	[Theory]
	[InlineData("#[conditional(\"debug\")] fun f() -> i32 1")]
	[InlineData("#[conditional(\"debug\")] fun f(i32 x) {} fun run() { f(false) }")]
	[InlineData("#[conditional] fun f() {}")]
	[InlineData("#[requires(42)] fun f() {}")]
	public void Invalid_contract_or_conditional(string code) =>
		Assert.Null(StdPipeline.CompileOrNull(code, out _));
}
