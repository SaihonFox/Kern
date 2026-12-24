using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class NumericListExtensionTests
{
	[Theory]
	[InlineData("i8", "integer")]
	[InlineData("i16", "integer")]
	[InlineData("i32", "integer")]
	[InlineData("i64", "integer")]
	[InlineData("u8", "integer")]
	[InlineData("u16", "integer")]
	[InlineData("u32", "integer")]
	[InlineData("u64", "integer")]
	[InlineData("inum", "integer")]
	[InlineData("f16", "float")]
	[InlineData("f32", "float")]
	[InlineData("f64", "float")]
	[InlineData("fnum", "float")]
	[InlineData("num", "number")]
	public void Numeric_families_win_over_generic_receivers(string element, string expected)
	{
		string source = $$"""
			fun list<T>.category() -> str "other"
			fun list<num>.category() -> str "number"
			fun list<inum>.category() -> str "integer"
			fun list<fnum>.category() -> str "float"
			str list<num>.label "number"
			fun run() -> str {
				var xs = <{{element}}>[]
				xs.category() + "/" + xs.label
			}
			""";
		Assert.Equal(KValue.Str(expected + "/number"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Exact_receivers_and_numeric_type_parameters()
	{
		const string source = """
			fun list<num>.category() -> str "number"
			fun list<inum>.category() -> str "integer"
			fun list<i32>.category() -> str "exact"
			fun list<num>.head_num() -> num $[0]
			fun head<T[num]>(list<T> xs) -> num xs.head_num()
			fun run() -> bool {
				var xs = [42]
				ret xs.category() == "exact" && head(xs) == 42 && head([2.5]) == 2.5
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "run"));
	}

	[Theory]
	[InlineData("fun list<inum>.test() {}", "[1.5].test()")]
	[InlineData("fun list<fnum>.test() {}", "[1].test()")]
	[InlineData("fun list<num>.test() {}", "[true].test()")]
	[InlineData("fun list<num>.test() {}", "[[1]].test()")]
	[InlineData("fun test(list<num> xs) {}", "var xs = [1]\ntest(xs)")]
	public void Other_families_and_regular_list_arguments_stay_invariant(string declaration, string call)
	{
		Assert.Null(StdPipeline.CompileOrNull($"{declaration}\nfun run() {{ {call} }}", out var errors));
		Assert.Contains(errors, error => error.IsError);
	}

	[Fact]
	public void Compatible_writes_preserve_identity_and_normal_numeric_conversions()
	{
		const string source = """
			fun list<num>.replace_head() { $[0] = 5 }
			fun list<num>.size_of() -> i32 $len
			fun run() -> bool {
				var xs = [1]
				xs.replace_head()
				var ys = <i64>[1]
				var n = ys.size_of()
				ys.add(2)
				ret xs[0] == 5 && n == 1 && typeof(ys[1]).name == "i64"
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "run"));
	}

	[Theory]
	[InlineData("xs.bad_write()")]
	[InlineData("xs.as_numbers().add(3.14)")]
	[InlineData("xs.as_numbers().push(3.14)")]
	[InlineData("xs.as_numbers().set(0, 3.14)")]
	public void Incompatible_writes_fail_even_after_the_receiver_escapes(string call)
	{
		string source = $$"""
			fun list<num>.bad_write() { $[0] = 3.14 }
			fun list<num>.as_numbers() -> list<num> $
			fun run() {
				var xs = [1]
				{{call}}
			}
			""";
		Assert.Contains("list<i32>", StdPipeline.RunPanics(source, "run").Message);
	}
}
