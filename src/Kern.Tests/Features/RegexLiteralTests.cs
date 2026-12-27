using Kern.Binding.Catalog;
using Kern.Binding.Resolution;
using Kern.Compiler.CodeGen;
using Kern.Compiler.Native;
using Kern.Compiler.Semantics;
using Kern.Compiler.Semantics.Binding;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Regex-литералы (spec §3/§12): `x"…"` — шаблон без escape-раскодирования,
/// `fx"…"` — интерполяция + regex; оба сворачиваются в вызов `kern.regex.regex(pattern)`.
/// </summary>
public sealed class RegexLiteralTests
{
	[Fact]
	public void Metadata_literal_becomes_a_regex_value()
	{
		const string source = """
			fun matches() -> bool {
				regex digits = x"\d+"
				digits.is_match("abc 123")
			}

			fun misses() -> bool x"\d+".is_match("abc")
			""";

		Assert.Equal(KValue.Bool(true), Run(source, "matches"));
		Assert.Equal(KValue.Bool(false), Run(source, "misses"));
	}

	[Fact]
	public void Metadata_literal_find_returns_the_match_or_nil()
	{
		const string source = """
			fun found() -> str x"\d+".find("abc 123") ?: "none"
			fun missing() -> str x"\d+".find("abc") ?: "none"
			""";

		Assert.Equal(KValue.Str("123"), Run(source, "found"));
		Assert.Equal(KValue.Str("none"), Run(source, "missing"));
	}

	[Fact]
	public void Interpolated_metadata_literal_uses_the_expression()
	{
		const string source = """
			fun five() -> bool {
				i32 n = 5
				regex anchored = fx"^${n}$"
				anchored.is_match("5")
			}

			fun six() -> bool {
				i32 n = 5
				fx"^${n}$".is_match("6")
			}
			""";

		Assert.Equal(KValue.Bool(true), Run(source, "five"));
		Assert.Equal(KValue.Bool(false), Run(source, "six"));
	}

	[Fact]
	public void Invalid_regex_literal_panics_with_a_russian_message()
	{
		const string source = """
			fun main {
				regex broken = x"["
				println(broken)
			}
			""";

		var module = Compile(source);
		var interpreter = new Interpreter(module.Module, new NativeResolver(Catalog()));
		var exception = Assert.Throws<KernPanic>(() => interpreter.Run("main"));
		Assert.Contains("regex", exception.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void Match_tests_regex_and_binds_first_match_for_guard_and_body()
	{
		const string source = """
			fun classify(str value) -> str match value {
				x"^\d+$" => "digits"
				x"^(?<word>[a-z]+)$"(m) if m.len > 1 => m.group("word")!
				x"a"(m) | x"b"(m) => m.text
				_ => "other"
			}
			""";

		Assert.Equal(KValue.Str("digits"), Run(source, "classify", KValue.Str("123")));
		Assert.Equal(KValue.Str("abc"), Run(source, "classify", KValue.Str("abc")));
		Assert.Equal(KValue.Str("a"), Run(source, "classify", KValue.Str("a")));
		Assert.Equal(KValue.Str("b"), Run(source, "classify", KValue.Str("!b")));
		Assert.Equal(KValue.Str("other"), Run(source, "classify", KValue.Str("!")));
	}

	[Fact]
	public void Regex_pattern_skips_non_string_subjects()
	{
		const string source = """
			fun test(object value) -> bool match value {
				x"." => true
				_ => false
			}
			""";
		Assert.Equal(KValue.Bool(false), Run(source, "test", KValue.I32(5)));
		Assert.Equal(KValue.Bool(true), Run(source, "test", KValue.Str("x")));
	}

	[Theory]
	[InlineData("str", "x\"[\"", "KRN2101")]
	[InlineData("i32", "x\"abc\"", "KRN2112")]
	public void Regex_pattern_reports_errors_before_execution(string type, string pattern, string code)
	{
		var outcome = CompileWithDiagnostics($"fun test({type} value) -> bool match value {{ {pattern} => true; _ => false }}");
		Assert.Contains(outcome.Diagnostics, d => d.IsError && d.Code == code);
	}

	[Fact]
	public void Regex_coverage_respects_guards_and_ignores_result_names()
	{
		const string source = """
			fun test(str value) -> bool match value {
				x"a"(m) if m.start == 0 => true
				x"a" | x"b" => true
				x"a"(other) => other.len > 0
				_ => false
			}
			""";
		var result = CompileWithDiagnostics(source);
		Assert.DoesNotContain(result.Diagnostics, d => d.IsError);
		Assert.Single(result.Diagnostics, d => d.Code == "KRN2111");
	}

	[Fact]
	public void Regex_pattern_in_is_exposes_match_to_short_circuit_condition()
	{
		const string source = """
			fun test(str? value) -> bool value is x"^a+"(m) && m.len == 2
			""";
		Assert.Equal(KValue.Bool(false), Run(source, "test", KValue.Nil));
		Assert.Equal(KValue.Bool(true), Run(source, "test", KValue.Str("aa!")));
	}

	private static NativeCatalog Catalog() =>
		NativeCatalog.Scan(typeof(Kern.Runtime.Core.CoreModule).Assembly);

	private static KValue Run(string source, string function, params KValue[] arguments) =>
		new Interpreter(Compile(source).Module, new NativeResolver(Catalog())).Run(function, arguments);

	private static CodegenResult Compile(string source)
	{
		var outcome = CompileWithDiagnostics(source);
		Assert.DoesNotContain(outcome.Diagnostics, diagnostic => diagnostic.IsError);
		Assert.NotNull(outcome.Module);
		return outcome.Module!;
	}

	private sealed record Outcome(CodegenResult? Module, IReadOnlyList<Diagnostic> Diagnostics);

	/// <summary>Полный конвейер одного файла с сохранением диагностик.</summary>
	private static Outcome CompileWithDiagnostics(string source)
	{
		var diagnostics = new List<Diagnostic>();
		var parsed = Parser.Parse(source);
		diagnostics.AddRange(parsed.Diagnostics);
		if (HasErrors(diagnostics))
			return new Outcome(null, diagnostics);

		var (table, tableDiagnostics) = SymbolTable.Collect(parsed.Tree);
		diagnostics.AddRange(tableDiagnostics);
		var (module, collectorDiagnostics) = DeclarationCollector.Collect(parsed.Tree, table, "main");
		diagnostics.AddRange(collectorDiagnostics);

		var catalog = Catalog();
		ModuleSymbol imported = NativeSymbolBuilder.Import(module, catalog, out var importProblems);
		Assert.Empty(importProblems);

		var bound = new Binder(imported, table).Bind();
		diagnostics.AddRange(bound.Diagnostics);
		if (HasErrors(diagnostics))
			return new Outcome(null, diagnostics);

		var generated = new CodeGenerator().Generate(bound);
		diagnostics.AddRange(generated.Diagnostics);
		return HasErrors(diagnostics)
			? new Outcome(null, diagnostics)
			: new Outcome(generated, diagnostics);
	}

	private static bool HasErrors(IReadOnlyList<Diagnostic> diagnostics) =>
		diagnostics.Any(diagnostic => diagnostic.IsError);
}
