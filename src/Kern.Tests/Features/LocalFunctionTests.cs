using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Локальные функции без <c>-&gt; T</c> (spec §3): результат — <c>void</c>, тип из тела не
/// выводится, поэтому сигнатура известна сразу и такие функции тоже предобъявляются —
/// возможна рекурсия и вызов до объявления.
/// </summary>
public sealed class LocalFunctionTests
{
	[Fact]
	public void Void_local_function_recurses_and_mutates_captured_state()
	{
		const string source = """
			fun run() -> i32 {
				i32 total = 0
				fun accumulate(i32 n) {
					if n <= 0 { ret }
					total += n
					accumulate(n - 1)
				}
				accumulate(4)
				total
			}
			""";
		Assert.Equal(KValue.I32(10), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Void_local_function_is_hoisted_before_its_declaration()
	{
		const string source = """
			fun run() -> i32 {
				list<i32> seen = []
				fill(seen, 3)
				fun fill(list<i32> target, i32 n) {
					if n <= 0 { ret }
					target.add(n)
					fill(target, n - 1)
				}
				seen.len
			}
			""";
		Assert.Equal(KValue.I32(3), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Void_local_functions_can_be_mutually_recursive()
	{
		const string source = """
			fun run() -> i32 {
				list<i32> seen = []
				even(seen, 4)
				seen.len
			}

			fun even(list<i32> seen, i32 n) {
				if n <= 0 { ret }
				seen.add(n)
				odd(seen, n - 1)
			}

			fun odd(list<i32> seen, i32 n) {
				if n <= 0 { ret }
				seen.add(n)
				even(seen, n - 1)
			}
			""";
		Assert.Equal(KValue.I32(4), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Value_returning_recursion_still_requires_an_explicit_type()
	{
		const string source = """
			fun run() -> i32 {
				fun fact(i32 n) {
					if n <= 1 { 1 } else { n * fact(n - 1) }
				}
				fact(5)
			}
			""";

		var module = StdPipeline.CompileOrNull(source, out var diagnostics);

		Assert.Null(module);
		Assert.Contains(diagnostics, diagnostic => diagnostic.IsError);
	}
}
