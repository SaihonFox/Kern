using Kern.Cli.Infrastructure;
using Kern.Tests.Features.Support;
using System.Text.Json.Nodes;
using Kern.Cli.Commands;
using Kern.Lsp;
using Kern.Tests.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class StandardDeriveTests
{
	[Theory]
	[InlineData("use kern.derive.protocols.*\n#[derive(hash)] type sample(i32 x)", "use kern.derive[derive]")]
	[InlineData("use kern.derive.*\n#[derive(hash)] type sample(i32 x)", "kern.derive.protocols")]
	[InlineData("use kern.derive[json]", "json")]
	[InlineData("use kern.derive.protocols[derive]", "derive")]
	[InlineData("use kern.derive[derive]\n#[derive(to_str)] fun f() -> i32 1", "KRN2101")]
	public void Attributes_and_protocols_have_independent_imports(string source, string error)
	{
		var result = SourceCompiler.CompileFiles([("test.kern", source)], "app", StdPipeline.Catalog(), CompileOptions.Default);
		Assert.False(result.Success);
		Assert.Contains(result.ProjectMessages, message => message.Contains(error, StringComparison.Ordinal));
	}

	[Fact]
	public void The_same_alias_can_name_an_attribute_and_a_protocol()
	{
		const string source = """
			use kern.derive[make = derive]
			use kern.derive.protocols[make = clone]
			#[make(make)]
			type sample(i32 id)
			fun run() -> i32 sample(9).clone().id
			""";
		Assert.Equal(KValue.I32(9), StdSourcePipeline.Run(source, "run"));
	}

	[Fact]
	public void Selected_exports_can_be_aliased()
	{
		const string source = """
			use kern.derive[generate = derive]
			use kern.derive.protocols[copy = clone, convert = from]
			type person(i32 id)
			#[generate(copy, convert(person))]
			type dto(i32 id)
			fun run() -> i32 dto.from(person(7)).clone().id
			""";
		Assert.Equal(KValue.I32(7), StdSourcePipeline.Run(source, "run"));
	}

	[Theory]
	[InlineData("", "hash")]
	[InlineData("use kern.derive.protocols[json]", "clone")]
	[InlineData("use kern.derive.protocols[copy = clone]", "clone")]
	[InlineData("use kern.derive.protocols[unknown]", "unknown")]
	[InlineData("use kern.derive.protocols[derive_owner]", "derive_owner")]
	public void Missing_or_private_protocols_are_rejected(string import, string name)
	{
		var source = $"use kern.derive[derive]\n{import}\n#[derive({name})]\ntype point(i32 x)";
		var result = SourceCompiler.CompileFiles([("test.kern", source)], "app", StdPipeline.Catalog(), CompileOptions.Default);
		Assert.False(result.Success);
		Assert.Contains(result.ProjectMessages, message => message.Contains(name, StringComparison.Ordinal) &&
			message.Contains("kern.derive.protocols", StringComparison.Ordinal));
	}

	[Fact]
	public void Generic_operators_use_the_instantiated_owner()
	{
		const string source = """
			use kern.derive[derive]
			use kern.derive.protocols[clone, compare, hash]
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
			use kern.derive[derive]
			use kern.derive.protocols.*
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
			use kern.derive[derive]
			use kern.derive.protocols[builder, json]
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
