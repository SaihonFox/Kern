using Kern.Compiler.Syntax;
using Kern.Tests.Features.Support;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>Регрессии разбора выражений с переносами строк.</summary>
[Collection("timing")]
public sealed class ParserRegressionTests
{
	[Theory]
	[InlineData("print value")]
	[InlineData("println \"text\"")]
	[InlineData("input \"Name?\"")]
	[InlineData("readln \"Name?\"")]
	[InlineData("writer.write 42")]
	[InlineData("callback 42")]
	[InlineData("(callback) 42")]
	[InlineData("var answer = callback 42")]
	[InlineData("ret callback 42")]
	public void Call_like_syntax_without_parentheses_is_rejected(string statement)
	{
		var parsed = Parser.Parse($"fun main {{ {statement} }}");
		Assert.Contains(parsed.Diagnostics, item => item.Code == "PAR022" && item.IsError);
	}

	[Fact]
	public void Parentheses_invoke_functions_while_references_remain_values()
	{
		const string source = """
			unit writer {
				fun value(i32 argument) -> i32 { argument }
			}
			fun input(i32 argument) -> i32 { argument }
			fun console_calls {
				print("a")
				println()
				var line = readln()
			}
			fun probe() -> i32 {
				var callback = input
				writer output()
				callback
				output.value(callback(42))
			}
			""";
		Assert.Equal(42, StdPipeline.Run(source, "probe").AsI64);
	}

	[Theory]
	[InlineData("value\n?.len", true)]
	[InlineData("value\r\n  ?.len", true)]
	[InlineData("value\n/* длина */ .len", false)]
	public void Member_access_continues_the_expression_on_a_new_line(string source, bool conditional)
	{
		var (expression, diagnostics) = Parser.ParseExpression(source);

		Assert.Empty(diagnostics);
		Assert.Equal(conditional, Assert.IsType<MemberAccessExpression>(expression).IsConditional);
	}

	[Fact]
	public void Two_expression_lines_in_a_lambda_are_not_a_typed_local()
	{
		const string source = """
			fun make_counter() -> fun() -> i32 {
				i32 count = 0
				fun -> i32 {
					count += 1
					count
					count
				}
			}
			""";

		// Главное — компиляция без KRN2104/KRN1001; последняя строка тела — значение.
		StdPipeline.Compile(source);
	}
}
