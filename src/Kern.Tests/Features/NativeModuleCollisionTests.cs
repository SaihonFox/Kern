using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Compiler.CodeGen;
using Kern.Compiler.Compilation;
using Kern.Std;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Коллизии одноимённых нативных функций из разных модулей <c>kern.*</c> (spec §5):
/// квалифицированное обращение, явный импорт, выбор по применимости и запуск сохранённого
/// <c>.kbc</c>.
/// </summary>
public sealed class NativeModuleCollisionTests
{
	[Fact]
	public void Qualified_short_and_full_native_module_calls_resolve()
	{
		const string source = """
			fun short() -> i32 {
				match json.parse("{\"a\": 1}") {
					Ok(_) => 1
					Err(_) => 0
				}
			}
			fun full() -> i32 {
				match kern.json.parse("{\"a\": 1}") {
					Ok(_) => 1
					Err(_) => 0
				}
			}
			""";

		Assert.Equal(KValue.I32(1), StdPipeline.Run(source, "short"));
		Assert.Equal(KValue.I32(1), StdPipeline.Run(source, "full"));
	}

	[Fact]
	public void Unqualified_collision_reports_modules_and_explicit_import_resolves()
	{
		const string ambiguous = """
			fun parsed() -> i32 {
				match parse("{\"a\": 1}") {
					Ok(_) => 1
					Err(_) => 0
				}
			}
			""";
		Assert.Null(StdPipeline.CompileOrNull(ambiguous, out var diagnostics));
		var ambiguity = Assert.Single(diagnostics, diagnostic => diagnostic.Code == "KRN1402");
		Assert.Contains("kern.json.parse(str)", ambiguity.Message);
		Assert.Contains("kern.yaml.parse(str)", ambiguity.Message);

		Assert.Equal(KValue.I32(0), StdPipeline.Run("""
			use kern.json[parse]
			fun parsed() -> i32 {
				match parse("a: 1") {
					Ok(_) => 1
					Err(_) => 0
				}
			}
			""", "parsed"));
		Assert.Equal(KValue.I32(1), StdPipeline.Run("""
			use kern.yaml[parse]
			fun parsed() -> i32 {
				match parse("a: 1") {
					Ok(_) => 1
					Err(_) => 0
				}
			}
			""", "parsed"));
		Assert.Equal(KValue.I32(1), StdPipeline.Run("""
			use kern.json.*
			fun parsed() -> i32 {
				match parse("{\"a\": 1}") {
					Ok(_) => 1
					Err(_) => 0
				}
			}
			""", "parsed"));
	}

	[Fact]
	public void Two_explicit_native_imports_are_ambiguous()
	{
		const string source = """
			use kern.json[parse]
			use kern.yaml[parse]
			fun parsed() -> i32 {
				match parse("{}") {
					Ok(_) => 1
					Err(_) => 0
				}
			}
			""";

		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		var ambiguity = Assert.Single(diagnostics, diagnostic => diagnostic.Code == "KRN1402");
		Assert.Contains("kern.json.parse(str)", ambiguity.Message);
		Assert.Contains("kern.yaml.parse(str)", ambiguity.Message);
	}

	[Fact]
	public void Unique_applicable_native_provider_wins_without_import()
	{
		const string source = """
			fun line_count() -> i32 lines("a\nb").len
			fun random_hex_len() -> i32 hex(1).len
			fun normalized() -> str normalize("a/../b")
			""";

		Assert.Equal(KValue.I32(2), StdPipeline.Run(source, "line_count"));
		Assert.Equal(KValue.I32(2), StdPipeline.Run(source, "random_hex_len"));
		Assert.Equal(KValue.Str("b"), StdPipeline.Run(source, "normalized"));
	}

	[Fact]
	public void Local_variable_and_user_type_shadow_native_module_name()
	{
		Assert.Equal(KValue.Str("12"), StdPipeline.Run("""
			fun value() -> str {
				var json = 12
				json.to_str()
			}
			""", "value"));

		Assert.Null(StdPipeline.CompileOrNull("""
			type json(i32 value) {
				fun get() -> i32 $value
			}
			fun value() -> str json.parse("{}")
			""", out var diagnostics));
		Assert.Contains(diagnostics, diagnostic =>
			diagnostic.Code == "KRN2103" &&
			diagnostic.Message.Contains("типа 'json'", StringComparison.Ordinal));
	}

	[Fact]
	public void Unknown_native_module_member_reports_KRN2103()
	{
		Assert.Null(StdPipeline.CompileOrNull("fun value() -> i32 json.missing(\"{}\")", out var diagnostics));
		Assert.Contains(diagnostics, diagnostic =>
			diagnostic.Code == "KRN2103" &&
			diagnostic.Message.Contains("Модуль 'json' не экспортирует функцию 'missing'", StringComparison.Ordinal));
	}

	[Fact]
	public void Source_module_alias_and_qualified_call_still_work()
	{
		var files = StdSources.Include([("app.kern", """
			use kern.csv[csv_parse]

			fun by_alias() -> i32 {
				match csv_parse("a,b\n1,2\n") {
					Ok(rows) => rows.len
					Err(_) => -1
				}
			}

			fun by_module() -> i32 {
				match csv.parse("a,b\n1,2\n") {
					Ok(rows) => rows.len
					Err(_) => -1
				}
			}
			""")]);
		var project = ProjectCompiler.Compile(
			[.. files.Select(file => new ProjectSourceFile(file.Path, file.Text))],
			"app",
			StdPipeline.Catalog());

		Assert.Equal(KValue.I32(2), RunProject(project, "by_alias"));
		Assert.Equal(KValue.I32(2), RunProject(project, "by_module"));
	}

	[Fact]
	public void Saved_kbc_keeps_resolved_native_keys_for_colliding_calls()
	{
		var project = ProjectCompiler.Compile(
			[
				new ProjectSourceFile("main.kern", """
					use kern.json[parse]

					fun probe() -> i32 {
						match parse("{\"a\": 1}") {
							Ok(_) => lines("a\nb").len + hex(1).len
							Err(_) => -1
						}
					}
					"""),
			],
			"app",
			StdPipeline.Catalog());
		Assert.True(project.Success, string.Join(
			Environment.NewLine,
			project.Diagnostics.Select(item => $"{item.Path}: {item.Diagnostic.Code} {item.Diagnostic.Message}")));

		var generated = new CodeGenerator().Generate(project.Module!, project.Bundle);
		Assert.DoesNotContain(generated.Diagnostics, diagnostic => diagnostic.IsError);
		KbcModule restored = KbcReader.Read(KbcWriter.Write(generated.Module));
		var value = new Interpreter(restored, new NativeResolver(StdPipeline.Catalog())).Run("probe");
		Assert.Equal(KValue.I32(4), value);
	}

	[Fact]
	public void To_str_defaults_to_core_and_follows_explicit_import()
	{
		Assert.Equal(KValue.Str("""{"a": 1}"""), StdPipeline.Run("""
			fun text() -> str to_str(<str: i32>["a": 1])
			""", "text"));
		Assert.Equal(KValue.Str("""{"a":1}"""), StdPipeline.Run("""
			use kern.json[to_str]
			fun text() -> str to_str(<str: i32>["a": 1])
			""", "text"));
	}

	[Fact]
	public void Implicit_member_field_shadows_native_module()
	{
		const string source = """
			unit logger(list<str> log) {
				fun add(str message) { log.add(message) }
			}

			fun value() -> str {
				var item = logger(<str>[])
				item.add("x")
				item.log.join(",")
			}
			""";

		Assert.Equal(KValue.Str("x"), StdPipeline.Run(source, "value"));
	}

	[Fact]
	public void Native_type_short_name_does_not_shadow_its_module()
	{
		Assert.Equal(KValue.Str(@"a\+b"), StdPipeline.Run("""
			fun value() -> str regex.escape("a+b")
			""", "value"));
	}

	private static KValue RunProject(ProjectCompileResult project, string function)
	{
		var problems = string.Join(
			Environment.NewLine,
			project.Diagnostics.Select(item => $"{item.Path}: {item.Diagnostic.Code} {item.Diagnostic.Message}"));
		Assert.True(project.Success, problems);
		var generated = new CodeGenerator().Generate(project.Module!, project.Bundle);
		Assert.DoesNotContain(generated.Diagnostics, diagnostic => diagnostic.IsError);
		return new Interpreter(generated.Module, new NativeResolver(StdPipeline.Catalog())).Run(function, []);
	}
}
