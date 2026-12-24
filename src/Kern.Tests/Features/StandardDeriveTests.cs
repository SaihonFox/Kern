using System.Text.Json.Nodes;
using Kern.Cli.Commands;
using Kern.Lsp;
using Kern.Tests.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class StandardDeriveTests
{
	[Fact]
	public void Generic_operators_use_the_instantiated_owner()
	{
		const string source = """
			#[derive(clone, compare, hash)]
			unit pair<T>(T value, str label)
			fun run() -> bool {
				var a = pair<i32>(1, "one")
				var b = a.clone()
				ret a.compare(b) == 0 && a.hash() == b.hash() && b.value == 1
			}
			""";
		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "run"));
	}

	[Fact]
	public void Standard_macros_compose_and_expose_real_methods()
	{
		const string source = """
			type user(i32 id, str name, str password)
			#[derive(from(user), hash, compare, clone, to_debug, to_str, json, to_tuple, builder)]
			type profile(i32 id, str name)
			fun run() -> bool {
				var u = user(42, "ann", "test")
				var p = u:>profile
				var copy = p.clone()
				copy.name = "bob"
				ret profile.from(u).name == p.name && p.name == "ann" &&
					p.compare(copy) < 0 && p.clone().hash() == p.hash() &&
					p.to_debug() == "profile(id=42, name=\"ann\")" &&
					typeof<profile>().get_method("to_debug") != nil
			}
			""";
		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "run"));
	}
}

public sealed partial class LspTests
{
	[Fact]
	public void Standard_derives_are_available_with_project_code_disabled()
	{
		var sent = new List<string>();
		var server = new LspServer(sent.Add, analysisFactory: () => LspProjectAnalysis.Create(executeProjectCode: false));
		Call(server, 1, "initialize", new { });
		const string text = """
			#[derive(builder, json)]
			type item(i32 id)
			fun main { println(item.builder().id(1).build().to_json()) }
			""";
		Notify(server, "textDocument/didOpen", new { textDocument = new { uri = Uri, text } });
		Assert.NotEmpty(sent);
		Assert.False(JsonNode.Parse(sent[^1])!["params"]!["diagnostics"]!.AsArray().Any(
			item => (int)item!["severity"]! == 1), sent[^1]);
	}
}
