using System.Text.Json;
using System.Text.Json.Nodes;
using Kern.Cli.Commands;
using Kern.Lsp;
using Xunit;

namespace Kern.Tests.Features;

public sealed class LspSymbolTests
{
	private const string Main = "file:///workspace/main.kern";
	private const string Lib = "file:///workspace/lib.kern";
	private const string Macros = "file:///workspace/macros.kern";

	[Fact]
	public void References_and_rename_follow_an_import_across_documents()
	{
		var server = new LspServer(_ => { });
		Open(server, Lib, "pub fun twice(i32 value) -> i32 { value + value }");
		Open(server, Main, "use lib[twice]\nfun main { twice(3) }");
		var references = Request(server, "references", Main, 1, 12,
			new { includeDeclaration = false });
		Assert.Equal(2, references["result"]!.AsArray().Count);
		var edits = Request(server, "rename", Lib, 0, 9, newName: "double_it");
		var changes = edits["result"]!["changes"]!;
		Assert.Single(changes[Lib]!.AsArray());
		Assert.Equal(2, changes[Main]!.AsArray().Count);
	}

	[Fact]
	public void Rename_distinguishes_parameters_and_rejects_collisions()
	{
		var server = new LspServer(_ => { });
		Open(server, Main, "fun plus(i32 x, i32 y) -> i32 { x + y }\nfun other(i32 x) -> i32 { x }");
		var response = Request(server, "rename", Main, 0, 13, newName: "lhs");
		Assert.Equal(2, response["result"]!["changes"]![Main]!.AsArray().Count);
		Assert.NotNull(Request(server, "prepareRename", Main, 0, 13)["result"]);
		Assert.NotNull(Request(server, "rename", Main, 0, 13, newName: "y")["error"]);
		Assert.NotNull(Request(server, "rename", Main, 0, 13, newName: "fun")["error"]);
	}

	[Fact]
	public void Rename_edits_a_forwarded_macro_argument_once_even_if_expansion_duplicates_it()
	{
		var server = MacroServer("""
			#[macro("expr")]
			fun twice(macro_ctx m) -> str "(" + m.args[0] + ") + (" + m.args[0] + ")"
			#[macro("expr")]
			fun nested(macro_ctx m) -> str "twice!(" + m.args[0] + ")"
			""");
		Open(server, Main, "fun probe(i32 value) -> i32 {\n\tnested!(value)\n}");

		Assert.NotNull(Request(server, "prepareRename", Main, 1, 10)["result"]);
		var references = Request(server, "references", Main, 1, 10, new { includeDeclaration = true });
		Assert.Equal(2, references["result"]!.AsArray().Count);
		var response = Request(server, "rename", Main, 1, 10, newName: "input");
		var changes = response["result"]!["changes"]!.AsObject();
		Assert.Single(changes);
		var edits = changes[Main]!.AsArray();
		Assert.Equal(2, edits.Count);
		Assert.All(edits, edit => Assert.Equal("input", (string?)edit!["newText"]));
		Assert.Contains(edits, edit =>
			(int?)edit!["range"]!["start"]!["line"] == 1 && (int?)edit["range"]!["start"]!["character"] == 9);
	}

	[Fact]
	public void Rename_preserves_uses_generated_from_the_renamed_type_name()
	{
		var server = MacroServer("""
			#[macro]
			fun make_factory(macro_ctx m) {
				m.top("fun factory() -> " + m.target.name + " " + m.target.name + "()")
			}
			""");
		Open(server, Main, "#[make_factory]\ntype sample {}\nfun probe() -> sample factory()");

		var response = Request(server, "rename", Main, 1, 6, newName: "record_sample");
		var changes = response["result"]!["changes"]!.AsObject();
		Assert.Single(changes);
		Assert.Equal(2, changes[Main]!.AsArray().Count);
	}

	[Fact]
	public void Rename_rejects_a_hard_coded_generated_reference()
	{
		var server = MacroServer("""
			#[macro("expr")]
			fun hardcoded(macro_ctx m) -> str "original()"
			""");
		Open(server, Main, "fun original() -> i32 1\nfun probe() -> i32 hardcoded!()");

		var response = Request(server, "rename", Main, 0, 5, newName: "replacement");
		Assert.NotNull(response["error"]);
		Assert.Null(response["result"]);
	}

	[Fact]
	public void Rename_rejects_rebinding_a_generated_reference_to_an_import()
	{
		var server = MacroServer("""
			#[macro("expr")]
			fun hardcoded(macro_ctx m) -> str "original()"
			""");
		Open(server, Lib, "pub fun original() -> i32 99");
		Open(server, Main, "use lib[original]\nfun original() -> i32 1\nfun probe() -> i32 hardcoded!()");

		var response = Request(server, "rename", Main, 1, 5, newName: "replacement");
		Assert.Contains("после раскрытия макросов", (string?)response["error"]?["message"]);
		Assert.Null(response["result"]);
	}

	[Fact]
	public void Rename_rejects_capture_inside_generated_code_even_when_new_code_can_compile()
	{
		var server = MacroServer("""
			#[macro("expr")]
			fun wrap(macro_ctx m) -> str "(fun(i32 taken) -> i32 " + m.args[0] + ")(0)"
			""");
		Open(server, Main, "fun probe(i32 value) -> i32 wrap!(value)");

		Assert.NotNull(Request(server, "rename", Main, 0, 15, newName: "free_name")["result"]);
		Assert.NotNull(Request(server, "rename", Main, 0, 15, newName: "taken")["error"]);
	}

	private static LspServer MacroServer(string source)
	{
		var server = new LspServer(_ => { }, analysisFactory: LspProjectAnalysis.Create);
		Open(server, Macros, "use kern.macro[macro_ctx]\n" + source);
		return server;
	}

	private static JsonNode Request(LspServer server, string method, string uri, int line, int character,
		object? context = null, string? newName = null)
	{
		var message = JsonSerializer.Serialize(new { jsonrpc = "2.0", id = 1, method = "textDocument/" + method,
			@params = new { textDocument = new { uri }, position = new { line, character }, context, newName } });
		return JsonNode.Parse(server.Handle(message)!)!;
	}

	private static void Open(LspServer server, string uri, string text) =>
		server.Handle(JsonSerializer.Serialize(new { jsonrpc = "2.0", method = "textDocument/didOpen",
			@params = new { textDocument = new { uri, text } } }));
}
