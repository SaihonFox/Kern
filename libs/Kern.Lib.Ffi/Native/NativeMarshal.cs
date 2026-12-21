using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Kern.Binding.Marshalling;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Ffi.Native;

/// <summary>Преобразование значений Kern и CLR для FFI-вызовов.</summary>
internal static class NativeMarshal
{
	private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

	public static object ToNative(KValue value, NativeType type, List<nint>? allocations = null)
	{
		switch (type.Kind)
		{
			case NativeKind.Bool:
				return (byte)(value.Kind == ValueKind.Bool
					? (value.AsBool ? 1 : 0)
					: value.IsNilOrNone
						? 0
						: value.AsI64 != 0 ? 1 : 0);
			case NativeKind.I8:
				return (sbyte)ConvertNumber(value, typeof(sbyte), "i8");
			case NativeKind.I16:
				return (short)ConvertNumber(value, typeof(short), "i16");
			case NativeKind.I32:
				return (int)ConvertNumber(value, typeof(int), "i32");
			case NativeKind.I64:
				return (long)ConvertNumber(value, typeof(long), "i64");
			case NativeKind.U8:
				return (byte)ConvertNumber(value, typeof(byte), "u8");
			case NativeKind.U16:
				return (ushort)ConvertNumber(value, typeof(ushort), "u16");
			case NativeKind.U32:
				return (uint)ConvertNumber(value, typeof(uint), "u32");
			case NativeKind.U64:
				return (ulong)ConvertNumber(value, typeof(ulong), "u64");
			case NativeKind.F32:
				return (float)ConvertNumber(value, typeof(float), "f32");
			case NativeKind.F64:
				return (double)ConvertNumber(value, typeof(double), "f64");
			case NativeKind.Ptr:
				return ToPointer(value);
			case NativeKind.Str:
				return ToStringPointer(value, allocations);
			case NativeKind.Struct:
				return type.Structure!.ToClr(value);
			default:
				throw new KernPanic($"ffi: тип '{type.Describe()}' нельзя передать как значение");
		}
	}

	public static KValue FromNative(object? raw, NativeType type)
	{
		switch (type.Kind)
		{
			case NativeKind.Void:
				return KValue.Nil;
			case NativeKind.Bool:
				return KValue.Bool(Convert.ToByte(raw ?? (byte)0, Invariant) != 0);
			case NativeKind.I8:
				return KValue.I8((sbyte)raw!);
			case NativeKind.I16:
				return KValue.I16((short)raw!);
			case NativeKind.I32:
				return KValue.I32((int)raw!);
			case NativeKind.I64:
				return KValue.I64((long)raw!);
			case NativeKind.U8:
				return KValue.U8((byte)raw!);
			case NativeKind.U16:
				return KValue.U16((ushort)raw!);
			case NativeKind.U32:
				return KValue.U32((uint)raw!);
			case NativeKind.U64:
				return KValue.U64((ulong)raw!);
			case NativeKind.F32:
				return KValue.F32((float)raw!);
			case NativeKind.F64:
				return KValue.F64((double)raw!);
			case NativeKind.Ptr:
				return KValue.I64(unchecked((long)(nint)raw!));
			case NativeKind.Str:
				return raw is nint pointer && pointer != 0
					? KValue.Str(Marshal.PtrToStringUTF8(pointer) ?? "")
					: KValue.Nil;
			case NativeKind.Struct:
				return type.Structure!.FromClr(raw!);
			case NativeKind.Array when type.FixedLength > 0:
				// Копируем до освобождения временных аргументов: указатель может ссылаться на один из них.
				if (raw is not nint address || address == 0)
					return KValue.Nil;
				NativeType element = type.Element!;
				int size = element.SizeOf();
				var copy = new KList(null);
				for (int index = 0; index < type.FixedLength; index++)
					copy.Add(ReadElement(address + index * size, element));
				return KValue.Obj(copy);
			default:
				throw new KernPanic($"ffi: тип '{type.Describe()}' нельзя вернуть как значение");
		}
	}

	public static void WriteElement(nint pointer, NativeType type, KValue value)
	{
		switch (type.Kind)
		{
			case NativeKind.Bool:
				Marshal.WriteByte(pointer, value.Kind == ValueKind.Bool
					? value.AsBool ? (byte)1 : (byte)0
					: value.IsNilOrNone ? (byte)0 : value.AsI64 != 0 ? (byte)1 : (byte)0);
				break;
			case NativeKind.I8:
				Marshal.WriteByte(pointer, unchecked((byte)(sbyte)ConvertNumber(value, typeof(sbyte), "i8")));
				break;
			case NativeKind.U8:
				Marshal.WriteByte(pointer, (byte)ConvertNumber(value, typeof(byte), "u8"));
				break;
			case NativeKind.I16:
				Marshal.WriteInt16(pointer, (short)ConvertNumber(value, typeof(short), "i16"));
				break;
			case NativeKind.U16:
				Marshal.WriteInt16(pointer, unchecked((short)(ushort)ConvertNumber(value, typeof(ushort), "u16")));
				break;
			case NativeKind.I32:
				Marshal.WriteInt32(pointer, (int)ConvertNumber(value, typeof(int), "i32"));
				break;
			case NativeKind.U32:
				Marshal.WriteInt32(pointer, unchecked((int)(uint)ConvertNumber(value, typeof(uint), "u32")));
				break;
			case NativeKind.F32:
				Marshal.WriteInt32(
					pointer,
					BitConverter.SingleToInt32Bits((float)ConvertNumber(value, typeof(float), "f32")));
				break;
			case NativeKind.I64:
				Marshal.WriteInt64(pointer, (long)ConvertNumber(value, typeof(long), "i64"));
				break;
			case NativeKind.U64:
				Marshal.WriteInt64(pointer, unchecked((long)(ulong)ConvertNumber(value, typeof(ulong), "u64")));
				break;
			case NativeKind.F64:
				Marshal.WriteInt64(
					pointer,
					BitConverter.DoubleToInt64Bits((double)ConvertNumber(value, typeof(double), "f64")));
				break;
			case NativeKind.Ptr:
				Marshal.WriteIntPtr(pointer, ToPointer(value));
				break;
			case NativeKind.Struct:
				type.Structure!.WriteTo(pointer, value);
				break;
			default:
				throw new KernPanic($"ffi: элемент массива типа '{type.Describe()}' не поддержан");
		}
	}

	public static KValue ReadElement(nint pointer, NativeType type) => type.Kind switch
	{
		NativeKind.Bool => KValue.Bool(Marshal.ReadByte(pointer) != 0),
		NativeKind.I8 => KValue.I8(unchecked((sbyte)Marshal.ReadByte(pointer))),
		NativeKind.U8 => KValue.U8(Marshal.ReadByte(pointer)),
		NativeKind.I16 => KValue.I16(Marshal.ReadInt16(pointer)),
		NativeKind.U16 => KValue.U16(unchecked((ushort)Marshal.ReadInt16(pointer))),
		NativeKind.I32 => KValue.I32(Marshal.ReadInt32(pointer)),
		NativeKind.U32 => KValue.U32(unchecked((uint)Marshal.ReadInt32(pointer))),
		NativeKind.I64 => KValue.I64(Marshal.ReadInt64(pointer)),
		NativeKind.U64 => KValue.U64(unchecked((ulong)Marshal.ReadInt64(pointer))),
		NativeKind.F32 => KValue.F32(BitConverter.Int32BitsToSingle(Marshal.ReadInt32(pointer))),
		NativeKind.F64 => KValue.F64(BitConverter.Int64BitsToDouble(Marshal.ReadInt64(pointer))),
		NativeKind.Ptr => KValue.I64(Marshal.ReadIntPtr(pointer)),
		NativeKind.Struct => type.Structure!.ReadFrom(pointer),
		_ => throw new KernPanic($"ffi: элемент массива типа '{type.Describe()}' не поддержан"),
	};

	public static KValue Default(NativeType type)
	{
		switch (type.Kind)
		{
			case NativeKind.Void:
				return KValue.Nil;
			case NativeKind.Bool:
				return KValue.Bool(false);
			case NativeKind.I8:
				return KValue.I8(0);
			case NativeKind.I16:
				return KValue.I16(0);
			case NativeKind.I32:
				return KValue.I32(0);
			case NativeKind.I64:
				return KValue.I64(0);
			case NativeKind.U8:
				return KValue.U8(0);
			case NativeKind.U16:
				return KValue.U16(0);
			case NativeKind.U32:
				return KValue.U32(0);
			case NativeKind.U64:
				return KValue.U64(0);
			case NativeKind.F32:
				return KValue.F32(0);
			case NativeKind.F64:
				return KValue.F64(0);
			case NativeKind.Ptr:
				return KValue.I64(0);
			case NativeKind.Str:
				return KValue.Nil;
			case NativeKind.Struct:
				return type.Structure!.Default();
			case NativeKind.Array:
			{
				var list = new KList(null);
				for (var index = 0; index < type.FixedLength; index++)
					list.Add(Default(type.Element!));
				return KValue.Obj(list);
			}
			default:
				return KValue.Nil;
		}
	}

	public static nint ToPointer(KValue value)
	{
		if (value.IsNilOrNone)
			return 0;
		if (!value.IsInteger)
			throw new KernPanic($"ffi: аргумент ptr должен быть целым числом или nil, получено {value.TypeName}");
		return unchecked((nint)value.AsU64);
	}

	private static nint ToStringPointer(KValue value, List<nint>? allocations)
	{
		if (value.IsNilOrNone)
			return 0;
		string text = value.Kind == ValueKind.Str
			? value.AsStr
			: value.Kind == ValueKind.Char
				? value.AsChar.ToString()
				: Convert.ToString(KMarshal.ToObject(value), Invariant) ?? "";
		if (allocations is null)
			throw new KernPanic("ffi: строка допустима только как аргумент функции");
		// Буфер освобождается Marshal.FreeHGlobal в NativeCallContext.Dispose,
		// поэтому выделяем его тем же аллокатором (HGlobal, не CoTaskMem).
		byte[] utf8 = Encoding.UTF8.GetBytes(text);
		nint pointer = Marshal.AllocHGlobal(utf8.Length + 1);
		Marshal.Copy(utf8, 0, pointer, utf8.Length);
		Marshal.WriteByte(pointer, utf8.Length, 0);
		allocations.Add(pointer);
		return pointer;
	}

	private static object ConvertNumber(KValue value, Type target, string name)
	{
		object? raw = value.IsNilOrNone ? 0 : KMarshal.ToObject(value);
		try
		{
			return Convert.ChangeType(raw ?? 0, target, Invariant)!;
		}
		catch (Exception exception) when (
			exception is InvalidCastException or FormatException or OverflowException)
		{
			throw new KernPanic(
				$"ffi: значение '{raw}' нельзя привести к {name}: {exception.Message}");
		}
	}
}
