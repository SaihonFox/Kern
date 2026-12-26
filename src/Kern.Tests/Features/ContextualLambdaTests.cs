using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class ContextualLambdaTests
{
	[Fact]
	public void Map_and_filter_use_list_element_type() =>
		Assert.Equal(KValue.I32(6), StdPipeline.Run("""
			fun test() -> i32 {
				list<i32> numbers = [1, 2, 3]
				var doubled = numbers.map(fun(x) -> i32 x * 2)
				doubled.filter(fun(n) -> bool n > 4)[0]
			}
			""", "test"));

	[Fact]
	public void Assignment_and_named_arguments_support_multiple_parameters() =>
		Assert.Equal(KValue.I32(13), StdPipeline.Run("""
			fun apply(i32 n, fun(i32, i32) -> i32 f) -> i32 f(n, 2)
			fun test() -> i32 {
				fun(i32, i32) -> i32 add = fun(x, y) -> i32 x + y
				apply(f: fun(a, i32 b) -> i32 add(a, b), n: 11)
			}
			""", "test"));

	[Fact]
	public void Later_argument_determines_generic_input() =>
		Assert.Equal(KValue.I32(12), StdPipeline.Run("""
			fun apply<T>(fun(T) -> i32 f, T n) -> i32 f(n)
			fun test() -> i32 apply(fun(x) -> i32 x + 2, 10)
			""", "test"));

	[Fact]
	public void Other_arguments_select_the_overload_before_the_lambda_body() =>
		Assert.Equal(KValue.I32(8), StdPipeline.Run("""
			fun apply(str s, fun(str) -> i32 f) -> i32 f(s)
			fun apply(i32 n, fun(i32) -> i32 f) -> i32 f(n)
			fun test() -> i32 apply(4, (fun(x) -> i32 x * 2))
			""", "test"));

	[Fact]
	public void Method_accepts_an_untyped_void_callback() =>
		Assert.Equal(KValue.I32(4), StdPipeline.Run("""
			type runner {
				fun run(fun(i32) callback) { callback(4) }
			}
			fun test() -> i32 {
				var result = 0
				runner().run(fun(x) { result = x })
				result
			}
			""", "test"));

	[Theory]
	[InlineData("fun test() { var f = fun(x) -> i32 1 }")]
	[InlineData("fun apply(fun(i32) -> i32 f) {}\nfun apply(fun(str) -> i32 f) {}\nfun test() { apply(fun(x) -> i32 1) }")]
	public void Missing_or_ambiguous_context_requires_an_annotation(string source)
	{
		StdPipeline.CompileOrNull(source, out var diagnostics);
		Assert.Contains(diagnostics, d => d.IsError && d.Message.Contains("явный тип"));
	}

	[Fact]
	public void Context_does_not_infer_a_result()
	{
		StdPipeline.CompileOrNull("""
			fun apply(fun(i32) -> i32 f) -> i32 f(2)
			fun test() -> i32 apply(fun(x) x * 2)
			""", out var diagnostics);
		Assert.Contains(diagnostics, d => d.IsError);
	}
}
