using Kern.Bytecode;
using Kern.Cli.Infrastructure;
using Kern.Compiler.Optimization;
using Kern.Tests.Features.Support;
using Xunit;

namespace Kern.Tests.Features;

public sealed class CompileTimeCallTests
{
	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[InlineData(2)]
	public void Direct_calls_with_constant_arguments_fold_at_optimized_levels(int level)
	{
		const string source = """
			fun fact(i32 n) -> i32 {
				if n <= 1 { ret 1 }
				n * fact(n - 1)
			}
			fun square(i32 n) -> i32 n * n
			fun sum(i32 a, i32 b) -> i32 a + b
			fun main() -> i32 sum(fact(5), square(4))
			""";
		var result = SourceCompiler.Compile(new ProjectSources("app", ".", [("main.kern", source)]),
			new CompileOptions { Optimize = level });
		Assert.True(result.Success, result.FailureMessage ?? string.Join("\n", result.ProjectMessages));
		var entry = Assert.Single(result.Program!.Module.FunctionPool, fn => fn.Name == "main");
		if (level == 0) Assert.Contains((int)OpCode.Call, entry.Code);
		else Assert.Equal([(int)OpCode.PushI32, 136, (int)OpCode.Ret], entry.Code);
	}

	[Fact]
	public void Folds_loop_and_leaves_dynamic_calls_panics_and_unbounded_work_alone()
	{
		var module = StdPipeline.Compile("""
			fun sum(i32 n) -> i32 {
				var total = 0
				var i = 0
				loop i < n {
					total += i
					i += 1
				}
				total
			}
			fun dynamic_input(i32 n) -> i32 sum(n)
			fun zero(i32 n) -> i32 1 / n
			fun fails() -> i32 zero(0)
			fun long_loop() -> i32 sum(1000000000)
			fun output(i32 n) -> i32 {
				println(n)
				n
			}
			fun side_effect() -> i32 output(42)
			fun main() -> i32 sum(10)
			""").Module;
		ConstantFolder.Fold(module);
		int[] Code(string name) => module.FunctionPool.Single(fn => fn.Name == name).Code;
		Assert.Equal([(int)OpCode.PushI32, 45, (int)OpCode.Ret], Code("main"));
		foreach (string name in new[] { "dynamic_input", "fails", "long_loop", "side_effect" })
			Assert.Contains((int)OpCode.Call, Code(name));
	}
}
