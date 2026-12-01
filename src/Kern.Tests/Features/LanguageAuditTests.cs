using Kern.Compiler.Syntax;
using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class LanguageAuditTests
{
	[Fact]
	public void Applicable_module_function_wins_over_a_native_exact_match()
	{
		const string source = """
			fun get(str? value) -> i32? value?.len
			fun test -> i32? get("abc")
			""";

		Assert.Equal(KValue.I32(3), StdPipeline.Run(source, "test"));
	}

	[Fact]
	public void Native_function_remains_available_when_qualified_or_when_no_module_overload_applies()
	{
		const string source = """
			use kern.env[get]
			fun get(i32 value) -> i32 value
			fun fallback -> str? get("KERN_TEST_GET")
			fun qualified -> str? env.get("KERN_TEST_GET")
			""";

		Assert.Equal(StdPipeline.Run(source, "qualified"), StdPipeline.Run(source, "fallback"));
	}

	[Fact]
	public void Module_function_ambiguity_does_not_fall_back_to_native()
	{
		const string source = """
			fun get(str? value, i32 option = 0) -> i32 option
			fun get(str? value, bool option = false) -> i32 1
			fun test { get("abc") }
			""";

		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Contains(diagnostics, diagnostic => diagnostic.Code == "KRN1402");
	}

	[Fact]
	public void Missing_return_annotation_means_void_for_functions_and_lambdas()
	{
		const string source = """
			fun no_value 5
			fun with_value -> i32 5
			fun make_proc -> fun -> void fun 5
			fun make_typed_proc -> fun -> void fun -> void 5
			fun lambda_value {
				var run = make_proc()
				run()
			}
			fun lambda_number -> i32 {
				var run = fun -> i32 5
				run()
			}
			fun typed_lambda_value {
				var run = make_typed_proc()
				run()
			}
			""";

		Assert.Equal(ValueKind.Void, StdPipeline.Run(source, "no_value").Kind);
		Assert.Equal(KValue.I32(5), StdPipeline.Run(source, "with_value"));
		Assert.Equal(ValueKind.Void, StdPipeline.Run(source, "lambda_value").Kind);
		Assert.Equal(ValueKind.Void, StdPipeline.Run(source, "typed_lambda_value").Kind);
		Assert.Equal(KValue.I32(5), StdPipeline.Run(source, "lambda_number"));
	}

	[Fact]
	public void Zero_byte_and_binary_literals_are_distinct()
	{
		const string source = """
			fun zero -> u8 0b
			fun binary -> i32 0b101
			""";

		Assert.Equal(KValue.U8(0), StdPipeline.Run(source, "zero"));
		Assert.Equal(KValue.I32(5), StdPipeline.Run(source, "binary"));
		string[] malformedLiterals = ["0b2", "0b_", "0bfoo", "0B"];
		foreach (string malformed in malformedLiterals)
			Assert.Contains(Parser.ParseExpression(malformed).Diagnostics, diagnostic => diagnostic.Code == "LEX005");
	}

	[Theory]
	[InlineData("x ?: false || true", "||")]
	[InlineData("x || false ?: true", "?:")]
	[InlineData("x ?: y ?: z", "?:")]
	public void Elvis_groups_left_at_the_precedence_of_logical_or(string source, string operation)
	{
		var (expression, diagnostics) = Parser.ParseExpression(source);

		Assert.Empty(diagnostics);
		var binary = Assert.IsType<BinaryExpression>(expression);
		Assert.Equal(operation, binary.Operator);
		Assert.IsType<BinaryExpression>(binary.Left);
	}

	[Fact]
	public void Interpolation_distinguishes_with_from_a_format_specifier()
	{
		const string source = """
			unit point(i32 value)
			fun test -> str {
				var p = point(1)
				f"${p: /* копия */ { value = 2 }.value:03d}/${p.value}"
			}
			""";

		Assert.Equal(KValue.Str("002/1"), StdPipeline.Run(source, "test"));
	}
}
