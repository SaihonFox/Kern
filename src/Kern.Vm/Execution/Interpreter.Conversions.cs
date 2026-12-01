using Kern.Bytecode;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

/// <summary>Числовые/символьные преобразования операндов (<c>OpCode.Conv*</c>).</summary>
public sealed partial class Interpreter
{
	private static KValue ConvertValue(OpCode op, KValue value)
	{
		ValueKind target = op switch
		{
			OpCode.ConvI8 => ValueKind.I8,
			OpCode.ConvI16 => ValueKind.I16,
			OpCode.ConvI32 => ValueKind.I32,
			OpCode.ConvI64 => ValueKind.I64,
			OpCode.ConvU8 => ValueKind.U8,
			OpCode.ConvU16 => ValueKind.U16,
			OpCode.ConvU32 => ValueKind.U32,
			OpCode.ConvU64 => ValueKind.U64,
			OpCode.ConvF16 => ValueKind.F16,
			OpCode.ConvF32 => ValueKind.F32,
			OpCode.ConvF64 => ValueKind.F64,
			OpCode.ConvChar => ValueKind.Char,
			_ => ValueKind.Bool,
		};
		return KValueMath.Convert(value, target);
	}
}
