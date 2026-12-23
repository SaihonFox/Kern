using System.Text.Json.Nodes;
using Kern.Lsp;
using Kern.Lsp.Protocol;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class LspTests
{
	private const string AddSource = "fun add(i32 left, i32 right) -> i32 { left + right }\n";

	[Theory]
	[InlineData("unit Settings(str label)\nfun main {\n\tvar s = Settings(\"ok\")\n\tprintln(s.\n}", "s.", 2)]
	[InlineData("unit Settings(str label)\nfun main {\n\tvar s = Settings(\"ok\")\n\tprintln(s.\n\tvar x = 1\n\tprintln(x)\n}", "s.", 2)]
	[InlineData("unit Settings(str label)\nfun main {\n\tvar s = Settings(\"ok\")\n\tprintln(s.", "s.", 2)]
	[InlineData("unit Settings(str label)\ntype Factory { fun create() -> Settings { Settings(\"ok\") } }\nfun main {\n\tvar f = Factory()\n\tprintln(f.create().\n}", "f.create().", 11)]
	[InlineData("unit Settings(str label)\nfun main {\n\tvar s = Settings(\"ok\")\n\tprintln(\n\tprintln(s.)\n}", "s.", 2)]
	public void Completion_after_dot_repairs_unfinished_calls(string source, string marker, int delta)
	{
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		int offset = source.LastIndexOf(marker, StringComparison.Ordinal) + delta;
		JsonNode? result = Call(server, 8, "textDocument/completion", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), offset),
		});
		var labels = result!["items"]!.AsArray().Select(item => (string?)item!["label"]).ToList();
		Assert.Contains("label", labels);
	}

	[Theory]
	[InlineData(AddSource + "fun main {\n\tadd(", "\tadd(", 5, "add(i32 left, i32 right) -> i32", 0)]
	[InlineData(AddSource + "fun main {\n\tadd(1, \n\tprintln(\"x\")\n}", "add(1, ", 7, "add(i32 left, i32 right) -> i32", 1)]
	[InlineData(AddSource + "fun main {\n\tadd(1, \n}", "add(1, ", 7, "add(i32 left, i32 right) -> i32", 1)]
	[InlineData(AddSource + "fun main {\n\tadd(1 + \n\tprintln(\"x\")\n}", "add(1 + ", 8, "add(i32 left, i32 right) -> i32", 0)]
	[InlineData(AddSource + "fun main {\n\tadd(1 + \n}", "add(1 + ", 8, "add(i32 left, i32 right) -> i32", 0)]
	[InlineData(AddSource + "fun main {\n\tadd(left: 1, \n\tprintln(\"x\")\n}", "add(left: 1, ", 13, "add(i32 left, i32 right) -> i32", 1)]
	[InlineData(AddSource + "fun main {\n\tadd(1, )\n\tprintln(\"x\")\n}", "add(1, ", 7, "add(i32 left, i32 right) -> i32", 1)]
	[InlineData("fun inner(i32 a, i32 b) { }\n" + AddSource + "fun main {\n\tadd(inner(1, \n\tprintln(\"x\")\n}", "inner(1, ", 9, "inner(i32 a, i32 b)", 1)]
	[InlineData("fun show(list<i32> values) { }\nfun main {\n\tshow([1, 2\n}", "show([1, 2", 10, "show(list<i32> values)", 0)]
	[InlineData(AddSource + "fun main {\n\tadd(\"abc", "add(\"abc", 8, "add(i32 left, i32 right) -> i32", 0)]
	[InlineData("unit Settings(str label)\nfun consume(Settings s) { }\nfun main {\n\tvar s = Settings(\"ok\")\n\tconsume(s.\n\tprintln(\"x\")\n}", "consume(s.", 10, "consume(Settings s)", 0)]
	public void Signature_help_repairs_unfinished_expressions(string source, string marker, int delta,
		string label, int active)
	{
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		int offset = source.LastIndexOf(marker, StringComparison.Ordinal) + delta;
		JsonNode? result = Call(server, 8, "textDocument/signatureHelp", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), offset),
		});
		Assert.NotNull(result);
		Assert.Equal(label, (string?)result!["signatures"]![0]!["label"]);
		Assert.Equal(active, (int)result["activeParameter"]!);
	}

	[Fact]
	public void Navigation_and_hover_fall_back_to_tokens_when_project_has_parse_errors()
	{
		const string valid = "fun helper(i32 n) -> i32 { n }\nfun main {\n\tvar value = 7\n\tprintln(helper(value))\n}\n";
		string brokenAfter = valid + "fun other() {\n\tprintln(\n";
		string brokenBefore = "fun other() {\n\tprintln(\n}\n" + valid;

		var local = Lookup(brokenAfter, "value)", 0);
		Assert.Contains("i32 value", local.Hover);
		Assert.Equal(2, (int)local.Definition!["range"]!["start"]!["line"]!);
		Assert.Equal(5, (int)local.Definition["range"]!["start"]!["character"]!);

		var declaration = Lookup(brokenAfter, "value =", 0);
		Assert.Contains("i32 value", declaration.Hover);
		Assert.Equal(2, (int)declaration.Definition!["range"]!["start"]!["line"]!);

		var function = Lookup(brokenAfter, "helper(value", 0);
		Assert.Contains("helper(i32 n) -> i32", function.Hover);
		Assert.Equal(0, (int)function.Definition!["range"]!["start"]!["line"]!);

		var before = Lookup(brokenBefore, "value)", 0);
		Assert.Contains("i32 value", before.Hover);
		Assert.Equal(5, (int)before.Definition!["range"]!["start"]!["line"]!);

		var parameter = Lookup("fun helper(i32 n) -> i32 {\n\tn + 1\n}\nfun broken() {\n\tprintln(\n}\n", "n + 1", 0);
		Assert.Contains("i32 n", parameter.Hover);
		Assert.Equal(0, (int)parameter.Definition!["range"]!["start"]!["line"]!);
		Assert.Equal(15, (int)parameter.Definition["range"]!["start"]!["character"]!);

		var field = Lookup("type Counter {\n\ti32 value = 0\n}\nfun broken() {\n\tprintln(\n}\nfun main {\n\tCounter c()\n\tprintln(c.value)\n}\n",
			"c.value", 2);
		Assert.Contains("i32 value", field.Hover);
		Assert.Equal(1, (int)field.Definition!["range"]!["start"]!["line"]!);
		Assert.Equal(5, (int)field.Definition["range"]!["start"]!["character"]!);

		(string? Hover, JsonNode? Definition) Lookup(string source, string marker, int delta)
		{
			var server = Create(out _);
			Notify(server, "textDocument/didOpen", Document(source));
			int offset = source.LastIndexOf(marker, StringComparison.Ordinal) + delta;
			var parameters = new
			{
				textDocument = new { uri = Uri },
				position = Position(new TextMap(source), offset),
			};
			JsonNode? hover = Call(server, 4, "textDocument/hover", parameters);
			JsonNode? definition = Call(server, 5, "textDocument/definition", parameters);
			return ((string?)hover?["contents"]?["value"], definition);
		}
	}

	[Fact]
	public void Inlay_hints_keep_unchanged_calls_after_an_incomplete_expression_edit()
	{
		const string source = "fun show(i32 a, i32 b) { }\nfun main {\n\tshow(1, 2)\n\tvar x = 1\n}\n";
		var server = Create(out var sent);
		Notify(server, "textDocument/didOpen", Document(source));
		Assert.Equal(new[] { "a:", "b:" }, Hints(source));

		string broken = source.Replace("\tvar x = 1", "\tvar x =", StringComparison.Ordinal);
		Notify(server, "textDocument/didChange", new
		{
			textDocument = new { uri = Uri, version = 2 },
			contentChanges = new[] { new { text = broken } },
		});
		var diagnostics = JsonNode.Parse(sent.Last())!["params"]!["diagnostics"]!.AsArray();
		Assert.Contains(diagnostics, item => (int)item!["severity"]! == 1);
		Assert.Equal(new[] { "a:", "b:" }, Hints(broken));

		string[] Hints(string text)
		{
			var map = new TextMap(text);
			var result = Call(server, 8, "textDocument/inlayHint", new
			{
				textDocument = new { uri = Uri },
				range = new { start = Position(map, 0), end = Position(map, text.Length) },
			});
			return [.. result!.AsArray().Select(hint => (string)hint!["label"]!)];
		}
	}

	[Fact]
	public void Probes_on_a_broken_document_do_not_publish_or_mutate_diagnostics()
	{
		const string source = AddSource + "fun main {\n\tadd(1, \n}\n";
		var server = Create(out var sent);
		Notify(server, "textDocument/didOpen", Document(source));
		string published = sent.Single();
		var diagnostics = JsonNode.Parse(published)!["params"]!["diagnostics"]!.AsArray();
		Assert.NotEmpty(diagnostics);
		int lastLine = new TextMap(source).Position(source.Length).Line;
		Assert.All(diagnostics, item =>
		{
			JsonNode range = item!["range"]!;
			int startLine = (int)range["start"]!["line"]!;
			int endLine = (int)range["end"]!["line"]!;
			Assert.InRange(startLine, 0, lastLine);
			Assert.InRange(endLine, startLine, lastLine);
		});

		int offset = source.IndexOf("add(1, ", StringComparison.Ordinal) + 7;
		JsonNode? signature = Call(server, 9, "textDocument/signatureHelp", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), offset),
		});
		Assert.NotNull(signature);
		Assert.Single(sent);
		Assert.Equal(published, sent[0]);

		JsonNode? hover = Call(server, 10, "textDocument/hover", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), source.IndexOf("add(1, ", StringComparison.Ordinal) + 1),
		});
		Assert.Contains("add(i32 left, i32 right) -> i32", (string?)hover?["contents"]?["value"]);
		Assert.Single(sent);
	}
}
