using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class DimensionTests
{
	[Fact]
	public void Infer_speed_and_area_without_converting_values()
	{
		const string code = """
			#[unit("m/s")]
			fun speed(#[unit("m")] f64 distance, #[unit("s")] f64 time) -> f64 distance / time
			#[unit("m^2")]
			fun area(#[unit("m")] f64 side) -> f64 {
				var square = side * side
				square
			}
			#[unit("m*m")]
			fun run() -> f64 area(3.0)
			""";
		Assert.Equal(KValue.F64(9), StdPipeline.Run(code, "run"));
		Assert.Equal(KValue.F64(3), StdPipeline.Run(code, "speed", KValue.F64(6), KValue.F64(2)));
	}

	[Theory]
	[InlineData("mass + time")]
	[InlineData("time - mass")]
	[InlineData("mass * time")]
	[InlineData("mass / time")]
	[InlineData("take(time)")]
	public void Incompatible_dimensions(string expression)
	{
		var code = $$"""
			fun take(#[unit("kg")] f64 x) -> f64 x
			#[unit("kg")]
			fun bad(#[unit("kg")] f64 mass, #[unit("s")] f64 time) -> f64 {
				{{expression}}
			}
			""";
		Assert.Null(StdPipeline.CompileOrNull(code, out var diagnostics));
		Assert.Contains(diagnostics, x => x.Message.Contains("Несовместимые размерности"));
	}

	[Theory]
	[InlineData("#[unit(\"m\")] fun f() {}")]
	[InlineData("fun f(#[unit(\"s\")] str x) {}")]
	[InlineData("fun f(#[unit(\"m//s\")] f64 x) {}")]
	public void Invalid_unit(string source) => Assert.Null(StdPipeline.CompileOrNull(source, out _));
}
