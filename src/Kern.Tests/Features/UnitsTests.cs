using Kern.Binding.Resolution;
using Kern.Cli.Infrastructure;
using Kern.Vm.Execution;
using Xunit;

namespace Kern.Tests.Features;

public sealed class UnitsTests
{
	private static CompileResult Compile(string source) =>
		SourceCompiler.Compile(new ProjectSources("app", ".", [("src/main.kern", source)]));

	[Theory]
	[InlineData(".*")]
	[InlineData("[distance]")]
	public void Extension_properties_preserve_dimensions_and_convert_to_base_units(string imports)
	{
		var result = Compile($"""
			use kern.units{imports}
			fun route() -> distance 50.km + (1.5:>f32).km
			fun average() -> f64 (route() / 30.minutes).kmh
			fun travel() -> f64 (90.kmh * (2:>i64).hours).km
			fun weight() -> f64 (2.kg - 500.g).mg
			fun rotation() -> f64 90.deg.rad
			fun delay() -> i64 1.5.seconds.total_ms
			fun storage() -> i64 (1.gib + 1.gb).bytes
			fun binary() -> f64 1.5.gib.mib
			fun fraction() -> f64 75.percent
			fun layout() -> f64 16.dp.px(2.0) + 14.sp.px(2.0, 1.25)
			fun work() -> f64 (2.kw * 3.hours).kwh
			fun volume_test() -> f64 (2.m * 3.m * 4.m).liters
			fun freezing() -> f64 32.fahrenheit.celsius
			fun invalid() -> f64 (route() / 0.ms).kmh
			""");
		Assert.True(result.Success, result.FailureMessage ?? string.Join("\n", result.ProjectMessages));
		var vm = new Interpreter(result.Program!.Module, new NativeResolver(result.Program.Catalog));
		Assert.Equal(103, vm.Run("average", []).AsF64, 10);
		Assert.Equal(180, vm.Run("travel", []).AsF64, 10);
		Assert.Equal(1500000, vm.Run("weight", []).AsF64);
		Assert.Equal(Math.PI / 2, vm.Run("rotation", []).AsF64, 12);
		Assert.Equal(1500, vm.Run("delay", []).AsI64);
		Assert.Equal(2073741824, vm.Run("storage", []).AsI64);
		Assert.Equal(1536, vm.Run("binary", []).AsF64);
		Assert.Equal(0.75, vm.Run("fraction", []).AsF64);
		Assert.Equal(67, vm.Run("layout", []).AsF64);
		Assert.Equal(6, vm.Run("work").AsF64);
		Assert.Equal(24000, vm.Run("volume_test").AsF64);
		Assert.Equal(0, vm.Run("freezing").AsF64, 10);
		Assert.Throws<KernPanic>(() => vm.Run("invalid", []));
	}

	[Fact]
	public void Cannot_add_mass_to_distance()
	{
		var result = Compile("use kern.units.*\nfun main { var mixed = 1.km + 1.kg }");
		Assert.False(result.Success);
		Assert.Contains(result.ProjectMessages, message => message.Contains("mass") && message.Contains("distance"));
	}
}
