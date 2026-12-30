using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli.Infrastructure;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class SpecializationTests
{
	[Fact]
	public void First_constant_and_closed_primitive_generic_are_specialized()
	{
		var ops = Check("""
			fun scale(i32 factor, i32 value) -> i32 factor * value
			fun identity<T>(T x) -> T x
			fun compute(i32 x) -> i32 identity<i32>(scale(6, x))
			""");
		Assert.DoesNotContain(OpCode.Call, ops);
		Assert.DoesNotContain(OpCode.CallGeneric, ops);
	}

	[Fact]
	public void No_inline_still_blocks_specialization()
	{
		var ops = Check("""
			#[no_inline] fun scale(i32 factor, i32 value) -> i32 factor * value
			fun compute(i32 x) -> i32 scale(6, x)
			""");
		Assert.Contains(OpCode.Call, ops);
	}

	[Fact]
	public void Three_tuple_fields_are_split_and_evaluated_once()
	{
		var ops = Check("""
			fun compute(i32 x) -> i32 {
				var p = (a = x, b = x * 2, c = x * 3)
				p.c + p.a + p.b
			}
			""");
		Assert.DoesNotContain(OpCode.NewTuple, ops);
		Assert.DoesNotContain(OpCode.TupleGet, ops);
	}

	[Fact]
	public void Aliased_tuple_retains_its_object()
	{
		var ops = Check("""
			fun compute(i32 x) -> i32 {
				var p = (a = x, b = x * 5)
				var other = p
				other.b + p.a
			}
			""");
		Assert.Contains(OpCode.NewTuple, ops);
	}

	private static List<OpCode> Check(string source)
	{
		var module = StdPipeline.Compile(source).Module;
		OptimizationPass.Apply(module, 2, out _);
		KbcModuleValidator.Validate(module);
		Assert.True(module.TryFindFunction("compute", 1, out int index));
		var vm = new Interpreter(module, new NativeResolver(StdPipeline.Catalog()));
		Assert.Equal(KValue.I32(42), vm.Run("compute", KValue.I32(7)));
		Assert.Equal(KValue.I32(-12), vm.Run("compute", KValue.I32(-2)));
		var code = module.FunctionPool[index].Code;
		List<OpCode> ops = [];
		for (int pc = 0; pc < code.Length; pc += OpCodeInfo.InstructionSize((OpCode)code[pc]))
			ops.Add((OpCode)code[pc]);
		return ops;
	}
}
