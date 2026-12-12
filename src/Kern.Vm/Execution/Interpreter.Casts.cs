using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

public sealed partial class Interpreter
{
	/// <summary>
	/// <c>OpCode.CastType</c>: снять значение, проверить фактический тип и положить обратно.
	/// Несовпадение — паника (spec §3/§12, явное приведение <c>expr:&gt;T</c>).
	/// </summary>
	private void CastTypeValue(int sigIndex, KType[]? typeArgs, ref OperandStack stack)
	{
		var signature = _module.TypeSigPool[sigIndex];
		KType expected = typeArgs is null ? _types.FromSig(signature) : _types.FromSig(signature, typeArgs);
		KValue value = stack.Pop();
		KType actual = InferType(value);
		if (!IsInstanceOf(actual, expected))
			throw new KernPanic($"Невозможно привести '{actual}' к '{expected}'");
		stack.Push(value);
	}
}
