using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class PropertyTestingTests
{
	[Fact]
	public void Generates_typed_values_and_composes_list_generators()
	{
		const string source = """
			use kern.test.*

			fun probe() -> bool {
				test.for_all(test.gen_i32(-4, 8), fun(i32 n) -> bool n >= -4 && n <= 8)
				test.for_all(test.gen_bool(), fun(bool value) -> bool value || !value, 20)
				test.for_all(test.gen_str(5), fun(str value) -> bool value.len <= 5, cases: 20, seed: 319)
				test.for_all(test.gen_list(test.gen_i32(2, 2), 5), fun(list<i32> values) -> bool values.len <= 5, 20, 319)
				true
			}
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "probe"));
	}

	[Fact]
	public void Reports_reproducible_counterexample_and_shrinks_towards_the_boundary()
	{
		const string source = """
			use kern.test.*

			fun probe() {
				test.for_all(test.gen_i32(0, 1000), fun(i32 n) -> bool n < 10, 40, 379)
			}
			""";

		string failure = StdPipeline.RunPanics(source, "probe").Message;
		Assert.Contains("seed=379", failure);
		Assert.Contains("контрпример 10:", failure);
		Assert.Equal(failure, StdPipeline.RunPanics(source, "probe").Message);
	}

	[Fact]
	public void Panics_in_the_property_report_a_shrunk_list_and_the_assertion()
	{
		const string source = """
			use kern.test.*

			fun probe() {
				var lists = test.gen_list(test.gen_i32(1, 50), 8)
				test.for_all(lists, fun(list<i32> values) -> bool {
					test.assert(values.len == 0, "ожидался пустой список")
					true
				}, 40, 22)
			}
			""";

		string failure = StdPipeline.RunPanics(source, "probe").Message;
		Assert.Contains("контрпример [1]", failure);
		Assert.Contains("ожидался пустой список", failure);
	}

	[Fact]
	public void Rejects_invalid_generation_bounds()
	{
		const string source = """
			use kern.test.*

			fun invalid_range() { test.gen_i32(10, -1) }
			fun invalid_length() { test.gen_str(-1) }
			fun invalid_cases() { test.for_all(test.gen_bool(), fun(bool v) -> bool v, 0) }
			""";

		Assert.Contains("min", StdPipeline.RunPanics(source, "invalid_range").Message);
		Assert.Contains("max_length", StdPipeline.RunPanics(source, "invalid_length").Message);
		Assert.Contains("cases", StdPipeline.RunPanics(source, "invalid_cases").Message);
	}
}
