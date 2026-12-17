using System.Runtime.InteropServices;
using System.Text;
using Kern.Binding.Attributes;
using Kern.Lib.Ffi.Native;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Ffi;

/// <summary>Модуль <c>kern.ffi</c>: вызов функций из C/C++ библиотек и работа с памятью.</summary>
[KernModule("kern.ffi")]
public static unsafe class FfiModule
{
	[KernMember]
	public static string Version() => "0.2.0";

	/// <summary>Сохранить обратный вызов до явного close() после снятия регистрации у C-библиотеки.</summary>
	[KernMember]
	public static KernNativeCallback Callback(Interpreter interpreter, string signature, KValue function) =>
		new(interpreter, signature, function);

	/// <summary>Выделить обнулённый буфер; освобождается <c>ffi.free</c>.</summary>
	[KernMember]
	public static long Alloc(long size)
	{
		if (size <= 0)
			throw new KernPanic("ffi.alloc: размер должен быть положительным");
		void* pointer = NativeMemory.AllocZeroed((nuint)size);
		if (pointer is null)
			throw new KernPanic($"ffi.alloc: не удалось выделить {size} байт");
		return (long)pointer;
	}

	/// <summary>Освободить буфер, выделенный <c>ffi.alloc</c>.</summary>
	[KernMember]
	public static void Free(long pointer)
	{
		if (pointer == 0)
			return;
		NativeMemory.Free((void*)pointer);
	}

	[KernMember]
	public static void Copy(long destination, long source, long count)
	{
		if (count < 0)
			throw new KernPanic("ffi.copy: размер не может быть отрицательным");
		if (count == 0)
			return;
		ThrowIfNull(destination, "ffi.copy");
		ThrowIfNull(source, "ffi.copy");
		Buffer.MemoryCopy((void*)source, (void*)destination, count, count);
	}

	[KernMember]
	public static void Fill(long destination, long count, byte value)
	{
		if (count < 0)
			throw new KernPanic("ffi.fill: размер не может быть отрицательным");
		if (count == 0)
			return;
		ThrowIfNull(destination, "ffi.fill");
		new Span<byte>((void*)destination, checked((int)count)).Fill(value);
	}

	[KernMember]
	public static string ReadStr(long pointer)
	{
		ThrowIfNull(pointer, "ffi.read_str");
		return Marshal.PtrToStringUTF8((nint)pointer) ?? "";
	}

	[KernMember]
	public static string ReadStr(long pointer, long byteLength)
	{
		ThrowIfNull(pointer, "ffi.read_str");
		if (byteLength < 0)
			throw new KernPanic("ffi.read_str: длина не может быть отрицательной");
		if (byteLength == 0)
			return "";
		return Encoding.UTF8.GetString((byte*)pointer, checked((int)byteLength));
	}

	/// <summary>Записать UTF-8 строку с завершающим нулём; возвращает число байт без нуля.</summary>
	[KernMember]
	public static long WriteStr(long pointer, string text, long capacity)
	{
		ThrowIfNull(pointer, "ffi.write_str");
		if (capacity <= 0)
			throw new KernPanic("ffi.write_str: ёмкость должна быть положительной");
		int bytes = Encoding.UTF8.GetByteCount(text);
		if (bytes + 1 > capacity)
			throw new KernPanic(
				$"ffi.write_str: нужно {bytes + 1} байт, ёмкость {capacity}");
		Encoding.UTF8.GetBytes(text, new Span<byte>((void*)pointer, checked((int)capacity)));
		((byte*)pointer)[bytes] = 0;
		return bytes;
	}

	[KernMember]
	public static bool ReadBool(long pointer) => Marshal.ReadByte(Pointer(pointer, "ffi.read_bool")) != 0;

	[KernMember]
	public static sbyte ReadI8(long pointer) =>
		unchecked((sbyte)Marshal.ReadByte(Pointer(pointer, "ffi.read_i8")));

	[KernMember]
	public static short ReadI16(long pointer) => Marshal.ReadInt16(Pointer(pointer, "ffi.read_i16"));

	[KernMember]
	public static int ReadI32(long pointer) => Marshal.ReadInt32(Pointer(pointer, "ffi.read_i32"));

	[KernMember]
	public static long ReadI64(long pointer) => Marshal.ReadInt64(Pointer(pointer, "ffi.read_i64"));

	[KernMember]
	public static byte ReadU8(long pointer) => Marshal.ReadByte(Pointer(pointer, "ffi.read_u8"));

	[KernMember]
	public static ushort ReadU16(long pointer) =>
		unchecked((ushort)Marshal.ReadInt16(Pointer(pointer, "ffi.read_u16")));

	[KernMember]
	public static uint ReadU32(long pointer) =>
		unchecked((uint)Marshal.ReadInt32(Pointer(pointer, "ffi.read_u32")));

	[KernMember]
	public static ulong ReadU64(long pointer) =>
		unchecked((ulong)Marshal.ReadInt64(Pointer(pointer, "ffi.read_u64")));

	[KernMember]
	public static float ReadF32(long pointer) =>
		BitConverter.Int32BitsToSingle(Marshal.ReadInt32(Pointer(pointer, "ffi.read_f32")));

	[KernMember]
	public static double ReadF64(long pointer) =>
		BitConverter.Int64BitsToDouble(Marshal.ReadInt64(Pointer(pointer, "ffi.read_f64")));

	[KernMember]
	public static void WriteBool(long pointer, bool value) =>
		Marshal.WriteByte(Pointer(pointer, "ffi.write_bool"), value ? (byte)1 : (byte)0);

	[KernMember]
	public static void WriteI8(long pointer, sbyte value) =>
		Marshal.WriteByte(Pointer(pointer, "ffi.write_i8"), unchecked((byte)value));

	[KernMember]
	public static void WriteI16(long pointer, short value) =>
		Marshal.WriteInt16(Pointer(pointer, "ffi.write_i16"), value);

	[KernMember]
	public static void WriteI32(long pointer, int value) =>
		Marshal.WriteInt32(Pointer(pointer, "ffi.write_i32"), value);

	[KernMember]
	public static void WriteI64(long pointer, long value) =>
		Marshal.WriteInt64(Pointer(pointer, "ffi.write_i64"), value);

	[KernMember]
	public static void WriteU8(long pointer, byte value) =>
		Marshal.WriteByte(Pointer(pointer, "ffi.write_u8"), value);

	[KernMember]
	public static void WriteU16(long pointer, ushort value) =>
		Marshal.WriteInt16(Pointer(pointer, "ffi.write_u16"), unchecked((short)value));

	[KernMember]
	public static void WriteU32(long pointer, uint value) =>
		Marshal.WriteInt32(Pointer(pointer, "ffi.write_u32"), unchecked((int)value));

	[KernMember]
	public static void WriteU64(long pointer, ulong value) =>
		Marshal.WriteInt64(Pointer(pointer, "ffi.write_u64"), unchecked((long)value));

	[KernMember]
	public static void WriteF32(long pointer, float value) =>
		Marshal.WriteInt32(Pointer(pointer, "ffi.write_f32"), BitConverter.SingleToInt32Bits(value));

	[KernMember]
	public static void WriteF64(long pointer, double value) =>
		Marshal.WriteInt64(Pointer(pointer, "ffi.write_f64"), BitConverter.DoubleToInt64Bits(value));

	private static nint Pointer(long pointer, string operation) =>
		(nint)pointer == 0
			? throw new KernPanic($"{operation}: нулевой указатель")
			: (nint)pointer;

	private static void ThrowIfNull(long pointer, string operation)
	{
		if (pointer == 0)
			throw new KernPanic($"{operation}: нулевой указатель");
	}
}
