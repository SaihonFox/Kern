using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli.Infrastructure;
using Kern.Tests.Features.Support;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Оптимизация async-функций и генераторов: <c>-O0</c>/<c>-O1</c>/<c>-O2</c> дают одинаковый
/// результат на <c>await</c>, <c>yield</c>, паниках и побочных эффектах, а свёртка констант,
/// инлайнинг и удаление мёртвого кода работают внутри таких функций.
/// </summary>
public sealed class OptimizerAsyncGeneratorTests
{
	private const string GeneratorSource = """
		#[inline] fun bump(i32 x) -> i32 {
			i32 doubled = x * 2
			if doubled > 10 { doubled = 10 }
			doubled + 1
		}

		fun events() -> seq<str> {
			list<str> log = []
			log.add("start")
			log.add("pre")
			yield "x"
			log.add("mid")
			yield log.join("-")
			log.add("end")
			yield log.join("-")
		}

		fun naturals(i32 n) -> seq<i32> {
			list<i32> seen = []
			seen.add(1 + 2 * 3)
			loop i32 i in 0..n {
				if i % 2 == 0 { yield bump(i) + (2 + 3 * 4) }
				seen.add(i)
			}
			yield seen.len + 100 * 2
		}

		fun generated() -> str events().to_list().join("|") + "#" + naturals(4).to_list().join(",")

		fun broken() -> seq<i32> {
			yield 1
			i32 zero = 0
			yield 10 / zero
		}

		fun failing_generator() -> i32 broken().to_list().len
		""";

	private const string AsyncSource = """
		#[inline] fun bump(i32 x) -> i32 {
			i32 doubled = x * 2
			if doubled > 10 { doubled = 10 }
			doubled + 1
		}

		async fun work(i32 n) -> str {
			list<str> log = []
			i32 first = 1 + 2 * 3
			i32 extra = 4 + 5
			log.add("a")
			log.add(first.to_str())
			await delay(1)
			log.add("b" + bump(n).to_str() + extra.to_str())
			await delay(1)
			log.add("c")
			log.join("-")
		}

		async fun boom() -> i32 {
			await delay(1)
			i32 zero = 0
			10 / zero
		}
		""";

	private const string EffectSource = """
		#[inline] fun bump(i32 x) -> i32 x * 2 + 1

		fun unused_helper(i32 x) -> i32 x + 99

		fun naturals(i32 n) -> seq<i32> {
			loop i32 i in 0..n yield bump(i) + (2 + 3 * 4)
		}

		async fun work(i32 n) -> i32 {
			await delay(1)
			bump(n) + (4 + 5)
		}

		async fun main {
			println(naturals(4).to_list().join(","))
			println(f"${await work(3)}")
		}
		""";

	[Fact]
	public void Generator_results_side_effects_and_loops_match_at_every_level()
	{
		for (int level = 0; level <= 2; level++)
		{
			KbcModule module = Optimize(GeneratorSource, level);
			var interpreter = new Interpreter(module, new NativeResolver(StdPipeline.Catalog()));
			Assert.Equal(
				KValue.Str("x|start-pre-mid|start-pre-mid-end#15,19,205"),
				interpreter.Run("generated"));
		}
	}

	[Fact]
	public void Async_results_and_side_effects_match_at_every_level()
	{
		for (int level = 0; level <= 2; level++)
		{
			KbcModule module = Optimize(AsyncSource, level);
			var interpreter = new Interpreter(module, new NativeResolver(StdPipeline.Catalog()));
			KValue value = interpreter.Run("work", KValue.I32(3));
			KTask task = Assert.IsType<KTask>(value.Ref);
			Assert.True(task.IsCompleted, "задача должна завершиться до возврата Run");
			Assert.Null(task.Error);
			Assert.Equal(KValue.Str("a-7-b79-c"), task.Result);
		}
	}

	[Fact]
	public void Generator_and_async_panics_match_at_every_level()
	{
		for (int level = 0; level <= 2; level++)
		{
			KbcModule generator = Optimize(GeneratorSource, level);
			var generatorPanic = Assert.Throws<KernPanic>(() =>
				new Interpreter(generator, new NativeResolver(StdPipeline.Catalog())).Run("failing_generator"));
			Assert.Contains("деление на ноль", generatorPanic.Message, StringComparison.Ordinal);

			KbcModule async = Optimize(AsyncSource, level);
			var asyncPanic = Assert.Throws<KernPanic>(() =>
				new Interpreter(async, new NativeResolver(StdPipeline.Catalog())).Run("boom"));
			Assert.Contains("деление на ноль", asyncPanic.Message, StringComparison.Ordinal);
		}
	}

	[Fact]
	public void Constant_folding_and_inlining_apply_inside_async_functions_and_generators()
	{
		KbcModule zero = Optimize(EffectSource, 0);
		KbcModule one = Optimize(EffectSource, 1);
		KbcModule two = Optimize(EffectSource, 2);

		Assert.True(zero.TryFindFunction("naturals", 1, out int natural0));
		Assert.True(zero.TryFindFunction("work", 1, out int work0));
		Assert.True(one.TryFindFunction("naturals", 1, out int natural1));
		Assert.True(one.TryFindFunction("work", 1, out int work1));
		Assert.True(one.TryFindFunction("unused_helper", 1, out _));
		Assert.True(one.TryFindFunction("bump", 1, out _));

		// -O1 сворачивает константные выражения в телах генератора и async-функции.
		Assert.True(one.FunctionPool[natural1].Code.Length < zero.FunctionPool[natural0].Code.Length);
		Assert.True(one.FunctionPool[work1].Code.Length < zero.FunctionPool[work0].Code.Length);

		// -O2 встраивает #[inline] и удаляет осиротевшие приватные функции.
		Assert.True(two.TryFindFunction("naturals", 1, out _));
		Assert.True(two.TryFindFunction("work", 1, out _));
		Assert.False(two.TryFindFunction("bump", 1, out _));
		Assert.False(two.TryFindFunction("unused_helper", 1, out _));
	}

	private static KbcModule Optimize(string source, int level)
	{
		KbcModule module = StdPipeline.Compile(source).Module;
		return OptimizationPass.Apply(module, level, out _);
	}
}
