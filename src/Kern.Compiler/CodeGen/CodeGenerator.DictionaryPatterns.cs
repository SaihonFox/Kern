using Kern.Bytecode;
using Kern.Compiler.Semantics.Bound;

namespace Kern.Compiler.CodeGen;

public sealed partial class CodeGenerator
{
	private void EmitDictionaryPatternTest(BoundDictionaryPattern pattern)
	{
		int rest = AllocateLocalSlot();
		int value = AllocateLocalSlot();
		Emit(OpCode.DictClone);
		Emit(OpCode.StoreLocal, rest);
		var failures = new List<int>();
		foreach (var entry in pattern.Entries)
		{
			Emit(OpCode.LoadLocal, rest);
			EmitExpression(entry.Key);
			Emit(OpCode.DictTake);
			Emit(OpCode.StoreLocal, value);
			Emit(OpCode.LoadLocal, value);
			Emit(OpCode.PushNone);
			Emit(OpCode.Eq);
			failures.Add(EmitJump(OpCode.JmpIf));
			Emit(OpCode.LoadLocal, value);
			EmitPatternTestOnStack(entry.Value, entry.Value.Span);
			failures.Add(EmitJump(OpCode.JmpIfNot));
		}
		if (!pattern.HasRest)
		{
			Emit(OpCode.LoadLocal, rest);
			Emit(OpCode.DictEmpty);
			failures.Add(EmitJump(OpCode.JmpIfNot));
		}
		if (pattern.Rest is { } binding)
		{
			Emit(OpCode.LoadLocal, rest);
			EmitCellIfBoxed(binding.Slot);
			Emit(OpCode.StoreLocal, binding.Slot);
		}
		Emit(OpCode.PushTrue);
		var end = EmitJump(OpCode.Jmp);
		foreach (var jump in failures)
			Patch(jump, Position);
		Emit(OpCode.PushFalse);
		Patch(end, Position);
	}
}
