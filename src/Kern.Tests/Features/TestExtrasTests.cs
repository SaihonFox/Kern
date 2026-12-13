using Kern.Runtime.Test;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class TestExtrasTests : IDisposable
{
	private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("kern-test-extras-");

	private string FileName(string name) => Path.Combine(_root.FullName, name).Replace('\\', '/');

	public void Dispose() => _root.Delete(recursive: true);

	[Fact]
	public void Snapshot_mismatch_shows_diff_without_overwriting_the_reference()
	{
		string path = FileName("reference.snap");
		Assert.Throws<KernPanic>(() => TestModule.AssertSnapshot(path, KValue.Str("new")));
		Assert.False(File.Exists(path));
		TestModule.SaveSnapshot(path, KValue.Str("header\r\nold\r\n"));
		TestModule.AssertSnapshot(path, KValue.Str("header\nold\n"));
		var failure = Assert.Throws<KernPanic>(() => TestModule.AssertSnapshot(path, KValue.Str("header\nnew\n")));
		Assert.Contains("-old", failure.Message);
		Assert.Contains("+new", failure.Message);
		Assert.Equal("header\nold\n", File.ReadAllText(path));
	}

	[Fact]
	public void File_cases_parse_records_and_produce_stable_sorted_snapshots()
	{
		string path = FileName("rows.json");
		string snapshot = FileName("rows.snap");
		File.WriteAllText(path, """[{"b":2,"a":1,"expected":3},{"a":-3,"b":4,"expected":1}]""");
		string source = $$"""
			use kern.test.*
			unit sum_case(i32 b, i32 a, i32 expected)
			fun run() -> i32 {
				var rows = test_cases<sum_case>("{{path}}")
				for_cases<sum_case>("{{path}}", fun(sum_case row) {
					assert_eq(row.expected, row.a + row.b)
				})
				save_snapshot("{{snapshot}}", rows)
				assert_snapshot("{{snapshot}}", rows)
				rows.len
			}
			""";
		Assert.Equal(KValue.I32(2), StdPipeline.Run(source, "run"));
		Assert.StartsWith("[\n  {\n    \"a\": 1,\n    \"b\": 2", File.ReadAllText(snapshot));
	}

	[Theory]
	[InlineData("[]", "непустой")]
	[InlineData("{}", "JSON-массив")]
	[InlineData("[1, false]", "набор 2")]
	[InlineData("[1, null]", "набор 2")]
	[InlineData("[1, -3]", "набор 2")]
	public void File_cases_fail_on_bad_input_or_failed_assertion(string data, string reason)
	{
		string path = FileName("rows.json");
		File.WriteAllText(path, data);
		string source = $$"""
			use kern.test.*
			fun run() {
				for_cases<i32>("{{path}}", fun(i32 value) { assert(value > 0) })
			}
			""";
		string message = StdPipeline.RunPanics(source, "run").Message;
		Assert.Contains(reason, message);
		Assert.Contains("rows.json", message);
	}

	[Fact]
	public void Benchmark_counts_warmup_separately_and_reports_nonnegative_durations()
	{
		const string source = """
			use kern.test.*
			fun run() -> i32 {
				var calls = 0
				var sample = benchmark(8, 2, fun() { calls += 1 })
				assert_eq(8, sample.iterations)
				assert(sample.total_ms >= 0.0)
				assert(sample.min_ns >= 0.0)
				assert(sample.max_ns >= sample.min_ns)
				assert(sample.mean_ns >= 0.0)
				calls
			}
			""";
		Assert.Equal(KValue.I32(10), StdPipeline.Run(source, "run"));
	}
}
