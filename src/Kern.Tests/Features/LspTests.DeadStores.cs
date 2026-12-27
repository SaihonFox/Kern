using System.Text.Json.Nodes;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class LspTests
{
	[Theory]
	[InlineData("20", "")]
	[InlineData("side_effect()", "_")]
	public void Dead_store_fix_keeps_declaration_and_side_effects(string value, string replacement)
	{
		string source = $$"""
			fun side_effect() -> i32 { println(1); 1 }
			fun main {
				var x = 10
				println(x)
				x = {{value}}
				x = 30
				println(x)
			}
			""";
		var server = Create(out List<string> sent);
		Notify(server, "textDocument/didOpen", Document(source));
		var diagnostics = JsonNode.Parse(sent.Last())!["params"]!["diagnostics"]!.AsArray();
		var item = Assert.Single(diagnostics, d => (string?)d!["code"] == "KRN2609");
		var result = Call(server, 11, "textDocument/codeAction", new
		{
			textDocument = new { uri = Uri },
			range = item!["range"]!.DeepClone(),
			context = new { diagnostics = Array.Empty<object>() },
		});
		var action = Assert.Single(result!.AsArray());
		var edit = Assert.Single(action!["edit"]!["changes"]![Uri]!.AsArray());
		Assert.Equal(replacement, (string?)edit!["newText"]);
		Assert.Equal(4, (int)edit["range"]!["start"]!["line"]!);
		Assert.Equal(replacement == "_" ? 2 : 7, (int)edit["range"]!["end"]!["character"]!);
	}
}
