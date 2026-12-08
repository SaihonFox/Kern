using System.Globalization;
using System.Text.Json;
using Kern.Binding.Values;
using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Config;

internal readonly record struct ConfigSetting(KValue Value, bool IsText = false)
{
	internal static KResult<KValue, string> ParseJson(string text)
	{
		try
		{
			using var document = JsonDocument.Parse(text);
			return KResult<KValue, string>.Success(ReadJson(document.RootElement));
		}
		catch (JsonException failure)
		{
			return KResult<KValue, string>.Failure($"config: {failure.Message}");
		}
	}

	private static KValue ReadJson(JsonElement element)
	{
		if (element.ValueKind == JsonValueKind.Object)
		{
			var fields = new KDict();
			foreach (JsonProperty property in element.EnumerateObject())
				fields.Set(KValue.Str(property.Name), ReadJson(property.Value));
			return KValue.Obj(fields);
		}

		return element.ValueKind switch
		{
			JsonValueKind.Array => KValue.Obj(new KList(items: element.EnumerateArray().Select(ReadJson))),
			JsonValueKind.String => KValue.Str(element.GetString()!),
			JsonValueKind.True or JsonValueKind.False => KValue.Bool(element.GetBoolean()),
			JsonValueKind.Number when element.TryGetInt64(out long signed) => KValue.I64(signed),
			JsonValueKind.Number when element.TryGetUInt64(out ulong unsigned) => KValue.U64(unsigned),
			JsonValueKind.Number => KValue.F64(element.GetDouble()),
			_ => KValue.Nil,
		};
	}

	internal static void Flatten(KDict source, string prefix, Dictionary<string, ConfigSetting> target)
	{
		foreach (var pair in source.Items)
		{
			if (pair.Key.Kind != ValueKind.Str)
				continue;
			string path = prefix + pair.Key.AsStr;
			target[path] = new ConfigSetting(pair.Value);
			if (pair.Value.Ref is KDict nested)
				Flatten(nested, path + ".", target);
		}
	}
}

internal sealed class TypedConfigBinder(Interpreter interpreter,
	Dictionary<string, ConfigSetting> values, Dictionary<string, ConfigSetting> environment)
{
	internal static bool IsRecord(KClassType type) =>
		type.Definition.Kind is TypeDefKind.Class or TypeDefKind.Unit or TypeDefKind.ImmutableUnit &&
		(type.Definition.Flags & MemberFlags.Abstract) == 0;

	internal KValue Bind(KClassType type, KValue defaults) => BindRecord(type, string.Empty, defaults);

	private KValue BindRecord(KClassType type, string prefix, KValue defaults)
	{
		IReadOnlyList<FieldDef> fields = type.Definition.Fields;
		var result = new KValue[fields.Count];
		Array.Fill(result, KValue.None);
		var fallback = defaults.Ref as KObject;
		for (int slot = 0; slot < fields.Count; slot++)
		{
			FieldDef field = fields[slot];
			if ((field.Flags & (MemberFlags.Static | MemberFlags.Padding)) != 0)
				continue;

			string path = prefix + field.Name;
			KType fieldType = interpreter.Types.FromSig(field.Type, type);
			KValue defaultValue = fallback is not null && slot < fallback.FieldCount ? fallback.GetField(slot) : KValue.None;
			result[slot] = BindField(path, fieldType, defaultValue);
		}
		return KValue.Obj(new KObject(type, result));
	}

	private KValue BindField(string path, KType type, KValue defaults)
	{
		bool fromEnvironment = environment.TryGetValue(path, out ConfigSetting setting);
		bool supplied = fromEnvironment || values.TryGetValue(path, out setting);
		KType inner = type is KNullableType nullable ? nullable.Inner : type;
		if (inner is KClassType nested && IsRecord(nested))
		{
			string prefix = path + ".";
			bool environmentChildren = environment.Keys.Any(key => key.StartsWith(prefix, StringComparison.Ordinal));
			if (supplied && (fromEnvironment || setting.Value.Ref is not KDict && !environmentChildren))
				return ConvertSetting(setting, type, path);
			if (supplied || environmentChildren || !defaults.IsNilOrNone ||
				values.Keys.Any(key => key.StartsWith(prefix, StringComparison.Ordinal)))
				return BindRecord(nested, prefix, defaults);
		}

		if (supplied)
			return ConvertSetting(setting, type, path);
		if (defaults.Kind != ValueKind.None)
			return defaults;
		if (type is KNullableType)
			return KValue.Nil;
		throw new KernPanic($"config: отсутствует обязательное поле '{path}'");
	}

	private KValue ConvertSetting(ConfigSetting setting, KType type, string path)
	{
		if (type is KNullableType nullable)
		{
			if (setting.Value.IsNilOrNone || setting.IsText && setting.Value.AsStr == "null")
				return KValue.Nil;
			type = nullable.Inner;
		}

		if (setting.Value.IsNilOrNone)
			throw Invalid(path, type);
		if (type is KPrimType primitive)
			return ConvertPrimitive(setting, primitive, path);
		if (type is KClassType record && IsRecord(record) && setting.Value.Ref is KDict source)
		{
			var fields = new Dictionary<string, ConfigSetting>(StringComparer.Ordinal);
			string prefix = path + ".";
			ConfigSetting.Flatten(source, prefix, fields);
			return new TypedConfigBinder(interpreter, fields, []).BindRecord(record, prefix, KValue.None);
		}
		if (type is KBuiltinGenericType { Builtin: BuiltinGenericKind.List or BuiltinGenericKind.Array } collection)
			return ConvertCollection(setting, collection, path);
		throw Invalid(path, type);
	}

	private KValue ConvertCollection(ConfigSetting setting, KBuiltinGenericType collection, string path)
	{
		KValue input = setting.Value;
		if (setting.IsText)
		{
			var parsed = ConfigSetting.ParseJson(input.AsStr);
			if (parsed.IsErr)
				throw Invalid(path, collection);
			input = parsed.Ok;
		}
		if (input.Ref is not KList list)
			throw Invalid(path, collection);

		KType element = collection.TypeArgs[0];
		var converted = new KValue[list.Count];
		for (int index = 0; index < converted.Length; index++)
			converted[index] = ConvertSetting(new ConfigSetting(list[index]), element, $"{path}[{index}]");
		return collection.Builtin == BuiltinGenericKind.List
			? KValue.Obj(new KList(element, converted))
			: KValue.Obj(new KArray(element, converted));
	}

	private static KValue ConvertPrimitive(ConfigSetting setting, KPrimType type, string path)
	{
		KValue value = setting.Value;
		if (type.Prim == PrimKind.Str && value.Kind == ValueKind.Str)
			return value;
		if (type.Prim == PrimKind.Char && value.Kind == ValueKind.Str && value.AsStr.Length == 1)
			return KValue.Char(value.AsStr[0]);
		if (type.Prim == PrimKind.Bool && value.Kind == ValueKind.Bool)
			return value;
		if (type.Prim == PrimKind.Bool && setting.IsText && bool.TryParse(value.AsStr, out bool boolean))
			return KValue.Bool(boolean);

		string? text = value.Kind switch
		{
			ValueKind.Str when setting.IsText => value.AsStr,
			ValueKind.I8 or ValueKind.I16 or ValueKind.I32 or ValueKind.I64 => value.AsI64.ToString(CultureInfo.InvariantCulture),
			ValueKind.U8 or ValueKind.U16 or ValueKind.U32 or ValueKind.U64 => value.AsU64.ToString(CultureInfo.InvariantCulture),
			ValueKind.F16 or ValueKind.F32 or ValueKind.F64 when type.Prim is PrimKind.F16 or PrimKind.F32 or PrimKind.F64 =>
				value.AsF64.ToString("R", CultureInfo.InvariantCulture),
			_ => null,
		};
		if (text is null)
			throw Invalid(path, type);

		var culture = CultureInfo.InvariantCulture;
		return type.Prim switch
		{
			PrimKind.I8 when sbyte.TryParse(text, culture, out sbyte n) => KValue.I8(n),
			PrimKind.I16 when short.TryParse(text, culture, out short n) => KValue.I16(n),
			PrimKind.I32 when int.TryParse(text, culture, out int n) => KValue.I32(n),
			PrimKind.I64 when long.TryParse(text, culture, out long n) => KValue.I64(n),
			PrimKind.U8 when byte.TryParse(text, culture, out byte n) => KValue.U8(n),
			PrimKind.U16 when ushort.TryParse(text, culture, out ushort n) => KValue.U16(n),
			PrimKind.U32 when uint.TryParse(text, culture, out uint n) => KValue.U32(n),
			PrimKind.U64 when ulong.TryParse(text, culture, out ulong n) => KValue.U64(n),
			PrimKind.F16 when Half.TryParse(text, NumberStyles.Float, culture, out Half n) && Half.IsFinite(n) => KValue.F16(n),
			PrimKind.F32 when float.TryParse(text, NumberStyles.Float, culture, out float n) && float.IsFinite(n) => KValue.F32(n),
			PrimKind.F64 when double.TryParse(text, NumberStyles.Float, culture, out double n) && double.IsFinite(n) => KValue.F64(n),
			_ => throw Invalid(path, type),
		};
	}

	private static KernPanic Invalid(string path, KType type) =>
		new($"config: поле '{path}' должно иметь тип '{type.Canonical}'");
}
