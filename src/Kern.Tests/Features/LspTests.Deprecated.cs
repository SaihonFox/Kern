using System.Text.Json.Nodes;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class LspTests
{
	[Theory]
	[InlineData("true", 1)]
	[InlineData("false", 2)]
	public void Deprecated_preserves_named_arguments(string error, int severity)
	{
		var source = $$"""
			#[deprecated("Используйте save", replace = save, error = {{error}})]
			fun old_save(str path) {}
			fun save(str path) {}
			fun main() { old_save(path: "data") }
			""";
		var server = Create(out List<string> sent);
		Notify(server, "textDocument/didOpen", Document(source));
		var diagnostics = JsonNode.Parse(sent.Last())!["params"]!["diagnostics"]!.AsArray();
		var item = Assert.Single(diagnostics, d => (string?)d!["code"] == "KRN2306");
		Assert.Equal(severity, (int)item!["severity"]!);
		var result = Call(server, 11, "textDocument/codeAction", new
		{
			textDocument = new { uri = Uri },
			range = item["range"]!.DeepClone(),
			context = new { diagnostics = Array.Empty<object>() },
		});
		var action = Assert.Single(result!.AsArray());
		var edit = Assert.Single(action!["edit"]!["changes"]![Uri]!.AsArray());
		Assert.Equal("save", (string?)edit!["newText"]);
		Assert.Equal(13, (int)edit["range"]!["start"]!["character"]!);
		Assert.Equal(21, (int)edit["range"]!["end"]!["character"]!);
	}
}
