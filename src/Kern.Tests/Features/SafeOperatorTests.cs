using Kern.Bytecode;
using Kern.Binding.Resolution;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class SafeOperatorTests
{
	private static KValue Run(string body)
	{
		var module = StdPipeline.Compile(body).Module;
		var vm = new Interpreter(KbcReader.Read(KbcWriter.Write(module)), new NativeResolver(StdPipeline.Catalog()));
		return vm.Run("test");
	}

	[Theory]
	[InlineData("\"42\":?>i32", 42)]
	[InlineData("\"bad\":?>i32", 99)]
	[InlineData("\"999999999999\":?>i32", 99)]
	[InlineData("[2, 4]?[-1]", 4)]
	[InlineData("[2, 4]?[-3]", 99)]
	[InlineData("[2, 4]?[2]", 99)]
	[InlineData("[\"a\": 4]?[\"b\"]", 99)]
	[InlineData("[\"a\": 4]?[\"a\"]", 4)]
	public void Safe_result_is_nullable(string expression, int expected)
	{
		Assert.Equal(KValue.I32(expected), Run($"fun test() -> i32 ({expression}) ?: 99"));
	}

	[Fact]
	public void String_index() =>
		Assert.Equal(KValue.Char('b'), Run("fun test() -> char \"ab\"?[-1] ?: 'x'"));

	[Fact]
	public void Nil_skips_index() =>
		Assert.Equal(KValue.I32(7), Run("""
			fun bad() -> i32 panic("index")
			fun test() -> i32 {
				list<i32>? items = nil
				items?[bad()] ?: 7
			}
			"""));

	[Fact]
	public void Conditional_assignment_skips_rhs() =>
		Assert.Equal(KValue.I32(5), Run("""
			fun bad() -> i32 panic("rhs")
			fun test() -> i32 {
				i32? x = nil
				x ?:= 5
				x ?:= bad()
				x ?: 0
			}
			"""));

	[Fact]
	public void Conditional_index_store_evaluates_address_once() =>
		Assert.Equal(KValue.I32(17), Run("""
			fun test() -> i32 {
				list<i32?> xs = [nil]
				var n = 0
				var idx = fun() -> i32 {
					n += 1
					0
				}
				xs[idx()] ?:= 7
				n * 10 + (xs[0] ?: 0)
			}
			"""));

	[Fact]
	public void Downcast_failure_is_nil() =>
		Assert.Equal(KValue.I32(7), Run("""
			fun test() -> i32 {
				object x = "no"
				x:?>i32 ?: 7
			}
			"""));

	[Fact]
	public void Property_receiver_is_evaluated_once() =>
		Assert.Equal(KValue.I32(27), Run("""
			type Holder { i32? value { get; set; } = nil }
			fun test() -> i32 {
				var h = Holder()
				var calls = 0
				var get_holder = fun() -> Holder {
					calls += 1
					h
				}
				get_holder().value ?:= 7
				get_holder().value ?:= 8
				calls * 10 + (h.value ?: 0)
			}
			"""));

	[Fact]
	public void Nullable_cast_and_chained_access() =>
		Assert.Equal(KValue.I32(5), Run("""
			type Row(str name) {}
			fun parse(str? text) -> i32 text:?>i32 ?: 2
			fun test() -> i32 {
				var rows = [Row("abc")]
				parse(nil) + (rows?[0]?.name?.len ?: 0)
			}
			"""));

	[Fact]
	public void None_also_triggers_assignment() =>
		Assert.Equal(KValue.I32(8), Run("""
			fun test() -> i32 {
				i32 x
				x ?:= 8
				x
			}
			"""));

	[Fact]
	public void Index_panic_is_not_swallowed() =>
		Assert.Throws<KernPanic>(() => Run("""
			fun bad() -> i32 panic("index")
			fun test() -> i32 [1]?[bad()] ?: 0
			"""));

	[Fact]
	public void User_panics_propagate()
	{
		var error = Assert.Throws<KernPanic>(() => Run("""
			type Wrap(i32 value) {}
			op Wrap.:>(str text) -> Wrap panic("conversion")
			fun test() -> Wrap? "bad":?>Wrap
			"""));
		Assert.Contains("conversion", error.Message);
	}
}
