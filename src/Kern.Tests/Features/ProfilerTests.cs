using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Compiler.CodeGen;
using Kern.Compiler.Compilation;
using Kern.Tests.Features.Support;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Профайлер (spec §7a): плоская таблица, дерево вызовов и горячие строки. Дерево строится
/// по токенам кадров, поэтому вложенные вызовы видны как дети, а не как соседние корни.
/// </summary>
public sealed class ProfilerTests
{
	[Fact]
	public void Interleaved_awaits_resume_at_their_own_source_lines()
	{
		const string source = """
			async fun profile_first(task<i32> pending) -> i32 {
				i32 value = await pending
				value + 1
			}
			async fun profile_second(task<i32> pending) -> i32 {
				i32 value = await pending
				value + 2
			}
			""";
		var catalog = StdPipeline.Catalog();
		var compiled = ProjectCompiler.Compile([new("async.kern", source)], "profile", catalog);
		Assert.True(compiled.Success);
		var module = new CodeGenerator().Generate(compiled.Module!, compiled.Bundle).Module;
		var profiler = new Profiler();
		var interpreter = new Interpreter(module, new NativeResolver(catalog)) { Profiler = profiler };
		var firstPending = new KTask();
		var secondPending = new KTask();
		var firstFunction = module.FunctionPool.Single(function => function.Name == "profile_first");
		var secondFunction = module.FunctionPool.Single(function => function.Name == "profile_second");
		var first = interpreter.StartAsync(KValue.Obj(firstFunction), KValue.Obj(firstPending));
		var second = interpreter.StartAsync(KValue.Obj(secondFunction), KValue.Obj(secondPending));

		var output = new StringWriter();
		profiler.WriteReport(output);
		var before = output.ToString().Split('\n', StringSplitOptions.TrimEntries);
		Assert.Contains("async.kern:2 2", before);
		Assert.Contains("async.kern:6 2", before);
		Assert.DoesNotContain("async.kern:3 ", output.ToString());
		Assert.DoesNotContain("async.kern:7 ", output.ToString());

		secondPending.Complete(KValue.I32(10));
		interpreter.Scheduler.RunUntilIdle();
		Assert.False(first.IsCompleted);
		Assert.Equal(KValue.I32(12), second.Unwrap());
		firstPending.Complete(KValue.I32(20));
		interpreter.Scheduler.RunUntilIdle();
		Assert.Equal(KValue.I32(21), first.Unwrap());

		output.GetStringBuilder().Clear();
		profiler.WriteReport(output);
		var after = output.ToString().Split('\n', StringSplitOptions.TrimEntries);
		Assert.Contains("async.kern:2 3", after);
		Assert.Contains("async.kern:6 3", after);
		Assert.Contains($"async.kern:3 {InstructionsOnLine(firstFunction, 3)}", after);
		Assert.Contains($"async.kern:7 {InstructionsOnLine(secondFunction, 7)}", after);
	}

	private static int InstructionsOnLine(FunctionDef function, int line)
	{
		int count = 0;
		for (int offset = 0; offset < function.Code.Length; offset += OpCodeInfo.InstructionSize((OpCode)function.Code[offset]))
			if (function.LineAt(offset) == line)
				count++;
		return count;
	}

	[Fact]
	public void Concurrent_sampling_preserves_exact_line_counts()
	{
		var profiler = new Profiler();
		Parallel.For(0, 64, index =>
		{
			var function = new FunctionDef
			{
				Name = $"f{index}",
				SourceFile = "worker.kern",
				Code = [(int)OpCode.Nop],
				LineTable = [new(0, 3)],
			};
			for (var sample = 0; sample < 100; sample++)
				profiler.Sample(function, 0);
		});

		var output = new StringWriter();
		profiler.WriteReport(output);
		Assert.Contains("worker.kern:3 6400", output.ToString());
	}

	[Fact]
	public void Report_contains_flat_table_and_call_tree()
	{
		const string source = """
			fun inner(i32 x) -> i32 x + 1

			fun work(i32 x) -> i32 inner(x) + inner(x + 1)

			fun main() -> i32 work(1)
			""";

		var interpreter = new Interpreter(
			StdPipeline.Compile(source).Module,
			new NativeResolver(StdPipeline.Catalog()))
		{
			Profiler = new Profiler(),
		};
		Assert.Equal(KValue.I32(5), interpreter.Run("main"));

		var output = new StringWriter();
		interpreter.Profiler!.WriteReport(output);
		string report = output.ToString();

		Assert.Contains("; профиль: функции", report);
		Assert.Contains("; дерево вызовов", report);
		Assert.Contains("work", report);
		Assert.Contains("  inner", report);
		Assert.Contains("; горячие строки", report);
	}

	[Fact]
	public void Nested_calls_are_children_of_their_caller()
	{
		const string source = """
			fun leaf() -> i32 1

			fun branch() -> i32 leaf() + leaf()

			fun main() -> i32 branch()
			""";

		var interpreter = new Interpreter(
			StdPipeline.Compile(source).Module,
			new NativeResolver(StdPipeline.Catalog()))
		{
			Profiler = new Profiler(),
		};
		_ = interpreter.Run("main");

		var output = new StringWriter();
		interpreter.Profiler!.WriteReport(output);
		string[] lines = [.. output.ToString().Split('\n')];

		int tree = Array.FindIndex(lines, line => line.StartsWith("; дерево вызовов", StringComparison.Ordinal));
		Assert.True(tree >= 0, output.ToString());
		int branch = Array.FindIndex(lines, tree, line => line.StartsWith("branch", StringComparison.Ordinal));
		Assert.True(branch >= 0, output.ToString());
		Assert.True(lines[branch + 1].StartsWith("  leaf", StringComparison.Ordinal), output.ToString());
	}
}
