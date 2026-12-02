using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class LibraryAndPatternRegressionTests
{
	[Fact]
	public void Range_handles_narrow_values_and_checks_nullable_or_unrelated_subjects()
	{
		const string source = """
			fun optional(i8? value) -> bool value !is -2..=2
			fun alternatives(i64 value) -> bool value !is 1..=4 | 8..=10
			fun unrelated(str value) -> bool value !is 1..=4
			fun run() -> bool {
				i8 minimum = -128i8
				i8 n = -2
				i8? value = n
				bool matched = match n { -2..=2 => true; _ => false }
				matched && minimum == -128i8 && !optional(value) && optional(nil) && unrelated("2") && !alternatives(3) && alternatives(7)
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Reflection_reports_specialized_returns_and_handles_primitives()
	{
		const string source = """
			fun run() -> bool {
				var string_type = typeof<str>()
				var list_type = typeof<list<i32>>()
				var first = list_type.get_method("first")!
				string_type.fields.len == 0 && string_type.properties.len == 0 &&
					string_type.constructors.len == 0 && string_type.get_property("missing") == nil &&
					first.return_type.name == "i32"
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Shared_update_accepts_a_function_and_core_to_str_resolves()
	{
		const string source = """
			fun run() -> str {
				var cell = shared<i32>(41)
				var updated = cell.update(fun(i32 value) -> i32 value + 1)
				to_str(updated)
			}
			""";
		Assert.Equal(KValue.Str("42"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void An_implicit_source_name_does_not_hide_the_namespaced_std_module()
	{
		var files = Kern.Std.StdSources.Include([("csv.kern", "use kern.csv[csv_parse]")]);
		Assert.Contains(files, file => file.Text.Contains("project kern.csv:", StringComparison.Ordinal));
	}
}
