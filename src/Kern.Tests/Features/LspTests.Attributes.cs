using Kern.Lsp.Protocol;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class LspTests
{
	[Fact]
	public void Attribute_completions_include_contracts_caller_metadata_and_json()
	{
		const string source = "#[requires(x > 0), ens";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		var result = Call(server, 8, "textDocument/completion", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), source.Length),
		});
		var labels = result!["items"]!.AsArray().Select(item => (string?)item!["label"]).ToList();
		foreach (string name in new[] { "requires", "ensures", "conditional", "unit", "named", "caller_line",
			"caller_file", "caller_name", "caller_expr", "memo", "observable", "json_name", "json_ignore", "json_skip_nil" })
			Assert.Contains(name, labels);
		Assert.DoesNotContain("fun", labels);
	}

	[Fact]
	public void Hover_explains_contracts_and_typed_scan_captures()
	{
		const string source = """
			#[requires(x > 0), ensures(result >= 0)]
			fun square(i32 x) -> i32 x * x
			fun parse(str text) -> i32 match text {
				scan("n={}", i32 number) => number
				_ => 0
			}
			""";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		Assert.Contains("постусловие", Hover("ensures"));
		Assert.Contains("i32 number", Hover("number)"));
		Assert.Contains("i32 number", Hover("number", true));

		string Hover(string word, bool last = false) => (string)Call(server, 5, "textDocument/hover", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), last ? source.LastIndexOf(word, StringComparison.Ordinal) : source.IndexOf(word, StringComparison.Ordinal)),
		})!["contents"]!["value"]!;
	}
}
