using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Compiler.Optimization;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class PercentOperatorTests
{
	[Theory]
	[InlineData("200 +% 5", 210)]
	[InlineData("200 -% 5", 190)]
	[InlineData("200 *% 5", 10)]
	[InlineData("200 /% 5", 4000)]
	[InlineData("99 +% 5", 103)]
	[InlineData("99 -% 5", 94)]
	[InlineData("(-99) +% 5", -103)]
	[InlineData("(-99) -% 5", -94)]
	[InlineData("100 +% 5 * 2", 110)]
	[InlineData("10 + 200 *% 5", 20)]
	[InlineData("2147483647 *% 100", int.MaxValue)]
	[InlineData("2147483647 +% 100", -2)]
	[InlineData("99 % 5", 4)]
	public void Integer_results_before_and_after_folding(string expression, int expected)
	{
		var module = StdPipeline.Compile("fun test() -> i32 " + expression).Module;
		var resolver = new NativeResolver(StdPipeline.Catalog());
		Assert.Equal(KValue.I32(expected), new Interpreter(KbcReader.Read(KbcWriter.Write(module)), resolver).Run("test"));
		Assert.Equal(KValue.I32(expected), new Interpreter(ConstantFolder.Fold(module), resolver).Run("test"));
	}

	[Fact]
	public void Assignment_and_remainder() =>
		Assert.Equal(KValue.I32(5), StdPipeline.Run("""
			fun test() -> i32 {
				var price = 200
				price +%= 10
				price -%= 50
				price *%= 50
				price /%= 50
				price %= 7
				price
			}
			""", "test"));

	[Fact]
	public void Fractions_are_preserved() =>
		Assert.Equal(103.95, StdPipeline.Run("fun test() -> f64 99.0 +% 5.0", "test").AsF64, 10);

	[Fact]
	public void Mixed_operands_share_float_type() =>
		Assert.Equal(103.95, StdPipeline.Run("fun test() -> f64 99 +% 5.0", "test").AsF64, 10);

	[Fact]
	public void Float_zero_divisor_follows_ieee() =>
		Assert.True(double.IsPositiveInfinity(StdPipeline.Run("fun test() -> f64 100.0 /% 0.0", "test").AsF64));

	[Fact]
	public void Index_expression_runs_once() =>
		Assert.Equal(KValue.I32(1051), StdPipeline.Run("""
			fun test() -> i32 {
				var amounts = [100, 200]
				var calls = 0
				fun take_index() -> i32 {
					calls += 1
					calls - 1
				}
				amounts[take_index()] +%= 5
				amounts[0] * 10 + calls
			}
			""", "test"));

	[Fact]
	public void Integer_zero_divisor_panics() =>
		Assert.Contains("ноль", StdPipeline.RunPanics("fun test() -> i32 100 /% 0", "test").Message);

	[Fact]
	public void Wide_unsigned_intermediate_is_exact() =>
		Assert.Equal(KValue.U64(ulong.MaxValue), StdPipeline.Run("fun test(u64 x, u64 p) -> u64 x *% p",
			"test", KValue.U64(ulong.MaxValue), KValue.U64(100)));
}
