using Kern.Tests.Features.Support;
using Kern.Tests.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class InterpolationFormatTests
{
	[Fact]
	public void Width_and_precision_are_read_at_runtime()
	{
		const string source = """
			fun run(i32 width, i32 precision) -> str {
				var price = 12.5
				var name = "К"
				var number = 42
				f"${price:.{precision}f}|${name:<{width}}|${number:0{width}d}|${price:{width}.{precision}f}"
			}
			""";
		Assert.Equal(KValue.Str("12.50|К     |000042| 12.50"), StdPipeline.Run(source, "run", KValue.I32(6), KValue.I32(2)));
	}

	[Theory]
	[InlineData("fun run(str width) -> str f\"${1:>{width}}\"")]
	[InlineData("fun run(f64 digits) -> str f\"${1:.{digits}f}\"")]
	[InlineData("fun run() -> str f\"${1:9223372036854775808d}\"")]
	[InlineData("type Price { fun to_str(str spec) -> i32 0 } fun run() -> str f\"${Price():usd}\"")]
	[InlineData("type Price { fun to_str(i32 spec) -> str \"bad\" } fun run() -> str f\"${Price():usd}\"")]
	public void Invalid_formats_are_diagnosed(string source)
	{
		StdPipeline.CompileOrNull(source, out var diagnostics);
		Assert.Contains(diagnostics, d => d.Code == "KRN2101");
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(1000001)]
	public void Invalid_dynamic_width_is_a_kern_panic(int width)
	{
		StdPipeline.RunPanics("fun run() -> str { var width = " + width + "\n f\"${1:>{width}}\" }", "run");
	}

	[Fact]
	public void Custom_format_calls_receiver_once_and_preserves_zero_argument_overload()
	{
		const string source = """
			type Price(i32 amount) {
				fun to_str() -> str "normal"
				fun to_str(str spec) -> str f"${amount} ${spec}"
			}
			fun next_price(list<i32> calls) -> Price {
				calls.add(1)
				Price(7)
			}
			fun run() -> str {
				var calls = <i32>[]
				f"${next_price(calls):usd}|${calls.len}|${Price(9).to_str()}"
			}
			""";
		Assert.Equal(KValue.Str("7 usd|1|normal"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Custom_format_coexists_with_derived_to_str()
	{
		const string source = """
			use kern.derive[derive]
			use kern.derive.protocols[to_str]
			#[derive(to_str)]
			unit Price(i32 amount) {
				fun to_str(str spec) -> str spec
			}
			fun run() -> str {
				var p = Price(7)
				f"${p:usd}|${p.to_str()}|${p}"
			}
			""";
		Assert.Equal(KValue.Str("usd|Price(amount=7)|Price(amount=7)"), StdSourcePipeline.Run(source, "run"));
	}
}
