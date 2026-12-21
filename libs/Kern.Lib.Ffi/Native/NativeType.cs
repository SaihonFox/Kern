using Kern.Vm.Execution;

namespace Kern.Lib.Ffi.Native;

/// <summary>Вид FFI-типа в сигнатуре C-функции или в раскладке структуры.</summary>
internal enum NativeKind
{
	Void,
	Bool,
	I8,
	I16,
	I32,
	I64,
	U8,
	U16,
	U32,
	U64,
	F32,
	F64,
	Ptr,
	Str,
	Struct,
	Array,
	Callback,
}

/// <summary>
/// FFI-тип: примитив, структура, массив или функция-обратный вызов.
/// Массив в параметре функции — указатель на первый элемент; в поле структуры —
/// встроенный массив фиксированной длины (<see cref="FixedLength"/>).
/// </summary>
internal sealed class NativeType
{
	private NativeType(
		NativeKind kind,
		KernNativeStruct? structure = null,
		NativeType? element = null,
		NativeSignature? callback = null,
		int fixedLength = 0)
	{
		Kind = kind;
		Structure = structure;
		Element = element;
		CallbackSignature = callback;
		FixedLength = fixedLength;
	}

	public NativeKind Kind { get; }

	/// <summary>Раскладка для <see cref="NativeKind.Struct"/>.</summary>
	public KernNativeStruct? Structure { get; }

	/// <summary>Тип элемента для <see cref="NativeKind.Array"/>.</summary>
	public NativeType? Element { get; }

	/// <summary>Сигнатура для <see cref="NativeKind.Callback"/>.</summary>
	public NativeSignature? CallbackSignature { get; }

	/// <summary>Число элементов в поле структуры или возвращаемом буфере. 0 — параметр без длины.</summary>
	public int FixedLength { get; }

	public bool IsPrimitive =>
		Kind is not (NativeKind.Struct or NativeKind.Array or NativeKind.Callback);

	public static NativeType Primitive(NativeKind kind)
	{
		if (kind is NativeKind.Struct or NativeKind.Array or NativeKind.Callback)
			throw new ArgumentOutOfRangeException(nameof(kind), "для составного типа используйте фабрику");
		return new NativeType(kind);
	}

	/// <summary>Имя примитива из сигнатуры или раскладки структуры.</summary>
	public static bool TryPrimitive(string name, out NativeKind kind)
	{
		kind = name switch
		{
			"void" => NativeKind.Void,
			"bool" => NativeKind.Bool,
			"i8" => NativeKind.I8,
			"i16" => NativeKind.I16,
			"i32" => NativeKind.I32,
			"i64" => NativeKind.I64,
			"u8" => NativeKind.U8,
			"u16" => NativeKind.U16,
			"u32" => NativeKind.U32,
			"u64" => NativeKind.U64,
			"f32" => NativeKind.F32,
			"f64" => NativeKind.F64,
			"ptr" => NativeKind.Ptr,
			"str" => NativeKind.Str,
			_ => (NativeKind)(-1),
		};
		return (int)kind >= 0;
	}

	public static NativeType Struct(KernNativeStruct structure) =>
		new(NativeKind.Struct, structure: structure ?? throw new ArgumentNullException(nameof(structure)));

	public static NativeType Array(NativeType element, int fixedLength = 0)
	{
		ArgumentNullException.ThrowIfNull(element);
		if (element.Kind is NativeKind.Void or NativeKind.Array or NativeKind.Callback)
			throw new KernPanic("ffi: элементом массива может быть примитив или структура");
		if (fixedLength < 0)
			throw new KernPanic("ffi: длина встроенного массива не может быть отрицательной");
		return new NativeType(NativeKind.Array, element: element, fixedLength: fixedLength);
	}

	public static NativeType Callback(NativeSignature signature) =>
		new(NativeKind.Callback, callback: signature ?? throw new ArgumentNullException(nameof(signature)));

	/// <summary>CLR-тип, которым значение представляется в P/Invoke-вызове.</summary>
	public Type Clr => Kind switch
	{
		NativeKind.Void => typeof(void),
		NativeKind.Bool => typeof(byte),
		NativeKind.I8 => typeof(sbyte),
		NativeKind.I16 => typeof(short),
		NativeKind.I32 => typeof(int),
		NativeKind.I64 => typeof(long),
		NativeKind.U8 => typeof(byte),
		NativeKind.U16 => typeof(ushort),
		NativeKind.U32 => typeof(uint),
		NativeKind.U64 => typeof(ulong),
		NativeKind.F32 => typeof(float),
		NativeKind.F64 => typeof(double),
		NativeKind.Struct => Structure!.ClrType,
		NativeKind.Array or NativeKind.Callback or NativeKind.Ptr or NativeKind.Str => typeof(nint),
		_ => typeof(void),
	};

	/// <summary>Размер значения в байтах (для массивов — всего встроенного массива).</summary>
	public int SizeOf() => Kind switch
	{
		NativeKind.Bool or NativeKind.I8 or NativeKind.U8 => 1,
		NativeKind.I16 or NativeKind.U16 => 2,
		NativeKind.I32 or NativeKind.U32 or NativeKind.F32 => 4,
		NativeKind.I64 or NativeKind.U64 or NativeKind.F64 => 8,
		NativeKind.Ptr or NativeKind.Str or NativeKind.Callback => IntPtr.Size,
		NativeKind.Struct => Structure!.Size,
		NativeKind.Array => Element!.SizeOf() * FixedLength,
		_ => 0,
	};

	/// <summary>Естественное выравнивание значения в байтах.</summary>
	public int AlignOf() => Kind switch
	{
		NativeKind.Bool or NativeKind.I8 or NativeKind.U8 => 1,
		NativeKind.I16 or NativeKind.U16 => 2,
		NativeKind.I32 or NativeKind.U32 or NativeKind.F32 => 4,
		NativeKind.I64 or NativeKind.U64 or NativeKind.F64 => 8,
		NativeKind.Ptr or NativeKind.Str or NativeKind.Callback => IntPtr.Size,
		NativeKind.Struct => Structure!.Align,
		NativeKind.Array => Element!.AlignOf(),
		_ => 1,
	};

	public string Describe() => Kind switch
	{
		NativeKind.Void => "void",
		NativeKind.Bool => "bool",
		NativeKind.I8 => "i8",
		NativeKind.I16 => "i16",
		NativeKind.I32 => "i32",
		NativeKind.I64 => "i64",
		NativeKind.U8 => "u8",
		NativeKind.U16 => "u16",
		NativeKind.U32 => "u32",
		NativeKind.U64 => "u64",
		NativeKind.F32 => "f32",
		NativeKind.F64 => "f64",
		NativeKind.Ptr => "ptr",
		NativeKind.Str => "str",
		NativeKind.Struct => Structure!.Name,
		NativeKind.Array => FixedLength > 0
			? $"{Element!.Describe()}[{FixedLength}]"
			: $"[{Element!.Describe()}]",
		NativeKind.Callback => DescribeCallback(),
		_ => "?",
	};

	public override string ToString() => Describe();

	private string DescribeCallback()
	{
		NativeSignature signature = CallbackSignature!;
		string parameters = string.Join(", ", signature.Params.Select(parameter => parameter.Describe()));
		return signature.Return.Kind == NativeKind.Void
			? $"{signature.Prefix}fn({parameters})"
			: $"{signature.Prefix}fn({parameters})->{signature.Return.Describe()}";
	}
}

/// <summary>Параметр сигнатуры: тип и признак передачи по указателю (<c>*T</c>).</summary>
internal sealed record NativeParameter(NativeType Type, bool ByReference)
{
	public Type Clr => ByReference ? typeof(nint) : Type.Clr;

	public string Describe() => (ByReference ? "*" : "") + Type.Describe();
}
