using System.Text.Json.Nodes;
using Kern.Lsp.Protocol;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class LspTests
{
	[Fact]
	public void Tuple_completions_include_inferred_and_explicit_names()
	{
		const string source = """
			fun main() {
				var x = 1
				var y = 2
				var point = (x, y, area = x * y)
				println(point.area)
			}
			""";
		var server = Create(out var sent);
		Notify(server, "textDocument/didOpen", Document(source));
		Assert.Empty(JsonNode.Parse(sent.Last())!["params"]!["diagnostics"]!.AsArray());
		var result = Call(server, 8, "textDocument/completion", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), source.IndexOf("point.area", StringComparison.Ordinal) + 6),
		});
		var labels = result!["items"]!.AsArray().Select(item => (string?)item!["label"]).ToList();
		Assert.Contains("x", labels);
		Assert.Contains("y", labels);
		Assert.Contains("area", labels);
	}
}
