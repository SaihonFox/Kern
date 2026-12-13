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
			type options(#[positive] i32 size, #[negative] i32 offset, #[not_empty] list<i32> values) {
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

	[Theory]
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
