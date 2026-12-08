using Kern.Cli.Repl;
using Kern.Cli.Commands;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>M11: <c>kernc repl</c> — объявления, переменные и присваивания переживают строки.</summary>
public sealed class ReplTests
{
	[Fact]
	public void Declarations_and_state_are_replayed_before_each_expression()
	{
		var session = new ReplSession();
		var stdout = new StringWriter();
		var stderr = new StringWriter();

		Assert.True(session.Evaluate("fun twice(i32 n) -> i32 n * 2", stdout, stderr), stderr.ToString());
		Assert.True(session.Evaluate("twice(21)", stdout, stderr), stderr.ToString());
		Assert.True(session.Evaluate("var x = 5", stdout, stderr), stderr.ToString());
		Assert.True(session.Evaluate("x + 1", stdout, stderr), stderr.ToString());
		Assert.True(session.Evaluate("x = 7", stdout, stderr), stderr.ToString());
		Assert.True(session.Evaluate("x", stdout, stderr), stderr.ToString());

		string[] lines = stdout.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
		Assert.Equal(["42", "6", "7"], lines.Select(line => line.Trim()));
	}

	[Fact]
	public void Invalid_line_reports_an_error_and_keeps_state()
	{
		var session = new ReplSession();
		var stdout = new StringWriter();
		var stderr = new StringWriter();

		Assert.True(session.Evaluate("var x = 1", stdout, stderr), stderr.ToString());
		Assert.False(session.Evaluate("x + ", stdout, stderr));
		Assert.False(string.IsNullOrWhiteSpace(stderr.ToString()));
		Assert.True(session.Evaluate("x", stdout, stderr), stderr.ToString());
		Assert.Equal("1", stdout.ToString().Trim());
	}

	[Fact]
	public void Session_uses_expression_and_attribute_macros_and_source_std()
	{
		var session = new ReplSession();
		using var output = new StringWriter();
		using var error = new StringWriter();
		Assert.True(session.Evaluate("use kern.macro[macro_ctx]", output, error), error.ToString());
		Assert.True(session.Evaluate(
			"#[macro(\"expr\")] fun twice(macro_ctx m) -> str \"(\" + m.args[0] + \") * 2\"", output, error), error.ToString());
		Assert.True(session.Evaluate("twice!(1 + 2)", output, error), error.ToString());
		Assert.True(session.Evaluate(
			"#[macro] fun value_member(macro_ctx m) { m.member(\"fun value() -> i32 42\") }", output, error), error.ToString());
		Assert.True(session.Evaluate("#[value_member] type sample {}", output, error), error.ToString());
		Assert.True(session.Evaluate("sample().value()", output, error), error.ToString());
		Assert.True(session.Evaluate("use kern.parse[is_ident]", output, error), error.ToString());
		Assert.True(session.Evaluate("is_ident(\"hello\")", output, error), error.ToString());
		Assert.Equal(["6", "42", "true"], output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
	}

	[Fact]
	public void Command_buffers_multiline_input_and_recovers_from_a_runtime_failure()
	{
		using var input = new StringReader("""
			fun twice(i32 x) -> i32 {
				x * 2
			}
			twice(
				9
			)
			2 <=
			3
			i32 value = 2; value += 5
			value
			fun fail_now() -> i32 panic("сбой")
			var invalid = fail_now()
			var pending = [
			:cancel
			twice(3)
			:quit
			""");
		using var output = new StringWriter();
		using var error = new StringWriter();

		Assert.Equal(0, ReplCommand.RunSession(input, output, error));
		Assert.Contains("...> ", output.ToString());
		Assert.Contains("18", output.ToString());
		Assert.Contains("...> true", output.ToString());
		Assert.Contains("kern> 7", output.ToString());
		Assert.Contains("kern> 6", output.ToString());
		Assert.Contains("сбой", error.ToString());
	}
}
