using Kern.Vm.Execution;

namespace Kern.Vm.Values;

internal sealed record KRange(KValue Start, KValue End, KValue Step, bool Inclusive)
{
	public KValue Sample => Start.Kind != ValueKind.Nil ? Start : End.Kind != ValueKind.Nil ? End : Step;

	private static decimal Number(KValue value)
	{
		if (value.IsUnsignedInteger)
			return value.AsU64;
		if (value.IsInteger || value.Kind == ValueKind.Char)
			return value.AsI64;
		try
		{
			return (decimal)value.AsF64;
		}
		catch (OverflowException)
		{
			throw new KernPanic("Число вне допустимых границ диапазона");
		}
	}

	public decimal Stride => Number(Step);

	public int Length()
	{
		if (Start.Kind == ValueKind.Nil || End.Kind == ValueKind.Nil)
			throw new KernPanic("Для длины и перебора диапазона нужны обе границы");
		var distance = (Number(End) - Number(Start)) / Stride;
		if (distance < 0)
			return 0;
		var length = Inclusive ? decimal.Floor(distance) + 1 : decimal.Ceiling(distance);
		if (length > int.MaxValue)
			throw new KernPanic("Длина диапазона не помещается в i32");
		return (int)length;
	}

	public bool Contains(KValue item)
	{
		var value = Number(item);
		var step = Stride;
		if (End.Kind != ValueKind.Nil)
		{
			var delta = Number(End) - value;
			if (delta == 0 ? !Inclusive : decimal.Sign(delta) != decimal.Sign(step))
				return false;
		}
		if (Start.Kind == ValueKind.Nil)
			return End.Kind == ValueKind.Nil || (Number(End) - value) % step == 0;
		var offset = value - Number(Start);
		return (offset == 0 || decimal.Sign(offset) == decimal.Sign(step)) && offset % step == 0;
	}

	public KValue At(int index)
	{
		var n = Number(Start) + index * Stride;
		return Start.Kind switch
		{
			ValueKind.Char => KValue.Char((char)(ushort)n),
			ValueKind.I8 => KValue.I8((sbyte)n),
			ValueKind.I16 => KValue.I16((short)n),
			ValueKind.I32 => KValue.I32((int)n),
			ValueKind.I64 => KValue.I64((long)n),
			ValueKind.U8 => KValue.U8((byte)n),
			ValueKind.U16 => KValue.U16((ushort)n),
			ValueKind.U32 => KValue.U32((uint)n),
			ValueKind.U64 => KValue.U64((ulong)n),
			ValueKind.F16 => KValue.F16((Half)(double)n),
			ValueKind.F32 => KValue.F32((float)n),
			_ => KValue.F64((double)n)
		};
	}
}
