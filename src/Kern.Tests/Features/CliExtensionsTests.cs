using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class CliExtensionsTests
{
	[Theory]
	[InlineData("p", "sub")]
	[InlineData("sub", "p")]
	public void Inherited_aliases_must_be_unambiguous(string first, string second)
	{
		string source = $$"""
			fun run() {
				var p = cli.parser("app", "")
				var sub = p.command("add", "")
				{{first}}.flag("verbose", "v", "")
				{{second}}.flag("version", "v", "")
			}
			""";
		Assert.Contains("-v", StdPipeline.RunPanics(source, "run").Message);
	}

	[Fact]
	public void Nested_commands_inherit_options_and_validate_arguments()
	{
		const string source = """
			fun parsed() -> str {
				var p = cli.parser("app", "")
				p.flag("verbose", "v", "")
				var sub = p.command("db", "").command("add", "")
				sub.argument("id", "i32", "")
				sub.typed_option("ratio", "r", "f64", "0.5", "")
				sub.typed_option("active", "a", "bool", "true", "")
				match p.parse(["db", "add", "-v", "-afalse", "--", "-12"]) {
					Ok(v) => f"${v.command()}/${v.flag("verbose")}/${v.integer("id") + 1}/${v.number("ratio") == 0.5}/${v.boolean("active")}"
					Err(e) => e
				}
			}
			""";
		Assert.Equal(KValue.Str("db add/true/-11/true/false"), StdPipeline.Run(source, "parsed"));
	}

	[Theory]
	[InlineData("\"wrong\"")]
	[InlineData("\"add\"")]
	[InlineData("\"add\", \"2147483648\"")]
	[InlineData("\"add\", \"3\", \"4\"")]
	[InlineData("\"add\", \"3\", \"--ratio=NaN\"")]
	[InlineData("\"add\", \"3\", \"-rabc\"")]
	public void Invalid_arguments_are_errors(string args)
	{
		string source = $$"""
			fun rejected() -> bool {
				var p = cli.parser("app", "")
				var sub = p.command("add", "")
				sub.argument("id", "i32", "")
				sub.typed_option("ratio", "r", "f64", "1", "")
				match p.parse([{{args}}]) {
					Ok(_) => false
					Err(e) => e.len > 0
				}
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "rejected"));
	}

	[Fact]
	public void Help_and_completion_use_the_selected_command()
	{
		const string source = """
			fun help() -> bool {
				var p = cli.parser("app", "")
				var sub = p.command("add", "")
				sub.argument("id", "i32", "")
				sub.flag("verbose", "v", "")
				match p.parse(["add", "--help"]) {
					Ok(v) => v.help_requested && v.usage().starts_with("Usage: app add [options] <id:i32>") && p.complete("ad")[0] == "add" && sub.complete("--v")[0] == "--verbose"
					Err(_) => false
				}
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "help"));
	}
}
