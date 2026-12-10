using System.Text.Json;
using System.Text.Json.Nodes;
using Kern.Cli.Commands;
using Kern.Lsp;
using Kern.Lsp.Protocol;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// LSP MVP (spec §"Инструменты"): JSON-RPC методы, диагностика открытого документа,
/// completion/hover/definition/formatting/documentSymbol.
/// </summary>
public sealed partial class LspTests
{
	private const string Uri = "file:///tmp/lsp_test.kern";

	[Fact]
	public void Default_cli_lsp_resolves_nested_project_dependencies_without_executing_build_scripts()
	{
		string root = Directory.CreateTempSubdirectory("kern-lsp-nested-").FullName;
		try
		{
			var sent = new List<string>();
			var server = new LspServer(sent.Add, analysisFactory: () => LspProjectAnalysis.Create(executeProjectCode: false));
			Call(server, 1, "initialize", new { rootUri = new Uri(root).AbsoluteUri });
			foreach (string name in new[] { "one", "two" })
			{
				string project = Path.Combine(root, name);
				Directory.CreateDirectory(Path.Combine(project, "app", "src"));
				Directory.CreateDirectory(Path.Combine(project, "core", "src"));
				File.WriteAllText(Path.Combine(project, "build.kern"), """
					fun build(workspace w) {
						panic("Сценарий сборки запущен")
						w.target("core", fun(target t) { t.kind = "lib" })
						w.target("app", fun(target t) { t.deps = ["core"] })
					}
					""");
				File.WriteAllText(Path.Combine(project, "core", "src", "util.kern"), "pub fun util_value() -> i32 { 42 }");
				string path = Path.Combine(project, "app", "src", "main.kern");
				string text = "use util[util_value]\nfun main { println(util_value()) }";
				File.WriteAllText(path, text);
				Notify(server, "textDocument/didOpen", new { textDocument = new { uri = new Uri(path).AbsoluteUri, text } });
			}
			Assert.Equal(3, sent.Count);
			Assert.All(sent, report => Assert.DoesNotContain(
				JsonNode.Parse(report)!["params"]!["diagnostics"]!.AsArray(), item => (int)item!["severity"]! == 1));
		}
		finally
		{
			Directory.Delete(root, recursive: true);
		}
	}

	[Fact]
	public void Workspace_folders_keep_same_named_modules_separate()
	{
		const string first = "file:///tmp/kern-one/main.kern";
		const string second = "file:///tmp/kern-two/main.kern";
		var server = Create(out var sent);
		var initialized = Call(server, 1, "initialize", new { workspaceFolders = new[]
		{
			new { uri = "file:///tmp/kern-one", name = "one" },
			new { uri = "file:///tmp/kern-two", name = "two" },
		} });
		Assert.True((bool)initialized!["capabilities"]!["workspace"]!["workspaceFolders"]!["supported"]!);
		Notify(server, "textDocument/didOpen", new { textDocument = new { uri = first, text = "fun first_only() { }" } });
		Notify(server, "textDocument/didOpen", new { textDocument = new { uri = second, text = "fun second_only() { }" } });
		var result = Call(server, 2, "textDocument/completion", new { textDocument = new { uri = first } });
		Assert.Contains(result!["items"]!.AsArray(), item => (string?)item!["label"] == "first_only");
		Assert.DoesNotContain(result["items"]!.AsArray(), item => (string?)item!["label"] == "second_only");
		Assert.All(sent.Select(line => JsonNode.Parse(line)!), item =>
			Assert.Empty(item["params"]!["diagnostics"]!.AsArray()));
	}

	[Fact]
	public void Project_analysis_resolves_target_dependencies_macros_and_source_positions()
	{
		string root = Directory.CreateTempSubdirectory("kern-lsp-target-").FullName;
		try
		{
			Directory.CreateDirectory(Path.Combine(root, "app"));
			Directory.CreateDirectory(Path.Combine(root, "library"));
			File.WriteAllText(Path.Combine(root, "build.kern"), """
				fun build(workspace w) {
					w.target("library", fun(target t) { t.kind = "lib"; t.src = ["library"] })
					w.target("app", fun(target t) { t.src = ["app"]; t.deps = ["library"] })
				}
				""");
			string util = Path.Combine(root, "library", "util.kern");
			File.WriteAllText(util, "pub fun answer() -> i32 { 42 }");
			File.WriteAllText(Path.Combine(root, "app", "macros.kern"), """
				use kern.macro[macro_ctx]
				#[macro("expr")]
				fun number(macro_ctx m) -> str { "1234" }
				""");
			string main = Path.Combine(root, "app", "main.kern");
			const string source = """
				use util[answer]
				fun main {
					var n = number!()
					println(answer() + n)
				}
				""";
			File.WriteAllText(main, source);
			string uri = new Uri(main).AbsoluteUri;
			var sent = new List<string>();
			var server = new LspServer(sent.Add, analysisFactory: LspProjectAnalysis.Create);
			Call(server, 1, "initialize", new { rootUri = new Uri(root).AbsoluteUri });
			Notify(server, "textDocument/didOpen", new { textDocument = new { uri, text = source } });
			var diagnostics = JsonNode.Parse(sent.Last())!["params"]!["diagnostics"]!.AsArray();
			Assert.DoesNotContain(diagnostics, item => (int)item!["severity"]! == 1);
			int offset = source.LastIndexOf("answer", StringComparison.Ordinal);
			var location = Call(server, 2, "textDocument/definition",
				new { textDocument = new { uri }, position = Position(new TextMap(source), offset) });
			Assert.Equal(new Uri(util).AbsoluteUri, (string?)location?["uri"]);
		}
		finally
		{
			Directory.Delete(root, recursive: true);
		}
	}

	[Fact]
	public void Initialize_reports_capabilities()
	{
		var server = Create(out _);
		JsonNode? result = Call(server, 1, "initialize", new { rootUri = (string?)null });
		Assert.NotNull(result);
		Assert.True(result!["capabilities"]!["completionProvider"] is not null);
		Assert.True((bool)result["capabilities"]!["hoverProvider"]!);
		Assert.Equal("kern-lsp", (string)result["serverInfo"]!["name"]!);
	}

	[Fact]
	public void Document_symbols_list_functions_types_and_units()
	{
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(
			"fun foo() -> i32 { 1 }\n\ntype Point {\n\ti32 x\n}\n\nunit Red\n"));

		JsonNode? result = Call(server, 2, "textDocument/documentSymbol", DocumentId());
		var names = result!.AsArray().Select(item => (string)item!["name"]!).ToList();
		Assert.Contains("foo", names);
		Assert.Contains("Point", names);
		Assert.Contains("Red", names);
	}

	[Fact]
	public void Diagnostics_resolve_embedded_std_and_dotnet_imports()
	{
		var server = Create(out List<string> sent);
		Notify(server, "textDocument/didOpen", Document("""
			use kern.csv[csv_parse]
			use dotnet.System.Text[StringBuilder]
			fun main {
				var rows = csv_parse("x")
				var builder = StringBuilder()
				println(builder.Length)
			}
			"""));
		var report = JsonNode.Parse(sent.Last())!;
		Assert.DoesNotContain(report["params"]!["diagnostics"]!.AsArray(), item => (int)item!["severity"]! == 1);
	}

	[Fact]
	public void DidOpen_publishes_diagnostics_for_a_broken_document()
	{
		var server = Create(out List<string> sent);
		Notify(server, "textDocument/didOpen", Document("fun bad() -> i32 {\n\t\"text\"\n}\n"));

		JsonNode notification = JsonNode.Parse(sent.Last())!;
		Assert.Equal("textDocument/publishDiagnostics", (string)notification["method"]!);
		JsonArray diagnostics = notification["params"]!["diagnostics"]!.AsArray();
		Assert.NotEmpty(diagnostics);
		Assert.Equal("kern", (string)diagnostics[0]!["source"]!);
	}

	[Fact]
	public void Match_quick_fix_inserts_missing_arms()
	{
		const string source = "fun choose(bool b) -> i32 {\n\tmatch b {\n\t\ttrue => 1\n\t}\n}\n";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		var position = new { line = 1, character = 2 };

		JsonNode? result = Call(server, 11, "textDocument/codeAction", new
		{
			textDocument = new { uri = Uri },
			range = new { start = position, end = position },
			context = new { diagnostics = Array.Empty<object>() },
		});

		var action = Assert.Single(result!.AsArray());
		var edit = Assert.Single(action!["edit"]!["changes"]![Uri]!.AsArray());
		Assert.Equal(3, (int)edit!["range"]!["start"]!["line"]!);
		Assert.StartsWith("\t\tfalse => ", (string)edit["newText"]!);
	}

	[Fact]
	public void Definition_finds_a_function_declaration()
	{
		const string source = "fun foo() -> i32 { 1 }\n\nfun main {\n\tfoo()\n}\n";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		var map = new TextMap(source);
		int offset = source.LastIndexOf("foo()", StringComparison.Ordinal);

		JsonNode? result = Call(server, 3, "textDocument/definition", new
		{
			textDocument = new { uri = Uri },
			position = Position(map, offset),
		});

		Assert.NotNull(result);
		Assert.Equal(Uri, (string)result!["uri"]!);
		Assert.Equal(0, (int)result["range"]!["start"]!["line"]!);
	}

	[Fact]
	public void Completion_contains_keywords_and_identifiers()
	{
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document("fun alpha() -> i32 { 1 }\nfun main { alpha() }\n"));
		JsonNode? result = Call(server, 4, "textDocument/completion", DocumentId());
		var labels = result!["items"]!.AsArray().Select(item => (string)item!["label"]!).ToList();
		Assert.Contains("fun", labels);
		Assert.Contains("alpha", labels);
	}

	[Fact]
	public void Completion_after_primitive_dot_lists_universal_members()
	{
		const string source = "fun main {\n\ti32 n = 1\n\tn.to_str()\n}\n";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		int offset = source.IndexOf("n.to_str", StringComparison.Ordinal) + 2;
		JsonNode? result = Call(server, 9, "textDocument/completion", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), offset),
		});
		var labels = result!["items"]!.AsArray().Select(item => (string)item!["label"]!).ToList();
		Assert.Contains("to_str", labels);
		Assert.Contains("to_debug", labels);
	}

	[Theory]
	[InlineData("label")]
	[InlineData("")]
	public void Completion_resolves_method_result_then_field_even_at_unfinished_dot(string suffix)
	{
		string source = "unit Settings(str label)\nunit Product(Settings settings)\n" +
			"type Factory { fun create() -> Product { Product(Settings(\"ok\")) } }\n" +
			"fun main { Factory factory()\nfactory.create().settings." + suffix + " }";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		int offset = source.LastIndexOf('.') + 1;
		var parameters = new { textDocument = new { uri = Uri }, position = Position(new TextMap(source), offset) };
		JsonNode? completion = Call(server, 11, "textDocument/completion", parameters);
		var labels = completion!["items"]!.AsArray().Select(item => (string)item!["label"]!).ToList();
		Assert.Contains("label", labels);
		Assert.DoesNotContain("create", labels);
		if (suffix.Length == 0)
			return;

		JsonNode? hover = Call(server, 12, "textDocument/hover", parameters);
		Assert.Contains("str label", (string)hover!["contents"]!["value"]!);
		JsonNode? definition = Call(server, 13, "textDocument/definition", parameters);
		Assert.Equal(0, (int)definition!["range"]!["start"]!["line"]!);
	}

	[Fact]
	public void Definition_finds_a_member_in_the_same_type()
	{
		const string source = """
			type Counter {
				i32 value = 0
				fun bump() -> i32 {
					value += 1
					value
				}
			}

			fun main {
				Counter c()
				c.bump()
			}
			""";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		int offset = source.IndexOf("c.bump", StringComparison.Ordinal) + 2;
		JsonNode? result = Call(server, 10, "textDocument/definition", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), offset),
		});
		Assert.NotNull(result);
		int expectedLine = source[..source.IndexOf("fun bump", StringComparison.Ordinal)].Count(symbol => symbol == '\n');
		Assert.Equal(expectedLine, (int)result!["range"]!["start"]!["line"]!);
	}

	[Fact]
	public void Definition_finds_a_function_in_an_imported_file()
	{
		string directory = Path.Combine(Path.GetTempPath(), $"kern-lsp-def-{Guid.NewGuid():N}");
		Directory.CreateDirectory(Path.Combine(directory, "src"));
		string library = Path.Combine(directory, "src", "lib.kern");
		string main = Path.Combine(directory, "src", "main.kern");
		File.WriteAllText(library, "pub fun value() -> i32 7\n");
		File.WriteAllText(main, "use lib[value]\nfun main { value() }\n");
		string uri = new Uri(main).AbsoluteUri;
		try
		{
			var server = Create(out _);
			Call(server, 1, "initialize", new
			{
				rootUri = new Uri(directory).AbsoluteUri,
				capabilities = new { },
			});
			Notify(server, "textDocument/didOpen", new
			{
				textDocument = new { uri, languageId = "kern", version = 1, text = File.ReadAllText(main) },
			});
			int offset = File.ReadAllText(main).IndexOf("value()", StringComparison.Ordinal);
			JsonNode? result = Call(server, 11, "textDocument/definition", new
			{
				textDocument = new { uri },
				position = Position(new TextMap(File.ReadAllText(main)), offset),
			});
			Assert.NotNull(result);
			Assert.Equal(new Uri(library).AbsoluteUri, (string)result!["uri"]!);
			Assert.Equal(0, (int)result["range"]!["start"]!["line"]!);
		}
		finally
		{
			Directory.Delete(directory, recursive: true);
		}
	}

	[Fact]
	public void Build_script_sees_workspace_and_target_types()
	{
		string directory = Path.Combine(Path.GetTempPath(), $"kern-lsp-build-{Guid.NewGuid():N}");
		Directory.CreateDirectory(Path.Combine(directory, "src"));
		string build = Path.Combine(directory, "build.kern");
		File.WriteAllText(build, """
			use kern.build[workspace, target]

			fun build(workspace w) {
				w.name = "demo"
				w.target("app", fun (target t) {
					t.kind = "app"
				})
			}
			""");
		File.WriteAllText(Path.Combine(directory, "src", "main.kern"), "fun main { }\n");
		string uri = new Uri(build).AbsoluteUri;
		try
		{
			var sent = new List<string>();
			var server = new LspServer(sent.Add);
			Call(server, 1, "initialize", new
			{
				rootUri = new Uri(directory).AbsoluteUri,
				capabilities = new { },
			});
			Notify(server, "textDocument/didOpen", new
			{
				textDocument = new { uri, languageId = "kern", version = 1, text = File.ReadAllText(build) },
			});
			var diagnostic = sent
				.Select(message => JsonNode.Parse(message)!)
				.Last(node => (string?)node["method"] == "textDocument/publishDiagnostics");
			Assert.Empty(diagnostic["params"]!["diagnostics"]!.AsArray());
		}
		finally
		{
			Directory.Delete(directory, recursive: true);
		}
	}
	[Fact]
	public void Completion_after_dot_lists_members()
	{
		const string source = """
			type Counter {
				i32 value = 0
				fun bump() -> i32 {
					value += 1
					value
				}
			}

			fun main {
				Counter c()
				c.bump()
			}
			""";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		int offset = source.IndexOf("c.bump", StringComparison.Ordinal) + 2;
		JsonNode? result = Call(server, 7, "textDocument/completion", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), offset),
		});
		var labels = result!["items"]!.AsArray().Select(item => (string)item!["label"]!).ToList();
		Assert.Contains("bump", labels);
		Assert.Contains("value", labels);
	}

	[Fact]
	public void Signature_help_shows_parameters()
	{
		const string source = "fun add(i32 a, str b) -> i32 { a }\nfun main { add(1, \"x\") }\n";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		int offset = source.LastIndexOf("add(", StringComparison.Ordinal) + 4;
		JsonNode? result = Call(server, 8, "textDocument/signatureHelp", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), offset),
		});
		Assert.NotNull(result);
		string label = (string)result!["signatures"]![0]!["label"]!;
		Assert.Equal("add(i32 a, str b) -> i32", label);
		Assert.Equal("i32 a", (string?)result["signatures"]![0]!["parameters"]![0]!["label"]);
	}

	[Fact]
	public void Signature_help_shows_names_before_the_call_is_complete()
	{
		const string source = "fun add(i32 left, i32 right) -> i32 { left + right }\nfun main { add( }";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		int offset = source.LastIndexOf('(') + 1;
		var result = Call(server, 8, "textDocument/signatureHelp", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), offset),
		});
		Assert.Equal("i32 left", (string?)result?["signatures"]?[0]?["parameters"]?[0]?["label"]);
	}

	[Theory]
	[InlineData(")", 0)]
	[InlineData("", 0)]
	[InlineData("5", 0)]
	[InlineData("suffix: \"!\", count: 5)", 0)]
	[InlineData("count: 5, suffix: \"!\")", 1)]
	public void Signature_help_for_method_filters_receiver_and_tracks_active_parameter(string arguments, int active)
	{
		string source = """
			type printer {
				fun write(i32 count, str suffix) { }
				fun write(str text) { }
			}
			type console_sink {
				fun write(bool flush) { }
			}
			fun main {
				printer p()
			""" + "\np.write(" + arguments + "\n}";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		int offset = source.LastIndexOf("\n}", StringComparison.Ordinal);
		if (arguments.EndsWith(')'))
			offset--;
		var result = Call(server, 8, "textDocument/signatureHelp", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), offset),
		});
		var signatures = Assert.IsType<JsonArray>(result?["signatures"]);
		Assert.Equal(2, signatures.Count);
		Assert.Equal("write(i32 count, str suffix)", (string?)signatures[0]?["label"]);
		Assert.Equal(active, (int)result!["activeParameter"]!);
		Assert.DoesNotContain(signatures, signature => ((string?)signature?["label"])?.Contains("flush") == true);
	}

	[Fact]
	public void Inlay_hints_use_the_selected_method_and_omit_named_arguments()
	{
		const string source = """
			type printer {
				fun write(i32 count, str suffix) { }
				fun write(str text, str suffix) { }
			}
			fun main {
				printer p()
				p.write(42, "a")
				p.write("hi", suffix: "!")
				i32 count = 7
				p.write(count, "b")
			}
			""";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		var map = new TextMap(source);
		var result = Call(server, 8, "textDocument/inlayHint", new
		{
			textDocument = new { uri = Uri },
			range = new { start = Position(map, 0), end = Position(map, source.Length) },
		});
		var hints = result!.AsArray();
		Assert.Equal(new[] { "count:", "suffix:", "text:", "suffix:" },
			hints.Select(hint => (string?)hint!["label"]));
		Assert.Equal(6, (int)hints[0]!["position"]!["line"]!);
		Assert.Equal(9, (int)hints[0]!["position"]!["character"]!);
	}

	[Fact]
	public void Inlay_hints_survive_parse_errors_and_move_with_unchanged_calls()
	{
		const string other = "file:///tmp/other_hint_file.kern";
		const string source = "fun show(i32 value) { }\nfun main {\n\tshow(1)\n\tshow(2)\n\tshow(3)\n}\n";
		var server = Create(out var sent);
		Notify(server, "textDocument/didOpen", Document(source));
		Assert.Equal(new[] { ("value:", 2), ("value:", 3), ("value:", 4) }, Hints(source));

		Notify(server, "textDocument/didOpen", new { textDocument = new { uri = other, text = "fun unfinished(" } });
		Assert.Equal(new[] { ("value:", 2), ("value:", 3), ("value:", 4) }, Hints(source));
		Notify(server, "textDocument/didClose", new { textDocument = new { uri = other } });

		string broken = source.Replace("\tshow(2)", "\n\tshow(", StringComparison.Ordinal);
		Change(broken);
		var diagnostics = JsonNode.Parse(sent.Last())!["params"]!["diagnostics"]!.AsArray();
		Assert.Contains(diagnostics, item => (int)item!["severity"]! == 1);
		Assert.Equal(new[] { ("value:", 2), ("value:", 5) }, Hints(broken));

		string repaired = source.Replace("i32 value", "i32 number", StringComparison.Ordinal);
		Change(repaired);
		Assert.Equal(new[] { ("number:", 2), ("number:", 3), ("number:", 4) }, Hints(repaired));

		void Change(string text) => Notify(server, "textDocument/didChange", new
		{
			textDocument = new { uri = Uri },
			contentChanges = new[] { new { text } },
		});

		(string Label, int Line)[] Hints(string text)
		{
			var map = new TextMap(text);
			var result = Call(server, 8, "textDocument/inlayHint", new
			{
				textDocument = new { uri = Uri },
				range = new { start = Position(map, 0), end = Position(map, text.Length) },
			});
			return [.. result!.AsArray().Select(hint => ((string)hint!["label"]!, (int)hint["position"]!["line"]!))];
		}
	}

	[Fact]
	public void Imports_from_unopened_project_files_are_resolved()
	{
		string directory = Path.Combine(Path.GetTempPath(), $"kern-lsp-{Guid.NewGuid():N}");
		Directory.CreateDirectory(Path.Combine(directory, "src"));
		string main = Path.Combine(directory, "src", "main.kern");
		File.WriteAllText(Path.Combine(directory, "src", "lib.kern"), "pub fun value() -> i32 7\n");
		File.WriteAllText(main, "use lib[value]\nfun main { println(value()) }\n");
		string uri = new Uri(main).AbsoluteUri;
		try
		{
			var sent = new List<string>();
			var server = new LspServer(sent.Add);
			Call(server, 1, "initialize", new
			{
				rootUri = new Uri(directory).AbsoluteUri,
				capabilities = new { },
			});
			Notify(server, "textDocument/didOpen", new
			{
				textDocument = new { uri, languageId = "kern", version = 1, text = File.ReadAllText(main) },
			});
			var diagnostic = sent
				.Select(message => JsonNode.Parse(message)!)
				.Last(node => (string?)node["method"] == "textDocument/publishDiagnostics");
			Assert.Empty(diagnostic["params"]!["diagnostics"]!.AsArray());
		}
		finally
		{
			Directory.Delete(directory, recursive: true);
		}
	}

	[Fact]
	public void Hover_returns_a_kern_code_block()
	{
		const string source = "fun foo() -> i32 { 1 }\n";
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document(source));
		JsonNode? result = Call(server, 5, "textDocument/hover", new
		{
			textDocument = new { uri = Uri },
			position = Position(new TextMap(source), 4),
		});
		Assert.NotNull(result);
		Assert.Contains("```kern", (string)result!["contents"]!["value"]!);
	}

	[Fact]
	public void Formatting_returns_a_full_document_edit()
	{
		var server = Create(out _);
		Notify(server, "textDocument/didOpen", Document("fun main {\n  println(\"x\")   \n}\n"));
		JsonNode? result = Call(server, 6, "textDocument/formatting", DocumentId());
		JsonArray edits = Assert.IsType<JsonArray>(result);
		Assert.Single(edits);
		Assert.Contains("println", (string)edits[0]!["newText"]!);
	}

	[Fact]
	public void Semantic_tokens_use_the_advertised_legend_and_utf16_deltas()
	{
		var server = Create(out _);
		JsonNode? info = Call(server, 1, "initialize", new { });
		var types = info!["capabilities"]!["semanticTokensProvider"]!["legend"]!["tokenTypes"]!.AsArray();
		Notify(server, "textDocument/didOpen", Document("// 😀\r\nfun main { println(\"😀\") }"));
		var data = Call(server, 2, "textDocument/semanticTokens/full", DocumentId())!["data"]!.AsArray();
		int[] numbers = [.. data.Select(value => (int)value!)];
		Assert.Equal(20, numbers.Length);
		Assert.Equal(new[] { 1, 0, 3 }, numbers[..3]);
		Assert.Equal("keyword", (string?)types[numbers[3]]);
		Assert.Equal("function", (string?)types[numbers[8]]);
		Assert.Equal(4, numbers[17]);
		Assert.Equal("string", (string?)types[numbers[18]]);
	}

	private static LspServer Create(out List<string> sent)
	{
		var messages = new List<string>();
		sent = messages;
		return new LspServer(messages.Add);
	}

	private static object Document(string text) => new
	{
		textDocument = new { uri = Uri, languageId = "kern", version = 1, text },
	};

	private static object DocumentId() => new { textDocument = new { uri = Uri } };

	private static object Position(TextMap map, int offset)
	{
		var (line, character) = map.Position(offset);
		return new { line, character };
	}

	private static JsonNode? Call(LspServer server, int id, string method, object parameters)
	{
		string message = JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = parameters });
		string? response = server.Handle(message);
		Assert.NotNull(response);
		JsonNode root = JsonNode.Parse(response!)!;
		Assert.Null(root["error"]);
		return root["result"];
	}

	private static void Notify(LspServer server, string method, object parameters)
	{
		string message = JsonSerializer.Serialize(new { jsonrpc = "2.0", method, @params = parameters });
		Assert.Null(server.Handle(message));
	}
}
