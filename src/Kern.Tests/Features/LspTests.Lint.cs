using System.Text.Json.Nodes;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class LspTests
{
	[Fact]
	public void Lint_links_duplicate_key_and_marks_only_the_confusable_character()
	{
		const string source = """
			fun test(i32 name) {
				var nаme = 1
				var d = [2 + 2: 3, 4: 1]
			}
			""";
		var server = Create(out List<string> sent);
		Notify(server, "textDocument/didOpen", Document(source));
		var items = JsonNode.Parse(sent.Last())!["params"]!["diagnostics"]!.AsArray();
		var key = Assert.Single(items, d => (string?)d!["code"] == "KRN2605");
		var note = Assert.Single(key!["relatedInformation"]!.AsArray());
		Assert.Equal(Uri, (string?)note!["location"]!["uri"]);
		Assert.Equal(10, (int)note["location"]!["range"]!["start"]!["character"]!);
		var name = Assert.Single(items, d => (string?)d!["code"] == "KRN2610");
		Assert.Equal(6, (int)name!["range"]!["start"]!["character"]!);
		Assert.Equal(7, (int)name["range"]!["end"]!["character"]!);
	}

	[Theory]
	[InlineData("KRN2623", 5, 1)]
	[InlineData("KRN2603", 3, 1)]
	[InlineData("KRN2607", 4, 2)]
	public void Lint_publishes_warnings_and_precise_edits(string code, int line, int count)
	{
		const string source = """
			fun resize(i32 width, i32 height) { println(width) }
			fun main {
				var width = 3; var height = 4
				println("${width}")
				resize(height, width)
				println([1, 2, 3].len)
			}
			""";
		var server = Create(out List<string> sent);
		Notify(server, "textDocument/didOpen", Document(source));
		var diagnostics = JsonNode.Parse(sent.Last())!["params"]!["diagnostics"]!.AsArray();
		var item = Assert.Single(diagnostics, d => (string?)d!["code"] == code);
		Assert.Equal(2, (int)item!["severity"]!);
		Assert.Equal(line, (int)item["range"]!["start"]!["line"]!);
		var result = Call(server, 11, "textDocument/codeAction", new
		{
			textDocument = new { uri = Uri },
			range = item["range"]!.DeepClone(),
			context = new { diagnostics = Array.Empty<object>() },
		});
		var action = Assert.Single(result!.AsArray());
		var edits = action!["edit"]!["changes"]![Uri]!.AsArray();
		Assert.Equal(count, edits.Count);
		Assert.Equal(code == "KRN2623" ? "3" : count == 1 ? "f\"${width}\"" : "width", (string?)edits[0]!["newText"]);
	}
}
