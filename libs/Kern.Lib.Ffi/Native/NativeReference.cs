using System.Runtime.InteropServices;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Ffi.Native;

internal readonly record struct NativeReference(nint Address, NativeKind Kind)
{
	public static NativeReference Create(KValue value, NativeKind kind, List<nint> allocated)
	{
		long bits = (kind, value.Kind) switch
		{
			(NativeKind.Bool, ValueKind.Bool) => value.AsBool ? 1 : 0,
			(NativeKind.I8, ValueKind.I8) or (NativeKind.I16, ValueKind.I16) or
			(NativeKind.I32, ValueKind.I32) or (NativeKind.I64, ValueKind.I64) => value.AsI64,
			(NativeKind.U8, ValueKind.U8) or (NativeKind.U16, ValueKind.U16) or
			(NativeKind.U32, ValueKind.U32) or (NativeKind.U64, ValueKind.U64) => unchecked((long)value.AsU64),
			(NativeKind.F32, ValueKind.F32) => BitConverter.SingleToInt32Bits((float)value.AsF64),
			(NativeKind.F64, ValueKind.F64) => BitConverter.DoubleToInt64Bits(value.AsF64),
			_ => throw new KernPanic($"ffi: ячейка для *{kind.ToString().ToLowerInvariant()} содержит {value.TypeName}"),
		};

		int size = kind switch
		{
			NativeKind.Bool or NativeKind.I8 or NativeKind.U8 => 1,
			NativeKind.I16 or NativeKind.U16 => 2,
			NativeKind.I32 or NativeKind.U32 or NativeKind.F32 => 4,
			_ => 8,
		};
		nint address = Marshal.AllocCoTaskMem(size);
		allocated.Add(address);
		switch (size)
		{
			case 1: Marshal.WriteByte(address, unchecked((byte)bits)); break;
			case 2: Marshal.WriteInt16(address, unchecked((short)bits)); break;
			case 4: Marshal.WriteInt32(address, unchecked((int)bits)); break;
			default: Marshal.WriteInt64(address, bits); break;
		}
		return new NativeReference(address, kind);
	}

	public KValue Read() => Kind switch
	{
		NativeKind.Bool => KValue.Bool(Marshal.ReadByte(Address) != 0),
		NativeKind.I8 => KValue.I8(unchecked((sbyte)Marshal.ReadByte(Address))),
		NativeKind.U8 => KValue.U8(Marshal.ReadByte(Address)),
		NativeKind.I16 => KValue.I16(Marshal.ReadInt16(Address)),
		NativeKind.U16 => KValue.U16(unchecked((ushort)Marshal.ReadInt16(Address))),
		NativeKind.I32 => KValue.I32(Marshal.ReadInt32(Address)),
		NativeKind.U32 => KValue.U32(unchecked((uint)Marshal.ReadInt32(Address))),
		NativeKind.I64 => KValue.I64(Marshal.ReadInt64(Address)),
		NativeKind.U64 => KValue.U64(unchecked((ulong)Marshal.ReadInt64(Address))),
		NativeKind.F32 => KValue.F32(BitConverter.Int32BitsToSingle(Marshal.ReadInt32(Address))),
		NativeKind.F64 => KValue.F64(BitConverter.Int64BitsToDouble(Marshal.ReadInt64(Address))),
		_ => throw new InvalidOperationException("ffi: неподдерживаемый тип ссылки"),
	};
}
