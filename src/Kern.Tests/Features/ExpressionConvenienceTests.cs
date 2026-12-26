using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class ExpressionConvenienceTests
{
	[Theory]
	[InlineData("var xs = [1, 9 if false, 2 if true]")]
	[InlineData("var xs = <i32>[1, ..[9] if false, ..[2] if true]")]
	[InlineData("array<i32> xs = <i32>[1, 9 if false, 2]")]
	[InlineData("var xs = [1, [0][5] if false, 2]")]
	public void Conditional_elements(string body) =>
		Assert.Equal(KValue.I32(12), StdPipeline.Run("fun test() -> i32 { " + body + "\n xs[0] * 10 + xs[1] }", "test"));

	[Fact]
	public void Conditional_dictionary() =>
		Assert.Equal(KValue.I32(12), StdPipeline.Run("""
			fun test() -> i32 {
				var a = 1
				var other = ["b": 2]
				var xs = [a if true, ..other if true, "b": 5 if false, ["c"][3]: [4][8] if false]
				xs["a"] * 10 + xs["b"]
			}
			""", "test"));

	[Fact]
	public void Optional_exit() =>
		Assert.Equal(KValue.I32(4), StdPipeline.Run("""
			fun add(list<i32> xs, i32? x) {
				var n = x ?: ret
				xs.add(n)
			}
			fun get(i32? x) -> i32 {
				var n = x ?: ret 4
				n
			}
			fun test() -> i32 {
				var xs = <i32>[]
				add(xs, nil)
				add(xs, get(nil))
				xs[0]
			}
			""", "test"));

	[Theory]
	[InlineData("fun test() -> i32 { var n = (nil) ?: ret }")]
	[InlineData("fun test() { var xs = [1 if 1] }")]
	public void Invalid_forms(string source) =>
		Assert.Null(StdPipeline.CompileOrNull(source, out _));

	[Fact]
	public void Type_alternatives() =>
		Assert.Equal(KValue.Bool(true), StdPipeline.Run("""
			fun numeric(object x) -> bool x is i32 | i64 | f64 && x !is str | char
			fun test() -> bool numeric(1) && numeric(2.5) && !numeric("s") && !numeric('x')
			""", "test"));

	[Fact]
	public void Negation_excludes_every_alternative() =>
		Assert.Equal(KValue.Bool(true), StdPipeline.Run("""
			fun accept(object x) -> bool x !is str | char
			fun test() -> bool !accept("s") && !accept('x') && accept(2 | 4)
			""", "test"));

	[Fact]
	public void Explicit_names_and_expected_names_win() =>
		Assert.Equal(KValue.I32(47), StdPipeline.Run("""
			fun test() -> i32 {
				var x = 4
				var t = (x, x = 7)
				(i32 a, i32 b) pair = (x, x)
				pair.a * 10 + t.x
			}
			""", "test"));

	[Fact]
	public void Mixed_tuple_names() =>
		Assert.Equal(KValue.I32(14), StdPipeline.Run("""
			fun test() -> i32 {
				var x = 2
				var y = 4
				var point = (x, y, area = x * y)
				var copy = (point.x, point.y)
				copy.x + copy.y + point.area
			}
			""", "test"));
}
