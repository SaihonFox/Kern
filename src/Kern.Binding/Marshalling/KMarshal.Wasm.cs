#if NETWASM
using Kern.Binding.Values;
using Kern.Bytecode;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Binding.Marshalling;

/// <summary>
/// Маршаллинг W2 для wasm-профиля: тот же контракт, что у <c>KMarshal</c>, но без
/// <c>System.Reflection</c>/<c>Activator</c>. Покрывает типы, которые встречаются в
/// сгенерированной статической таблице нативов (<c>KValue</c>, числа, <c>str</c>,
/// <c>bool</c>, <c>char</c> и задачи).
/// </summary>
public static class KMarshal
{
	public static T To<T>(KValue value)
	{
		var target = typeof(T);
		if (target == typeof(KValue))
			return (T)(object)value;
		if (target == typeof(object))
			return (T)ToObject(value)!;
		if (target == typeof(string))
			return value.Kind == ValueKind.Str
				? (T)(object)value.AsStr
				: throw new KernPanic($"ожидалось str, получено {value.TypeName}");
		if (target == typeof(bool))
			return value.Kind == ValueKind.Bool
				? (T)(object)value.AsBool
				: throw new KernPanic($"ожидалось bool, получено {value.TypeName}");
		if (target == typeof(char))
			return value.Kind == ValueKind.Char
				? (T)(object)value.AsChar
				: throw new KernPanic($"ожидалось char, получено {value.TypeName}");
		if (target == typeof(sbyte))
			return (T)(object)(sbyte)RequireInteger(value, ValueKind.I8);
		if (target == typeof(short))
			return (T)(object)(short)RequireInteger(value, ValueKind.I16);
		if (target == typeof(int))
			return (T)(object)(int)RequireInteger(value, ValueKind.I32);
		if (target == typeof(long))
			return (T)(object)RequireInteger(value, ValueKind.I64);
		if (target == typeof(byte))
			return (T)(object)(byte)RequireInteger(value, ValueKind.U8);
		if (target == typeof(ushort))
			return (T)(object)(ushort)RequireInteger(value, ValueKind.U16);
		if (target == typeof(uint))
			return (T)(object)(uint)RequireInteger(value, ValueKind.U32);
		if (target == typeof(ulong))
			return (T)(object)(ulong)RequireInteger(value, ValueKind.U64);
		if (target == typeof(Half))
			return (T)(object)RequireFloat(value, ValueKind.F16);
		if (target == typeof(float))
			return (T)(object)(float)RequireFloat(value, ValueKind.F32);
		if (target == typeof(double))
			return (T)(object)RequireFloat(value, ValueKind.F64);
		if (target == typeof(KList<string>))
			return (T)(object)new KList<string>(value);
		if (target == typeof(KList<byte>))
			return (T)(object)new KList<byte>(value);
		if (target == typeof(KTask))
			return (T)(object)(value.Ref as KTask
				?? throw new KernPanic($"ожидалась задача, получено {value.TypeName}"));
		if (target == typeof(KNativeBox))
			return (T)(object)(value.Ref as KNativeBox
				?? throw new KernPanic($"ожидался нативный объект, получено {value.TypeName}"));
		// Handle-тип хранится в KNativeBox: нативный член принимает сам CLR-объект.
		if (value.Ref is KNativeBox nativeBox && nativeBox.Value is T native)
			return native;

		throw new KernPanic($"wasm-маршаллинг не поддерживает CLR-тип {target.Name}");
	}

	public static object? ToObject(KValue value) => value.Kind switch
	{
		ValueKind.None or ValueKind.Nil or ValueKind.Void => null,
		ValueKind.Bool => value.AsBool,
		ValueKind.Char => value.AsChar,
		ValueKind.Str => value.AsStr,
		ValueKind.I8 => (sbyte)value.AsI64,
		ValueKind.I16 => (short)value.AsI64,
		ValueKind.I32 => value.AsI32,
		ValueKind.I64 => value.AsI64,
		ValueKind.U8 => (byte)value.AsI64,
		ValueKind.U16 => (ushort)value.AsI64,
		ValueKind.U32 => (uint)value.AsI64,
		ValueKind.U64 => (ulong)value.AsI64,
		ValueKind.F16 => value.AsF16,
		ValueKind.F32 => value.AsF32,
		ValueKind.F64 => value.AsF64,
		_ => value.Ref,
	};

	public static KValue From<T>(T value) => FromObject(value);

	public static KValue FromObject(object? value)
	{
		if (value is null)
			return KValue.Nil;
		if (value is KValue kern)
			return kern;
		if (value is string text)
			return KValue.Str(text);
		if (value is bool boolean)
			return KValue.Bool(boolean);
		if (value is char character)
			return KValue.Char(character);
		if (value is sbyte i8)
			return KValue.I8(i8);
		if (value is short i16)
			return KValue.I16(i16);
		if (value is int i32)
			return KValue.I32(i32);
		if (value is long i64)
			return KValue.I64(i64);
		if (value is byte u8)
			return KValue.U8(u8);
		if (value is ushort u16)
			return KValue.U16(u16);
		if (value is uint u32)
			return KValue.U32(u32);
		if (value is ulong u64)
			return KValue.U64(u64);
		if (value is Half f16)
			return KValue.F16(f16);
		if (value is float f32)
			return KValue.F32(f32);
		if (value is double f64)
			return KValue.F64(f64);
		if (value is KTask task)
			return KValue.Obj(task);
		if (value is KList or KArray or KDict or KTuple or KObject or KClosure or KType or FunctionDef)
			return KValue.Obj(value);
		if (value is IKernValueWrapper wrapper)
			return wrapper.Value;
		// Остальное — нативный handle-тип (`duration`, `datetime`, ...).
		return KValue.Obj(new KNativeBox(value));
	}

	public static KValue FromTask(Task task, Scheduler? scheduler = null)
	{
		KTask result = new();
		_ = CompleteAsync();
		return KValue.Obj(result);

		async Task CompleteAsync()
		{
			using var pending = scheduler?.BeginExternal();
			try
			{
				await task;
				result.TrySetResult(KValue.Void);
			}
			catch (OperationCanceledException)
			{
				result.TrySetCanceled();
			}
			catch (Exception error)
			{
				result.TrySetError(new KernPanic(error.Message, error));
			}
		}
	}

	public static KValue FromReturn(object? value) =>
		value is Task task ? FromTask(task) : FromObject(value);

	/// <summary>
	/// Нативный <c>KResult&lt;T,E&gt;</c> → Kern <c>Ok&lt;T&gt;</c>/<c>Err&lt;E&gt;</c>
	/// (spec §16). Wasm-вариант без reflection: ищет вариант в пуле модуля.
	/// </summary>
	public static KValue FromKResult<T, E>(KResult<T, E> result, Interpreter interpreter) =>
		FromNamedKResult(result, interpreter, null, null);

	public static KValue FromNamedKResult<T, E>(KResult<T, E> result, Interpreter interpreter,
		string? successType, string? errorType)
	{
		ArgumentNullException.ThrowIfNull(interpreter);
		string variant = result.IsOk ? "Ok" : "Err";
		TypeDef definition = FindResultVariant(interpreter.Module, variant);
		string? name = result.IsOk ? successType : errorType;
		TypeDef? native = name is null ? null : interpreter.Module.TypePool.FirstOrDefault(type =>
			type.Name == name && type.GenericParams.Count == 0);
		KType argument = native is not null ? interpreter.Types.Named(native) :
			result.IsOk ? KernTypeOf<T>(interpreter) : KernTypeOf<E>(interpreter);
		KClassType objectType = interpreter.Types.Named(definition, argument);
		KValue payload = result.IsOk ? FromObject(result.Ok) : FromObject(result.Err);

		KValue[] fields = new KValue[definition.Fields.Count];
		Array.Fill(fields, KValue.None);
		if (fields.Length > 0)
			fields[0] = payload;
		return KValue.Obj(new KObject(objectType, fields));
	}

	private static TypeDef FindResultVariant(KbcModule module, string variant)
	{
		TypeDef? candidate = null;
		foreach (TypeDef type in module.TypePool)
		{
			if (type.Name != variant)
				continue;
			if (type.GenericParams.Count == 1 && type.Fields.Count == 1)
				return type;
			candidate ??= type;
		}

		return candidate ?? throw new KernPanic(
			$"встроенный тип '{variant}' не найден в модуле '{module.Name}'");
	}

	/// <summary>
	/// CLR-тип значения → reified-тип VM. В NetWasm у <c>Type</c> нет
	/// <c>GetGenericTypeDefinition</c>/<c>GetElementType</c>, поэтому проверяются
	/// только точные примитивы; прочее — <c>object</c>.
	/// </summary>
	private static KType KernTypeOf<T>(Interpreter interpreter)
	{
		TypeFactory types = interpreter.Types;
		Type plain = typeof(T);
		if (plain == typeof(bool)) return types.Prim(PrimKind.Bool);
		if (plain == typeof(char)) return types.Prim(PrimKind.Char);
		if (plain == typeof(sbyte)) return types.Prim(PrimKind.I8);
		if (plain == typeof(short)) return types.Prim(PrimKind.I16);
		if (plain == typeof(int)) return types.Prim(PrimKind.I32);
		if (plain == typeof(long)) return types.Prim(PrimKind.I64);
		if (plain == typeof(byte)) return types.Prim(PrimKind.U8);
		if (plain == typeof(ushort)) return types.Prim(PrimKind.U16);
		if (plain == typeof(uint)) return types.Prim(PrimKind.U32);
		if (plain == typeof(ulong)) return types.Prim(PrimKind.U64);
		if (plain == typeof(Half)) return types.Prim(PrimKind.F16);
		if (plain == typeof(float)) return types.Prim(PrimKind.F32);
		if (plain == typeof(double)) return types.Prim(PrimKind.F64);
		if (plain == typeof(string)) return types.Prim(PrimKind.Str);
		if (plain == typeof(void)) return types.Prim(PrimKind.Void);
		return types.Prim(PrimKind.Object);
	}

	private static long RequireInteger(KValue value, ValueKind expected)
	{
		if (value.Kind != expected)
			throw new KernPanic($"ожидалось {TypeName(expected)}, получено {value.TypeName}");
		return value.Bits;
	}

	private static double RequireFloat(KValue value, ValueKind expected)
	{
		if (value.Kind != expected)
			throw new KernPanic($"ожидалось {TypeName(expected)}, получено {value.TypeName}");
		return value.AsF64;
	}

	private static string TypeName(ValueKind kind) => kind switch
	{
		ValueKind.I8 => "i8",
		ValueKind.I16 => "i16",
		ValueKind.I32 => "i32",
		ValueKind.I64 => "i64",
		ValueKind.U8 => "u8",
		ValueKind.U16 => "u16",
		ValueKind.U32 => "u32",
		ValueKind.U64 => "u64",
		ValueKind.F16 => "f16",
		ValueKind.F32 => "f32",
		ValueKind.F64 => "f64",
		_ => kind.ToString(),
	};
}
#endif
