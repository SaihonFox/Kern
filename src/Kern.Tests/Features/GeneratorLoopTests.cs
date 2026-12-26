using Kern.Bytecode;
using Kern.Binding.Resolution;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class GeneratorLoopTests
{
	private static void Check(int expected, string source)
	{
		var module = StdPipeline.Compile(source).Module;
		var vm = new Interpreter(KbcReader.Read(KbcWriter.Write(module)), new NativeResolver(StdPipeline.Catalog()));
		Assert.Equal(KValue.I32(expected), vm.Run("test"));
	}

	[Fact]
	public void Filter_skips_body_and_preserves_order() => Check(246, """
		fun test() -> i32 {
			var xs = loop i32 i in 1..7 if i % 2 == 0 {
				if i % 2 != 0 { panic("odd") }
				i
			}
			xs[0] * 100 + xs[1] * 10 + xs[2]
		}
		""");

	[Fact]
	public void Else_keeps_one_value_per_element() => Check(12, """
		fun test() -> i32 {
			var values = loop var i in 1..3 if i == 1 { 1 } else { 2 }
			values[0] * 10 + values[1]
		}
		""");

	[Fact]
	public void Constructor_matches_and_filter_share_names() => Check(4, """
		fun check(i32 x) -> result<i32, str> {
			if x > 0 { Ok(x) } else { Err("neg") }
		}
		fun test() -> i32 {
			var results = [check(1), check(-1), check(4)]
			var values = loop Ok(x) in results if x > 1 { x }
			values[0]
		}
		""");

	[Fact]
	public void Nested_pattern_skips_nonmatches_in_statement() => Check(9, """
		fun test() -> i32 {
			var sum = 0
			loop (1, [var n]) in [(1, [2]), (2, [4]), (1, [7])] { sum += n }
			sum
		}
		""");

	[Fact]
	public void Tuple_binding_in_list_loop() => Check(7, """
		fun test() -> i32 {
			var values = loop (var a, var b) in [(2, 5)] { a + b }
			values[0]
		}
		""");

	[Fact]
	public void Dictionary_filters_and_last_value_wins() => Check(31, """
		fun test() -> i32 {
			var table = [loop var n in [1, 2, 3] if n != 2 { n % 2: n }]
			table[1] * 10 + table.len
		}
		""");

	[Fact]
	public void Empty_dictionary_keeps_inferred_type() => Check(0, """
		fun test() -> i32 {
			list<i32> empty = []
			dict<i32, str> table = [loop var n in empty { n: "x" }]
			table.len
		}
		""");

	[Fact]
	public void Pattern_dictionary_with_guard() => Check(30, """
		fun test() -> i32 {
			var pairs = [[1, 10], [2], [3, 30]]
			var table = [loop [var id, var value] in pairs if id > 1 { id: value }]
			table[3]
		}
		""");

	[Fact]
	public void Filter_narrows_nullable_element() => Check(6, """
		fun test() -> i32 {
			list<i32?> values = [nil, 3]
			var xs = loop var item in values if item != nil { item * 2 }
			xs[0]
		}
		""");

	[Fact]
	public void Range_pattern_and_alternatives() => Check(3, """
		fun test() -> i32 {
			var xs = loop 1..=2 | 4 in [0, 1, 2, 3, 4] { 1 }
			xs.len
		}
		""");

	[Fact]
	public void Dictionary_evaluates_only_matching_entries() => Check(22, """
		fun test() -> i32 {
			var count = 0
			var tick = fun(i32 n) -> i32 {
				count += 1
				n
			}
			var table = [loop var n in 1..4 if n == 2 { tick(n): tick(n) }]
			count * 10 + table[2]
		}
		""");

	[Fact]
	public void Unhashable_dictionary_key_is_rejected()
	{
		StdPipeline.CompileOrNull("fun test() { var d = [loop var n in 1..4 { [n]: n }] }", out var errors);
		Assert.Contains(errors, d => d.Code == "KRN2101");
	}

	[Fact]
	public void Bracketed_list_loop_stays_nested() => Check(3, """
		fun test() -> i32 {
			var nested = [loop var i in 1..4 { i }]
			nested[0].len
		}
		""");

	[Fact]
	public void Names_do_not_escape_loop()
	{
		StdPipeline.CompileOrNull("fun test() -> i32 { loop [var n] in [[1]] { println(n) }; n }", out var errors);
		Assert.Contains(errors, d => d.Code == "KRN2103");
	}
}
