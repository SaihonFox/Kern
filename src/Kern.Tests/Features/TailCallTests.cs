using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Compiler.Optimization;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Хвостовая саморекурсия (spec §6, раунд 27): прямой вызов текущей функции в позиции
/// возврата компилируется в <c>TailCall</c> и не наращивает стек VM; взаимная рекурсия
/// без прохода -O2 по-прежнему упирается в предел кадров.
/// </summary>
public sealed class TailCallTests
{
	private const string Source = """
		fun count(i32 n, i32 acc) -> i32 {
			if n == 0 { acc } else { count(n - 1, acc + 1) }
		}

		fun count_ret(i32 n) -> i32 {
			if n == 0 { ret 0 }
			ret count_ret(n - 1)
		}

		fun count_match(i32 n) -> i32 {
			match n {
				0 => 0
				_ => count_match(n - 1)
			}
		}

		fun even(i32 n) -> bool { if n == 0 { true } else { odd(n - 1) } }
		fun odd(i32 n) -> bool { if n == 0 { false } else { even(n - 1) } }
		""";

	[Fact]
	public void Self_recursion_in_tail_position_does_not_grow_the_stack()
	{
		Assert.Equal(
			KValue.I32(200_000),
			StdPipeline.Run(Source, "count", KValue.I32(200_000), KValue.I32(0)));
		Assert.Equal(KValue.I32(0), StdPipeline.Run(Source, "count_ret", KValue.I32(200_000)));
		Assert.Equal(KValue.I32(0), StdPipeline.Run(Source, "count_match", KValue.I32(200_000)));
	}

	[Fact]
	public void Mutual_cycles_reuse_a_frame_but_the_acyclic_entry_keeps_its_call()
	{
		var module = StdPipeline.Compile(Source + "\nfun main() -> i32 { var flag = even(200001); if flag { ret 1 }; 0 }").Module;
		PeepholeOptimizer.Optimize(module);
		MutualTailCalls.Optimize(module);
		StackAnalyzer.Compute(module);
		KbcModuleValidator.Validate(module);
		Assert.Equal(KValue.I32(0), new Interpreter(module, new NativeResolver(StdPipeline.Catalog())).Run("main"));
		Assert.Contains(OpCode.Call, Instructions(module, "main", 0));
		Assert.Contains(OpCode.TailCall, Instructions(module, "even", 1));
		Assert.Contains(OpCode.TailCall, Instructions(module, "odd", 1));
	}

	[Fact]
	public void Three_functions_can_transfer_different_numbers_of_arguments()
	{
		var module = StdPipeline.Compile("""
			fun first(i32 n) -> i32 { if n == 0 { ret 42 }; second(n, 1) }
			fun second(i32 n, i32 step) -> i32 third(n - step)
			fun third(i32 n) -> i32 first(n)
			fun main() -> i32 first(30001)
			""").Module;
		MutualTailCalls.Optimize(module);
		Assert.Equal(KValue.I32(42), new Interpreter(module, new NativeResolver(StdPipeline.Catalog())).Run("main"));
	}

	[Fact]
	public void A_scope_barrier_blocks_both_sides_of_the_cycle()
	{
		var module = StdPipeline.Compile(Source + "\nfun main() -> i32 { var flag = even(4); if flag { ret 1 }; 0 }").Module;
		Assert.True(module.TryFindFunction("odd", 1, out int index));
		module.FunctionPool[index].Attributes.Add(new AttributeUse(AttributeUse.PackageBoundary));
		MutualTailCalls.Optimize(module);
		Assert.DoesNotContain(OpCode.TailCall, Instructions(module, "even", 1));
		Assert.DoesNotContain(OpCode.TailCall, Instructions(module, "odd", 1));
	}

	[Fact]
	public void Work_after_call_prevents_tail_transfer()
	{
		var module = StdPipeline.Compile("""
			fun first(i32 n) -> i32 { if n == 0 { ret 0 }; second(n - 1) + 1 }
			fun second(i32 n) -> i32 first(n)
			fun main() -> i32 first(10)
			""").Module;
		MutualTailCalls.Optimize(module);
		Assert.DoesNotContain(OpCode.TailCall, Instructions(module, "first", 1));
		Assert.DoesNotContain(OpCode.TailCall, Instructions(module, "second", 1));
	}

	private static IEnumerable<OpCode> Instructions(KbcModule module, string name, int arity)
	{
		Assert.True(module.TryFindFunction(name, arity, out int index));
		int[] code = module.FunctionPool[index].Code;
		for (int pc = 0; pc < code.Length; pc += OpCodeInfo.InstructionSize((OpCode)code[pc]))
			yield return (OpCode)code[pc];
	}

	[Fact]
	public void Mutual_recursion_without_O2_reports_stack_overflow()
	{
		var interpreter = new Interpreter(
			StdPipeline.Compile(Source).Module,
			new NativeResolver(StdPipeline.Catalog()));

		KernPanic panic = Assert.Throws<KernPanic>(
			() => interpreter.Run("even", KValue.I32(200_000)));
		Assert.Contains("переполнение стека", panic.Message);
	}
}
