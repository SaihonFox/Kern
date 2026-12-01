using Kern.Compiler.Syntax;
using Kern.Tests.Features.Support;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>Регрессии разбора выражений с переносами строк.</summary>
[Collection("timing")]
public sealed class ParserRegressionTests
{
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
