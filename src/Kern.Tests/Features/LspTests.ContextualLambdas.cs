using System.Text.Json.Nodes;
using Kern.Lsp.Protocol;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class LspTests
{
	[Fact]
	public void Hover_on_inferred_lambda_parameters_shows_element_type()
	{
		const string source = """
			fun main {
				list<i32> numbers = [1, 2, 3]
				println(numbers.map(fun(x) -> i32 x * 2))
			}
			""";
		var server = Create(out var sent);
		Notify(server, "textDocument/didOpen", Document(source));
		Assert.Empty(JsonNode.Parse(sent.Last())!["params"]!["diagnostics"]!.AsArray());
		string[] markers = ["x)", "x *"];
		foreach (string marker in markers)
		{
			var hover = Call(server, 6, "textDocument/hover", new
			{
				textDocument = new { uri = Uri },
				position = Position(new TextMap(source), source.IndexOf(marker, StringComparison.Ordinal)),
			});
			Assert.Contains("i32 x", (string?)hover?["contents"]?["value"]);
		}
	}
}
