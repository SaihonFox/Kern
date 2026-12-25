using Kern.Binding.Resolution;
using Kern.Cli.Infrastructure;
using Kern.Vm.Execution;
using Xunit;

namespace Kern.Tests.Features;

public sealed class ValidationTests
{
	private static CompileResult Compile(string source) =>
		SourceCompiler.Compile(new ProjectSources("app", ".", [("src/main.kern", source)]));

	[Fact]
	public void Validates_primary_fields_properties_and_collections()
	{
		var result = Compile("""
			use kern.validation.*
			unit user(#[required] str name, #[email] str email, #[range(-1, 150)] i32 age)
			type options(#[range(0.., include_start = false)] i32 size, #[range(..0)] i32 offset, #[length(1..)] list<i32> values) {
				#[url] str website = "bad"
				#[one_of("red", "blue")] str color = "green"
				#[length(2, 4), pattern("^[a-z]+$")] str tag { get; set } = "1"
			}
			fun valid() -> bool validate(user("Ян", "a@b.ru", -1)).is_valid
			fun check() -> str {
				var report = validate(user("  ", "bad", 151))
				var text = ""
				loop error in report.errors {
					text = text + error.field + "=" + error.rule + " "
				}
				text
			}
			fun count() -> i32 validation.validate(options(0, 0, <i32>[])).errors.len
			fun metadata() -> str typeof<user>().fields[0].attributes[0].name
			""");
		Assert.True(result.Success, result.FailureMessage ?? string.Join("\n", result.ProjectMessages));
		var vm = new Interpreter(result.Program!.Module, new NativeResolver(result.Program.Catalog));
		Assert.True(vm.Run("valid", []).AsBool);
		Assert.Equal("name=required email=email age=range ", vm.Run("check", []).AsStr);
		Assert.Equal(7, vm.Run("count", []).AsI32);
		Assert.Equal("required", vm.Run("metadata", []).AsStr);
	}

	[Fact]
	public void Open_and_closed_bounds_preserve_fractional_values_and_metadata()
	{
		var result = Compile("""
			unit sample(#[range(0.., include_start = false)] f64 amount,
				#[range(..0)] f64 offset, #[length(1..)] str? label,
				#[range(-2..=2)] i32 code, #[range(..=0)] i32 limit)
			fun valid() -> bool validation.validate(sample(0.25, -0.5, " ", 2, 0)).is_valid
			fun invalid() -> i32 validation.validate(sample(0.0, 0.0, nil, -3, 1)).errors.len
			fun empty() -> i32 validation.validate(sample(1.0, -1.0, "", -2, -1)).errors.len
			fun metadata() -> str? typeof<sample>().fields[0].attributes[0].named("include_start")
			""");
		Assert.True(result.Success, string.Join("\n", result.ProjectMessages));
		var vm = new Interpreter(result.Program!.Module, new NativeResolver(result.Program.Catalog));
		Assert.True(vm.Run("valid", []).AsBool);
		Assert.Equal(5, vm.Run("invalid", []).AsI32);
		Assert.Equal(1, vm.Run("empty", []).AsI32);
		Assert.Equal("false", vm.Run("metadata", []).AsStr);
	}

	[Theory]
	[InlineData("unit bad(#[range(0.., include_start = 1)] i32 value)")]
	[InlineData("unit bad(#[range(0.., false)] i32 value)")]
	[InlineData("unit bad(#[range(0.., include_start = false, include_start = true)] i32 value)")]
	public void Rejects_invalid_boundary_flags(string source)
	{
		Assert.False(Compile(source).Success);
	}

	[Theory]
	[InlineData("unit bad(#[range(..)] i32 value)")]
	[InlineData("unit bad(#[range(0..=)] i32 value)")]
	[InlineData("unit bad(#[range(1..1)] i32 value)")]
	[InlineData("unit bad(#[length(0..1, include_start = false)] str value)")]
	[InlineData("unit bad(#[range(..2, include_start = true)] i32 value)")]
	[InlineData("unit bad(#[positive] i32 value)")]
	[InlineData("unit bad(#[negative] i32 value)")]
	[InlineData("unit bad(#[not_empty] str value)")]
	[InlineData("unit bad(#[range(100, 1)] i32 age)")]
	[InlineData("unit bad(#[length(-1, 1)] str name)")]
	[InlineData("unit bad(#[pattern(\"[\")] str text)")]
	[InlineData("unit bad(#[missing_rule] str name)")]
	[InlineData("#[email] fun bad {}")]
	public void Rejects_bad_validation_attributes(string source)
	{
		var result = Compile(source);
		Assert.False(result.Success);
		Assert.Contains(result.ProjectMessages, message => message.Contains("KRN2101") || message.Contains("KRN2307"));
	}
}
