using Kern.Bytecode;
using Kern.Compiler.Semantics.Bound;

namespace Kern.Compiler.CodeGen;

public sealed partial class CodeGenerator
{
	private IReadOnlyList<BoundContract> _contracts = [];
	private int _resultSlot = -1;

	private void EmitContractChecks(bool postcondition)
	{
		foreach (var check in _contracts)
		{
			if (check.Postcondition != postcondition)
				continue;
			RecordLine(check.Condition.Span);
			EmitExpression(check.Condition);
			var success = EmitJump(OpCode.JmpIf);
			EmitCall(check.Failure);
			Patch(success, Position);
		}
	}

	private void EmitCheckedReturn()
	{
		if (_currentSymbol is { IsConstructor: true, Owner.ObservableReady: { } ready })
			EmitObservableReady(ready, true);
		if (_resultSlot >= 0)
			Emit(OpCode.StoreLocal, _resultSlot);
		EmitContractChecks(true);
		if (_resultSlot >= 0)
			Emit(OpCode.LoadLocal, _resultSlot);
		Emit(OpCode.Ret);
	}
}
