using System.Text.Json;
using System.Text.Json.Nodes;
using Kern.Lsp;
using Xunit;

namespace Kern.Tests.Features;

public sealed class LspSymbolTests
{
	private const string Main = "file:///workspace/main.kern";
	private const string Lib = "file:///workspace/lib.kern";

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
