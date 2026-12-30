using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Xunit;

namespace Kern.Tests.Features;

public sealed class RangeOptimizationTests
{
	[Theory]
	[InlineData("1..=16:2", 0)]
	[InlineData("5..=1:-2", 0)]
	[InlineData("30..0:-2", 1)]
	[InlineData("0..33:3", 1)]
	public void Independent_arithmetic_bodies_with_steps(string range, int lookups)
	{
		var ops = Compare($$"""
			fun main() -> i32 {
				i32 a = 1
				i32 b = 2
				i32 c = 0
				i32 d = 0
				loop i in {{range}} { a += i * i; b += a }
				loop j in {{range}} { c += j * 2 }
				loop k in {{range}} { d -= k }
				a + b + c + d
			}
			""");
		Assert.Equal(lookups, ops.Count(op => op == OpCode.RangeAt));
	}

	[Fact]
	public void Read_after_write_prevents_fusion()
	{
		var ops = Compare("""
			fun main() -> i32 {
				i32 a = 0
				i32 b = 0
				loop i in 0..10 { a += i }
				loop j in 0..10 { b += j * a }
				b
			}
			""");
		Assert.Equal(2, ops.Count(op => op == OpCode.RangeAt));
	}

	[Theory]
	[InlineData("[]")]
	[InlineData("<i32>[1, 2, 3, 4]")]
	public void Array_bounds_proof_preserves_last_index(string values)
	{
		var ops = Compare($$"""
			fun main() -> i32 {
				array<i32> xs = {{values}}
				i32 i = 42
				i32 total = 2
				loop i in 0..xs.len { total *= xs[i] }
				total + i
			}
			""");
		Assert.Contains(OpCode.ArrayProduct, ops);
		Assert.DoesNotContain(OpCode.RangeAt, ops);
	}

	[Fact]
	public void Other_array_length_is_not_a_proof()
	{
		var ops = Compare("""
			fun main() -> i32 {
				array<i32> xs = <i32>[1, 2]
				array<i32> ys = <i32>[3, 4, 5]
				i32 total = 0
				loop i in 0..xs.len { total += ys[i] }
				total
			}
			""");
		Assert.DoesNotContain(OpCode.ArraySumI32, ops);
		Assert.Contains(OpCode.RangeAt, ops);
	}

	private static List<OpCode> Compare(string source)
	{
		var catalog = StdPipeline.Catalog();
		var expected = StdPipeline.Run(source, "main");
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
