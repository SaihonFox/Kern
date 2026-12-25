using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Kern.Binding.Attributes;
using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Lib.Ffi.Native;

/// <summary>
/// Раскладка C-структуры (<c>native_struct</c>): имена и смещения полей, размер,
/// выравнивание и сгенерированный CLR-тип для P/Invoke-вызова.
/// </summary>
[KernType("native_struct")]
public sealed class KernNativeStruct
{
	private readonly NativeStructField[] _fields;
	private readonly Dictionary<string, NativeStructField> _byName;

	internal KernNativeStruct(
		string name,
		NativeStructField[] fields,
		int size,
		int align,
		int pack,
		Type clrType)
	{
		Name = name;
		_fields = fields;
		_byName = fields.ToDictionary(field => field.Name, StringComparer.Ordinal);
		Size = size;
		Align = align;
		Pack = pack;
		ClrType = clrType;
	}

	public string Name { get; }

	public int Size { get; }

	public int Align { get; }

	internal int Pack { get; }

	internal Type ClrType { get; }

	internal IReadOnlyList<NativeStructField> Fields => _fields;

	public static KernNativeStruct Create(
		KernNativeLib library,
		string name,
		string layout,
		int pack)
	{
		ArgumentNullException.ThrowIfNull(library);
		if (!IsIdentifier(name))
			throw new KernPanic($"ffi: неверное имя структуры '{name}'");
		if (library.HasStruct(name))
			throw new KernPanic($"ffi: структура '{name}' уже объявлена в библиотеке '{library.Name}'");
		if (pack is not (0 or 1 or 2 or 4 or 8 or 16))
			throw new KernPanic("ffi: pack должен быть 0, 1, 2, 4, 8 или 16");

		List<NativeStructField> fields = ParseFields(layout, library, pack, out int size, out int align);
		Type clrType = NativeStructTypeBuilder.Build(name, fields, size, pack);
		foreach (NativeStructField field in fields)
		{
			if (field.Type.Kind == NativeKind.Array)
			{
				field.Elements = [.. Enumerable.Range(0, field.Type.FixedLength)
					.Select(index => clrType.GetField($"{field.Name}_{index}")
						?? throw new KernPanic($"ffi: не создано поле '{field.Name}[{index}]'"))];
				continue;
			}

			field.Info = clrType.GetField(field.Name)
				?? throw new KernPanic($"ffi: не создано поле '{field.Name}'");
		}

		var structure = new KernNativeStruct(name, [.. fields], size, align, pack, clrType)
		{
			Types = library.Types,
		};
		library.RegisterStruct(structure);
		return structure;
	}

	internal TypeFactory? Types { get; private init; }

	private KDict NewDictionary() => new(Types?.Prim(PrimKind.Str), Types?.Prim(PrimKind.Object));

	/// <summary>Привести значение к словарю структуры: проверить поля и заполнить пропуски.</summary>
	public KValue Normalize(KValue value)
	{
		KValue source = value.Ref is KObject instance ? KValue.Obj(FromKObject(instance)) : value;
		if (source.Ref is KDict dictionary)
		{
			var result = NewDictionary();
			foreach (NativeStructField field in _fields)
				result.Set(
					KValue.Str(field.Name),
					NormalizeField(FieldValue(dictionary, field), field.Type, field.Name));
			foreach (var pair in dictionary.Items)
				if (pair.Key.Kind != ValueKind.Str || !_byName.ContainsKey(pair.Key.AsStr))
					throw new KernPanic($"ffi: у структуры '{Name}' нет поля '{pair.Key}'");
			return KValue.Obj(result);
		}

		if (NativeSequence.TryGetCount(source, out int count))
		{
			if (count != _fields.Length)
				throw new KernPanic(
					$"ffi: структура '{Name}' ожидает {_fields.Length} значений, передано {count}");
			var result = NewDictionary();
			for (var index = 0; index < _fields.Length; index++)
				result.Set(
					KValue.Str(_fields[index].Name),
					NormalizeField(NativeSequence.Get(source, index), _fields[index].Type, _fields[index].Name));
			return KValue.Obj(result);
		}

		throw new KernPanic(
			$"ffi: структура '{Name}' ожидает dict, list или unit, получено {value.TypeName}");
	}

	internal KValue Default()
	{
		var result = NewDictionary();
		foreach (NativeStructField field in _fields)
			result.Set(KValue.Str(field.Name), NativeMarshal.Default(field.Type));
		return KValue.Obj(result);
	}

	internal object ToClr(KValue value)
	{
		KValue source = value.Ref is KObject instance ? KValue.Obj(FromKObject(instance)) : value;
		if (source.Ref is not KDict dictionary)
			throw new KernPanic(
				$"ffi: структура '{Name}' ожидает dict или unit, получено {value.TypeName}");

		object boxed = Activator.CreateInstance(ClrType)
			?? throw new KernPanic($"ffi: не удалось создать CLR-структуру '{Name}'");
		foreach (NativeStructField field in _fields)
		{
			KValue item = FieldValue(dictionary, field);
			if (field.Type.Kind == NativeKind.Array)
			{
				int count = NativeSequence.RequireCount(
					item, $"поле '{field.Name}' структуры '{Name}'");
				if (count != field.Type.FixedLength)
					throw new KernPanic(
						$"ffi: поле '{field.Name}' структуры '{Name}' ожидает {field.Type.FixedLength} элементов, передано {count}");
				for (var index = 0; index < count; index++)
					field.Elements![index].SetValue(
						boxed,
						ToFieldClr(NativeSequence.Get(item, index), field.Type.Element!));
				continue;
			}

			field.Info!.SetValue(boxed, ToFieldClr(item, field.Type));
		}

		return boxed;
	}

	internal KValue FromClr(object value)
	{
		var result = NewDictionary();
		foreach (NativeStructField field in _fields)
		{
			if (field.Type.Kind == NativeKind.Array)
			{
				var list = new KList(null);
				for (var index = 0; index < field.Elements!.Length; index++)
					list.Add(FromFieldClr(field.Elements[index].GetValue(value), field.Type.Element!));
				result.Set(KValue.Str(field.Name), KValue.Obj(list));
				continue;
			}

			result.Set(
				KValue.Str(field.Name),
				FromFieldClr(field.Info!.GetValue(value), field.Type));
		}

		return KValue.Obj(result);
	}

	internal void WriteTo(nint pointer, KValue value) =>
		Marshal.StructureToPtr(ToClr(value), pointer, fDeleteOld: false);

	internal KValue ReadFrom(nint pointer)
	{
		object boxed = Marshal.PtrToStructure(pointer, ClrType)
			?? throw new KernPanic($"ffi: не удалось прочитать структуру '{Name}' из памяти");
		return FromClr(boxed);
	}

	/// <summary>Записать изменения из памяти обратно в исходный dict или изменяемый unit.</summary>
	internal KValue UpdateFrom(nint pointer, KValue original)
	{
		KValue updated = ReadFrom(pointer);
		if (original.Ref is KDict target && updated.Ref is KDict source)
		{
			foreach (NativeStructField field in _fields)
				if (source.TryGet(KValue.Str(field.Name), out KValue value))
					target.Set(KValue.Str(field.Name), value);
			return original;
		}

		if (original.Ref is KObject instance && updated.Ref is KDict updatedDict)
		{
			if (!instance.IsImmutable)
			{
				foreach (FieldDef field in instance.Type.Definition.Fields)
					if (_byName.ContainsKey(field.Name) &&
						updatedDict.TryGet(KValue.Str(field.Name), out KValue value))
						instance.SetField(field.Slot, value);
			}
			return original;
		}

		return updated;
	}

	private KValue FieldValue(KDict dictionary, NativeStructField field) =>
		dictionary.TryGet(KValue.Str(field.Name), out KValue value)
			? value
			: NativeMarshal.Default(field.Type);

	private KValue NormalizeField(KValue value, NativeType type, string name) => type.Kind switch
	{
		NativeKind.Struct => type.Structure!.Normalize(value),
		NativeKind.Array => NormalizeArray(value, type, name),
		_ => value.IsNilOrNone ? NativeMarshal.Default(type) : value,
	};

	private KValue NormalizeArray(KValue value, NativeType type, string name)
	{
		int count = NativeSequence.RequireCount(value, $"поле '{name}' структуры '{Name}'");
		if (count != type.FixedLength)
			throw new KernPanic(
				$"ffi: поле '{name}' структуры '{Name}' ожидает {type.FixedLength} элементов, передано {count}");
		var list = new KList(null);
		for (var index = 0; index < count; index++)
			list.Add(NormalizeField(
				NativeSequence.Get(value, index), type.Element!, $"{name}[{index}]"));
		return KValue.Obj(list);
	}

	private static object ToFieldClr(KValue value, NativeType type) => type.Kind switch
	{
		NativeKind.Struct => type.Structure!.ToClr(value),
		_ => NativeMarshal.ToNative(value, type),
	};

	private static KValue FromFieldClr(object? value, NativeType type) => type.Kind switch
	{
		NativeKind.Struct => type.Structure!.FromClr(value!),
		_ => NativeMarshal.FromNative(value, type),
	};

	private KValue FromKObject(KObject instance)
	{
		var result = NewDictionary();
		foreach (FieldDef field in instance.Type.Definition.Fields)
			if (_byName.ContainsKey(field.Name))
				result.Set(KValue.Str(field.Name), instance.GetField(field.Slot));
		foreach (NativeStructField field in _fields)
			if (!result.TryGet(KValue.Str(field.Name), out _))
				result.Set(KValue.Str(field.Name), NativeMarshal.Default(field.Type));
		return KValue.Obj(result);
	}

	private static List<NativeStructField> ParseFields(
		string layout,
		KernNativeLib library,
		int pack,
		out int size,
		out int align)
	{
		if (string.IsNullOrWhiteSpace(layout))
			throw new KernPanic("ffi: раскладка структуры не может быть пустой");

		var fields = new List<NativeStructField>();
		var names = new HashSet<string>(StringComparer.Ordinal);
		var offset = 0;
		var maxAlign = 1;
		foreach (string part in layout.Split(','))
		{
			string text = part.Trim();
			if (text.Length == 0)
				throw new KernPanic("ffi: пустое поле в раскладке структуры");
			(string typeText, string fieldName) = SplitField(text);
			if (!IsIdentifier(fieldName))
				throw new KernPanic($"ffi: неверное имя поля структуры '{fieldName}'");
			if (!names.Add(fieldName))
				throw new KernPanic($"ffi: поле '{fieldName}' объявлено дважды");

			NativeType type = ParseFieldType(typeText, library);
			int natural = type.AlignOf();
			int fieldAlign = pack > 0 ? System.Math.Min(natural, pack) : natural;
			offset = AlignUp(offset, fieldAlign);
			fields.Add(new NativeStructField(fieldName, type, offset));
			offset += type.SizeOf();
			maxAlign = System.Math.Max(maxAlign, fieldAlign);
		}

		size = AlignUp(offset, maxAlign);
		align = maxAlign;
		return fields;
	}

	private static (string Type, string Name) SplitField(string text)
	{
		int split = text.LastIndexOfAny([' ', '\t']);
		if (split <= 0 || split == text.Length - 1)
			throw new KernPanic($"ffi: поле '{text}' должно иметь вид 'тип имя'");
		string type = text[..split].Trim();
		string name = text[(split + 1)..].Trim();
		if (type.Length == 0 || name.Length == 0)
			throw new KernPanic($"ffi: поле '{text}' должно иметь вид 'тип имя'");
		return (type, name);
	}

	private static NativeType ParseFieldType(string text, KernNativeLib library)
	{
		string baseText = text;
		var length = 0;
		int open = text.IndexOf('[');
		if (open >= 0)
		{
			if (!text.EndsWith(']'))
				throw new KernPanic($"ffi: неверная длина массива в поле '{text}'");
			string lengthText = text[(open + 1)..^1].Trim();
			if (!int.TryParse(lengthText, NumberStyles.None, CultureInfo.InvariantCulture, out length) ||
				length <= 0)
				throw new KernPanic($"ffi: неверная длина массива в поле '{text}'");
			baseText = text[..open].Trim();
		}

		NativeType baseType;
		if (NativeType.TryPrimitive(baseText, out NativeKind kind))
		{
			if (kind is NativeKind.Void or NativeKind.Str)
				throw new KernPanic($"ffi: тип '{baseText}' недопустим в поле структуры");
			baseType = NativeType.Primitive(kind);
		}
		else if (library.TryGetStruct(baseText, out KernNativeStruct? structure))
		{
			baseType = NativeType.Struct(structure);
		}
		else
		{
			throw new KernPanic(
				$"ffi: неизвестный тип поля '{baseText}'; объявите вложенную структуру раньше");
		}

		return length > 0 ? NativeType.Array(baseType, length) : baseType;
	}

	private static int AlignUp(int value, int alignment) =>
		(value + alignment - 1) / alignment * alignment;

	private static bool IsIdentifier(string text)
	{
		if (text.Length == 0 || (!char.IsLetter(text[0]) && text[0] != '_'))
			return false;
		foreach (char character in text)
			if (!char.IsLetterOrDigit(character) && character != '_')
				return false;
		return true;
	}
}

/// <summary>Поле раскладки: имя, тип, смещение и CLR-доступ.</summary>
internal sealed class NativeStructField(string name, NativeType type, int offset)
{
	public string Name { get; } = name;

	public NativeType Type { get; } = type;

	public int Offset { get; } = offset;

	public FieldInfo? Info { get; set; }

	/// <summary>CLR-поля встроенного массива (для поля-массива).</summary>
	public FieldInfo[]? Elements { get; set; }
}

/// <summary>Члены типа <c>native_struct</c>.</summary>
[KernType("native_struct")]
public static class NativeStructApi
{
	[KernProperty]
	public static string Name(KNativeBox self) => Require(self).Name;

	[KernProperty]
	public static long Size(KNativeBox self) => Require(self).Size;

	[KernProperty]
	public static long Align(KNativeBox self) => Require(self).Align;

	[KernProperty]
	[KernReturn("list<str>")]
	public static KValue Fields(KNativeBox self)
	{
		KernNativeStruct structure = Require(self);
		return KValue.Obj(new KList(
			structure.Types?.Prim(PrimKind.Str),
			[.. structure.Fields.Select(field => KValue.Str(field.Name))]));
	}

	/// <summary>Смещение поля в байтах; неизвестное поле — panic.</summary>
	[KernMember]
	public static long Offset(KNativeBox self, string field)
	{
		KernNativeStruct structure = Require(self);
		foreach (NativeStructField candidate in structure.Fields)
			if (candidate.Name == field)
				return candidate.Offset;
		throw new KernPanic($"ffi: у структуры '{structure.Name}' нет поля '{field}'");
	}

	/// <summary>
	/// Создать значение структуры: <c>point.new(&lt;object&gt;[3.0, 4.0])</c> или
	/// <c>point.new(["x": 3.0, "y": 4.0])</c>. Результат — <c>dict&lt;str, object&gt;</c>.
	/// </summary>
	[KernMember]
	[KernReturn("dict<str, object>")]
	public static KValue New(KNativeBox self, KValue values) => Require(self).Normalize(values);

	/// <summary>Прочитать структуру из памяти по адресу: <c>point.read(pointer)</c>.</summary>
	[KernMember]
	[KernReturn("dict<str, object>")]
	public static KValue Read(KNativeBox self, long pointer) =>
		Require(self).ReadFrom(Pointer(pointer, "native_struct.read"));

	/// <summary>Записать структуру в память по адресу: <c>point.write(pointer, value)</c>.</summary>
	[KernMember]
	public static void Write(KNativeBox self, long pointer, KValue value) =>
		Require(self).WriteTo(Pointer(pointer, "native_struct.write"), value);

	private static nint Pointer(long pointer, string operation) =>
		(nint)pointer == 0
			? throw new KernPanic($"{operation}: нулевой указатель")
			: (nint)pointer;

	internal static KernNativeStruct Require(KNativeBox self) => self.Value switch
	{
		KernNativeStruct structure => structure,
		_ => throw new KernPanic(
			$"native_struct: ожидалась структура, получено {self.Value.GetType().Name}"),
	};
}
