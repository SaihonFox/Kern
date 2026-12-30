using System.Diagnostics;
using System.Runtime.InteropServices;
using Kern.Binding.Catalog;
using Kern.Binding.Resolution;
using Kern.Cli.Infrastructure;
using Kern.Runtime.Core;
using Kern.Vm.Execution;

namespace Kern.Benchmarks;

internal static class Program
{
	private static void Main()
	{
		Console.OutputEncoding = System.Text.Encoding.UTF8;
		Console.WriteLine($"{RuntimeInformation.FrameworkDescription}, {RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}, SIMD {System.Numerics.Vector<int>.Count} x i32");
		Console.WriteLine("case,level,compile_ms,run_us,bytes_per_run,result");
		var catalog = NativeCatalog.Scan(typeof(CoreModule).Assembly);
		foreach (var (name, source, answer) in Cases.All())
		{
			var runners = new Func<int>[3];
			var builds = new Func<CompiledProgram>[3];
			for (int level = 0; level < 3; level++)
			{
				var options = new CompileOptions { Optimize = level };
				CompiledProgram Build()
				{
					var result = SourceCompiler.CompileFiles([("bench.kern", source)], "bench", catalog, options);
					return result.Program ?? throw new InvalidOperationException(name + " " + result.FailureMessage +
						string.Join("\n", result.ProjectMessages));
				}
				builds[level] = Build;
				var program = Build();
				var vm = new Interpreter(program.Module, new NativeResolver(program.Catalog));
				runners[level] = () => vm.RunEntry().AsI32;
				for (int warm = 0; warm < 4; warm++)
					Check(runners[level](), answer, name);
			}

			double[,] compile = new double[3, 9], run = new double[3, 9], memory = new double[3, 9];
			for (int round = 0; round < 9; round++)
			for (int position = 0; position < 3; position++)
			{
				int level = (round + position) % 3;
				long start = Stopwatch.GetTimestamp();
				var program = builds[level]();
				compile[level, round] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
				GC.KeepAlive(program);
				long initial = GC.GetAllocatedBytesForCurrentThread();
				start = Stopwatch.GetTimestamp();
				const int batch = 8;
				for (int i = 0; i < batch; i++)
					Check(runners[level](), answer, name);
				run[level, round] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / batch;
				memory[level, round] = (GC.GetAllocatedBytesForCurrentThread() - initial) / batch;
			}
			for (int level = 0; level < 3; level++)
			{
				double Median(double[,] samples) => Enumerable.Range(0, 9).Select(i => samples[level, i]).Order().ElementAt(4);
				Console.WriteLine(FormattableString.Invariant(
					$"{name},O{level},{Median(compile):F3},{Median(run):F2},{Median(memory):F0},{answer}"));
			}
		}
	}

	private static void Check(int result, int expected, string name)
	{
		if (result != expected)
			throw new InvalidOperationException($"{name}: ожидалось {expected}, получено {result}");
	}
}
