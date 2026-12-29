using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Xunit;

namespace Kern.Tests.Features;

public sealed class LoopOptimizationTests
{
	[Theory]
	[InlineData("0..8", 0)]
	[InlineData("1..=8", 0)]
	[InlineData("1..=18", 1)]
	[InlineData("2..2", 0)]
	public void Independent_ranges_are_fused_and_short_ranges_unrolled(string range, int remaining)
	{
		var source = $$"""
			fun main() -> i32 {
				i32 a = 0
				i32 b = 100
				loop i in {{range}} { a += i }
				loop j in {{range}} { b -= j }
				a * 5 + b
			}
			""";
		var code = Check(source);
		Assert.Equal(remaining, code.Count(op => op == OpCode.RangeAt));
	}

	[Fact]
	public void Shared_accumulator_keeps_original_order()
	{
		var code = Check("""
			fun main() -> i32 {
				i32 a = 1
				loop i in 1..11 { a += i }
				loop j in 1..11 { a *= j }
				a
			}
			""");
		Assert.Equal(2, code.Count(op => op == OpCode.RangeAt));
	}

	[Theory]
	[InlineData(0)]
	[InlineData(3)]
	[InlineData(67)]
	public void Array_sum_preserves_wrap_tail_and_existing_iteration_slot(int length)
	{
		var values = string.Join(", ", Enumerable.Range(1, length));
		var code = Check($$"""
			fun main() -> i32 {
				array<i32> xs = {{(length == 0 ? "[]" : $"<i32>[{values}]")}}
				i32 a = 2147483647
				i32 i = 42
				loop i in xs { a += i }
				a + i
			}
			""");
		Assert.Contains(OpCode.ArraySumI32, code);
	}

	private static List<OpCode> Check(string source)
	{
		var expected = StdPipeline.Run(source, "main");
		var catalog = StdPipeline.Catalog();
		var result = StdPipeline.CompileWithDiagnostics(source, catalog, optimizeLoops: true);
		Assert.NotNull(result.Module);
		var module = result.Module.Module;
		KbcModuleValidator.Validate(module);
		Assert.Equal(expected, new Interpreter(module, new NativeResolver(catalog)).Run("main"));
		Assert.True(module.TryFindFunction("main", 0, out var index));
		var code = module.FunctionPool[index].Code;
		List<OpCode> ops = [];
		for (int pc = 0; pc < code.Length; pc += OpCodeInfo.InstructionSize((OpCode)code[pc]))
			ops.Add((OpCode)code[pc]);
		return ops;
	}
}
