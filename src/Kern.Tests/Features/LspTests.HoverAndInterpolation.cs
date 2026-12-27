using System.Text.Json.Nodes;
using Kern.Lsp.Protocol;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class LspTests
{
	[Fact]
	public void Hover_displays_type_for_both_reflection_forms_and_their_locals()
	{
		const string source = """
			type item(i32 id)
			fun main {
				var schema = typeof<item>()
				var runtime_schema = typeof(item(1))
				var symbol = nameof(schema)
				var label = nameof<item>()
				println(schema.name)
				println(runtime_schema.name)
			}
			""";
		var server = Create(out var sent);
		Notify(server, "textDocument/didOpen", Document(source));
		Assert.Empty(JsonNode.Parse(sent.Last())!["params"]!["diagnostics"]!.AsArray());
		Assert.Contains("str symbol", Hover("symbol ="));
		Assert.Contains("str label", Hover("label ="));
		Assert.Contains("nameof(variable) -> str", Hover("nameof("));
		Assert.Contains("nameof<T>() -> str", Hover("nameof<"));
		Assert.Contains("type schema", Hover("schema ="));
		Assert.Contains("type runtime_schema", Hover("runtime_schema ="));
		Assert.Contains("typeof<T>() -> type", Hover("typeof<"));
		Assert.Contains("typeof(object value) -> type", Hover("typeof("));

		string Hover(string word) => (string)Call(server, 6, "textDocument/hover", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), source.IndexOf(word, StringComparison.Ordinal)),
		})!["contents"]!["value"]!;
	}

	[Fact]
	public void Hover_shows_named_parameters_defaults_and_inferred_declaration_types()
	{
		const string source = """
			type counter {
				fun add(i32 number, i32 offset = (1 + 2)) -> i32 number + offset
			}
			fun main {
				var c = counter()
				var total = c.add(4)
				println(f"total = ${total}")
			}
			""";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		Assert.Contains("add(i32 number, i32 offset = (1 + 2)) -> i32", HoverAt("add", last: false));
		Assert.Contains("add(i32 number, i32 offset = (1 + 2)) -> i32", HoverAt("add"));
		Assert.Contains("i32 total", HoverAt("total", last: false));
		Assert.Contains("i32 total", HoverAt("${total}", delta: 2));
		var signature = Call(server, 6, "textDocument/signatureHelp", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), source.IndexOf("add(4", StringComparison.Ordinal) + 4),
		});
		Assert.Contains("i32 offset = (1 + 2)", (string)signature!["signatures"]![0]!["label"]!);

		string HoverAt(string value, bool last = true, int delta = 0)
		{
			int offset = last ? source.LastIndexOf(value, StringComparison.Ordinal) : source.IndexOf(value, StringComparison.Ordinal);
			var hover = Call(server, 5, "textDocument/hover", new
			{
				textDocument = new { uri = Uri },
				position = Position(new TextMap(source), offset + delta),
			});
			return (string)hover!["contents"]!["value"]!;
		}
	}

	[Fact]
	public void Semantic_tokens_distinguish_interpolation_from_text_and_support_nested_strings()
	{
		const string source = """
			fun main {
				var amount = 5.0
				var digits = 2
				println(f"сумма 😀 ${amount:.2f} ${amount:.{digits}f} ${f"вложено ${amount}"}")
			}
			""";
		var server = Create(out _);
		JsonNode? info = Call(server, 1, "initialize", new { });
		var types = info!["capabilities"]!["semanticTokensProvider"]!["legend"]!["tokenTypes"]!.AsArray();
		Notify(server, "textDocument/didOpen", Document(source));
		var data = Call(server, 2, "textDocument/semanticTokens/full", DocumentId())!["data"]!.AsArray();
		var map = new TextMap(source);
		var classified = new Dictionary<(int Line, int Start), (string Kind, int Length)>();
		int line = 0, column = 0;
		for (int index = 0; index < data.Count; index += 5)
		{
			int deltaLine = (int)data[index]!;
			line += deltaLine;
			column = (deltaLine == 0 ? column : 0) + (int)data[index + 1]!;
			classified.Add((line, column), ((string)types[(int)data[index + 3]!]!, (int)data[index + 2]!));
		}
		foreach (string name in new[] { "amount:", "amount}", "digits}" })
			Assert.Equal(("variable", 6), classified[map.Position(source.IndexOf(name, StringComparison.Ordinal))]);
		Assert.Equal(("string", 4), classified[map.Position(source.IndexOf(":.2f", StringComparison.Ordinal))]);
	}
}
