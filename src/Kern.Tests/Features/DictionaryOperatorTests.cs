using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli.Repl;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class DictionaryOperatorTests
{
	private static void Check(int expected, string body)
	{
		var module = StdPipeline.Compile("fun test() -> i32 {\n" + body + "\n}").Module;
		var vm = new Interpreter(KbcReader.Read(KbcWriter.Write(module)), new NativeResolver(StdPipeline.Catalog()));
		Assert.Equal(KValue.I32(expected), vm.Run("test"));
	}

	[Theory]
	[InlineData("dict<str, i32> data = [a, b]")]
	[InlineData("var data = <str:i32>[a, b]")]
	[InlineData("var data = [a, \"b\": b]")]
	[InlineData("var data = [\"a\": a, b]")]
	public void Names_become_keys_only_in_dictionary_context(string declaration) => Check(37, $$"""
		var a = 3
		var b = 7
		{{declaration}}
		data["a"] * 10 + data["b"]
		""");

	[Fact]
	public void Names_without_context_still_make_a_list() => Check(3, """
		var a = 3
		var b = 7
		var items = [a, b]
		items[0]
		""");

	[Fact]
	public void Later_spreads_win_and_explicit_keys_override_them() => Check(941, """
		var a = ["x": 1, "y": 2]
		var b = ["x": 3, "y": 4]
		var data = ["x": 9, ..a, ..b]
		data["x"] * 100 + data["y"] * 10 + a["x"]
		""");

	[Fact]
	public void Spread_evaluates_once_in_source_order() => Check(123, """
		var visits = 0
		var tick = fun(i32 n) -> i32 {
			visits = visits * 10 + n
			n
		}
		var data = ["a": tick(1), ..["b": tick(2)], "c": tick(3)]
		visits
		""");

	[Fact]
	public void Spread_only_copies_dictionary() => Check(1, """
		var a = ["x": 1]
		var b = [..a]
		b["x"] = 9
		a["x"]
		""");

	[Fact]
	public void Rest_is_independent_and_absent_keys_fail() => Check(35, """
		var d = ["x": 3, "y": 5]
		match d {
			["a": a, ..] => 0
			["x": x] => 1
			["x": x, ..other] => {
				other["y"] = 7
				x * 10 + d["y"]
			}
			_ => 2
		}
		""");

	[Fact]
	public void Present_nil_matches() => Check(1, """
		dict<str, i32?> d = ["x": nil]
		match d {
			["missing": nil, ..] => 0
			["x": nil] => 1
			_ => 2
		}
		""");

	[Fact]
	public void Nested_patterns_and_ignored_rest() => Check(7, """
		var d = [1: [7], 2: [8]]
		match d {
			[1: [var x], ..] => x
			_ => 0
		}
		""");

	[Theory]
	[InlineData("var d = [..[1, 2], \"a\": 1]")]
	[InlineData("var d = [..[\"a\": 1], 2: 3]")]
	[InlineData("var d = [..[\"a\": 1], \"b\": \"bad\"]")]
	public void Incompatible_spreads_are_errors(string declaration)
	{
		StdPipeline.CompileOrNull($"fun test() {{ {declaration} }}", out var diagnostics);
		Assert.Contains(diagnostics, d => d.IsError);
	}

	[Fact]
	public void Repl_prints_filtered_loops_with_and_without_braces()
	{
		var repl = new ReplSession();
		var output = new StringWriter();
		var error = new StringWriter();
		const string filter = "loop i32 i in 1..7 if i % 2 == 0 ";
		foreach (var line in new[] { filter + "{ i ** 2 }", filter + "i ** 2",
			"list<i32> squares = " + filter + "i ** 2", "squares", "loop var i in 1..3 {}" })
			Assert.True(repl.Evaluate(line, output, error), error.ToString());
		Assert.Equal(["[4, 16, 36]", "[4, 16, 36]", "[4, 16, 36]"],
			output.ToString().ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries));
	}
}
