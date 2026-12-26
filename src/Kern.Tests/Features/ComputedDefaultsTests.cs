using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class ComputedDefaultsTests
{
	[Theory]
	[InlineData("area(5)", 25)]
	[InlineData("area(width: 6)", 36)]
	[InlineData("area(height: 3, width: 5)", 15)]
	public void Width_is_available_to_height(string expression, int expected) =>
		Assert.Equal(KValue.I32(expected), StdPipeline.Run($$"""
			fun area(i32 width, i32 height = width) -> i32 width * height
			fun test() -> i32 {
				var width = 99
				{{expression}}
			}
			""", "test"));

	[Fact]
	public void Omitted_defaults_and_arguments_execute_once() =>
		Assert.Equal(KValue.I32(207), StdPipeline.Run("""
			fun next_value(list<i32> calls) -> i32 {
				calls.add(1)
				calls.len
			}
			fun combine(list<i32> calls, i32 a, i32 b = next_value(calls), i32 c = a + a + b) -> i32 {
				a + b + c
			}
			fun test() -> i32 {
				var calls = <i32>[]
				var result = combine(calls, next_value(calls))
				var explicit = combine(calls, 0, b: 0, c: 0)
				calls.len * 100 + result + explicit
			}
			""", "test"));

	[Fact]
	public void Ref_snapshot_preserves_the_original_reference() =>
		Assert.Equal(KValue.I32(12), StdPipeline.Run("""
			fun add(*i32 target, i32 delta = target) { target += delta }
			fun test() -> i32 {
				var n = 6
				add(*n)
				n
			}
			""", "test"));

	[Fact]
	public void Primary_constructor_defaults_can_use_previous_fields() =>
		Assert.Equal(KValue.I32(42), StdPipeline.Run("""
			unit size(i32 width, i32 height = width)
			fun test() -> i32 size(42).height
			""", "test"));

	[Fact]
	public void Generic_defaults_retain_concrete_parameter_type() =>
		Assert.Equal(KValue.I32(42), StdPipeline.Run("""
			fun second<T>(T a, T b = a) -> T b
			fun test() -> i32 second<i32>(42)
			""", "test"));

	[Fact]
	public void Recursive_defaults_are_diagnosed()
	{
		StdPipeline.CompileOrNull("""
			fun recurse(i32 a = recurse()) -> i32 a
			fun test() -> i32 recurse()
			""", out var diagnostics);
		Assert.Contains(diagnostics, d => d.IsError && d.Message.Contains("Циклическое"));
	}

	[Fact]
	public void Later_parameter_cannot_be_taken_from_caller()
	{
		StdPipeline.CompileOrNull("""
			fun bad(i32 a = b, i32 b = 2) -> i32 a + b
			fun test() -> i32 {
				var b = 10
				bad()
			}
			""", out var diagnostics);
		Assert.Contains(diagnostics, d => d.IsError && d.Message.Contains("'b'"));
	}
}
