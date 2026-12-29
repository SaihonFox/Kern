using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Compiler.Compilation;
using Kern.Compiler.Optimization;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class IssueThreeTests
{
	[Fact]
	public void Cycle_warning_belongs_to_the_open_file_only()
	{
		var result = ProjectCompiler.Compile([
			new("a.kern", "use b[second]\npub fun first() -> i32 1\nfun main() -> i32 second()") { Lint = true },
			new("b.kern", "use a[first]\npub fun second() -> i32 first()")
		], "sample", StdPipeline.Catalog());
		var warning = Assert.Single(result.Diagnostics, d => d.Diagnostic.Code == "KRN2624");
		Assert.Equal("a.kern", warning.Path);
		Assert.Contains("a → b → a", warning.Diagnostic.Message);
		Assert.True(result.Success);
	}

	[Fact]
	public void Literal_argument_specializes_a_small_function_and_removes_dead_slots()
	{
		var module = StdPipeline.Compile("""
			fun scale(i32 x, i32 factor) -> i32 x * factor
			fun compute(i32 x) -> i32 scale(x, 6)
			fun main() -> i32 compute(7)
			""").Module;
		ConstantFolder.Fold(module);
		Inliner.Inline(module);
		PeepholeOptimizer.Optimize(module);
		StackAnalyzer.Compute(module);
		Assert.True(module.TryFindFunction("compute", 1, out int index));
		var body = module.FunctionPool[index];
		Assert.DoesNotContain(OpCode.Call, Ops(body));
		Assert.Contains(OpCode.PushI32, Ops(body));
		Assert.Equal(1, Ops(body).Count(op => op == OpCode.StoreLocal));
		Assert.Equal(KValue.I32(42), Run(module));
	}

	[Fact]
	public void Branch_join_and_address_taken_slots_are_not_constant()
	{
		var module = new KbcModule { Name = "locals" };
		module.AddFunction(new FunctionDef
		{
			Name = "main", LocalCount = 2, ReturnType = TypeSig.I32, MaxStack = 1,
			Code = [
				(int)OpCode.PushI32, 7, (int)OpCode.StoreLocal, 0,
				(int)OpCode.PushTrue, (int)OpCode.JmpIf, 11,
				(int)OpCode.PushI32, 3, (int)OpCode.StoreLocal, 0,
				(int)OpCode.LoadLocal, 0, (int)OpCode.StoreLocal, 1,
				(int)OpCode.RefLocal, 1, (int)OpCode.Pop, (int)OpCode.LoadLocal, 1, (int)OpCode.Ret
			]
		});
		PeepholeOptimizer.Optimize(module);
		Assert.Equal(2, Ops(module.FunctionPool[0]).Count(op => op == OpCode.LoadLocal));
		Assert.Equal(KValue.I32(7), Run(module));
	}

	[Fact]
	public void Dead_store_preserves_the_call_that_produces_the_discarded_value()
	{
		var module = StdPipeline.Compile("""
			fun change(list<i32> xs) -> i32 { xs.add(1); 100 }
			fun main() -> i32 {
				var xs = <i32>[]
				i32 value = change(xs)
				value = 41
				value + xs.len
			}
			""").Module;
		PeepholeOptimizer.Optimize(module);
		Assert.Equal(KValue.I32(42), Run(module));
	}

	[Fact]
	public void Allocation_moves_past_early_exit()
	{
		var module = StdPipeline.Compile("""
			fun size(bool skip) -> i32 {
				var items = <i32>[]
				if skip { ret 42 }
				items.len
			}
			fun main() -> i32 size(true) + size(false)
			""").Module;
		Assert.True(module.TryFindFunction("size", 1, out int index));
		PeepholeOptimizer.Optimize(module);
		var ops = Ops(module.FunctionPool[index]).ToList();
		Assert.True(ops.IndexOf(OpCode.Ret) >= 0 && ops.IndexOf(OpCode.NewList) > ops.IndexOf(OpCode.Ret),
			string.Join(", ", ops));
		Assert.Equal(KValue.I32(42), Run(module));
	}

	[Theory]
	[InlineData("", false, 3)]
	[InlineData("type Child()[Base] { ~fun number() -> i32 9 }", true, 11)]
	public void Virtual_sites_keep_overrides_and_handle_changing_receivers(string child, bool polymorphic, int expected)
	{
		var module = StdPipeline.Compile($$"""
			open type Base { open fun number() -> i32 1 }
			{{child}}
			fun read(Base x) -> i32 x.number()
			fun main() -> i32 read(Base()) + read({{(polymorphic ? "Child" : "Base")}}()) + read(Base())
			""").Module;
		Assert.True(module.TryFindFunction("read", 1, out int index));
		Assert.Contains(OpCode.CallVirtual, Ops(module.FunctionPool[index]));
		Devirtualizer.Apply(module);
		Assert.Equal(polymorphic, Ops(module.FunctionPool[index]).Contains(OpCode.CallVirtual));
		Assert.Equal(KValue.I32(expected), Run(module));
	}

	private static IEnumerable<OpCode> Ops(FunctionDef body)
	{
		for (int pc = 0; pc < body.Code.Length;)
		{
			var op = (OpCode)body.Code[pc++];
			yield return op;
			pc += OpCodeInfo.OperandCount(op);
		}
	}

	private static KValue Run(KbcModule module) =>
		new Interpreter(module, new NativeResolver(StdPipeline.Catalog())).Run("main");
}
