using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Cli.Build;

internal static partial class TestRunner
{
	private static KValue[] Arguments(FunctionDef test, AttributeUse? row, KValue[] receiver)
	{
		if (row is null)
			return receiver;
		int count = test.ParamCount - receiver.Length;
		if (row.Args.Count != count)
			throw new KernPanic($"#[test_case]: передано значений — {row.Args.Count}, параметров — {count}");
		var args = new KValue[test.ParamCount];
		receiver.CopyTo(args, 0);
		for (int i = 0; i < count; i++)
		{
			int slot = i + receiver.Length;
			if (!TryCaseArgument(row.Args[i], test.ParamTypes[slot], out args[slot], out string? error))
				throw new KernPanic($"#[test_case], аргумент {i + 1}: {error}");
		}
		return args;
	}

	/// <summary>
	/// Константа из <c>#[test_case(...)]</c> → значение параметра теста. Поддерживаются
	/// примитивы, <c>str</c>, <c>char</c>, <c>bool</c>, nullable и <c>object</c>;
	/// составные типы в данных теста пока не поддерживаются.
	/// </summary>
	private static bool TryCaseArgument(KConst value, TypeSig type, out KValue result, out string? error)
	{
		error = null;
		result = KValue.None;
		if (type is TypeSig.NullableSig nullable)
		{
			if (value.Kind is KConstKind.Nil or KConstKind.None)
			{
				result = KValue.Nil;
				return true;
			}

			return TryCaseArgument(value, nullable.Inner, out result, out error);
		}

		if (type is not TypeSig.PrimSig primitive)
		{
			error = $"тип параметра теста '{type.Canonical}' не поддержан в #[test_case]";
			return false;
		}

		try
		{
			switch (primitive.Kind)
			{
				case PrimKind.Bool when value.Kind == KConstKind.Bool:
					result = KValue.Bool(value.AsBool);
					return true;
				case PrimKind.Char when value.Kind == KConstKind.Char:
					result = KValue.Char(value.AsChar);
					return true;
				case PrimKind.Str when value.Kind == KConstKind.Str:
					result = KValue.Str(value.AsStr);
					return true;
				case PrimKind.I8 when value.Kind == KConstKind.I64:
					result = KValue.I8(checked((sbyte)value.AsI64));
					return true;
				case PrimKind.I16 when value.Kind == KConstKind.I64:
					result = KValue.I16(checked((short)value.AsI64));
					return true;
				case PrimKind.I32 when value.Kind == KConstKind.I64:
					result = KValue.I32(checked((int)value.AsI64));
					return true;
				case PrimKind.I64 when value.Kind == KConstKind.I64:
					result = KValue.I64(value.AsI64);
					return true;
				case PrimKind.U8 when value.Kind == KConstKind.I64:
					result = KValue.U8(checked((byte)value.AsI64));
					return true;
				case PrimKind.U16 when value.Kind == KConstKind.I64:
					result = KValue.U16(checked((ushort)value.AsI64));
					return true;
				case PrimKind.U32 when value.Kind == KConstKind.I64:
					result = KValue.U32(checked((uint)value.AsI64));
					return true;
				case PrimKind.U64 when value.Kind == KConstKind.I64:
					result = KValue.U64(checked((ulong)value.AsI64));
					return true;
				case PrimKind.F16 when value.Kind is KConstKind.F64 or KConstKind.I64:
					result = KValue.F16((Half)AsDouble(value));
					return true;
				case PrimKind.F32 when value.Kind is KConstKind.F64 or KConstKind.I64:
					result = KValue.F32((float)AsDouble(value));
					return true;
				case PrimKind.F64 when value.Kind is KConstKind.F64 or KConstKind.I64:
					result = KValue.F64(AsDouble(value));
					return true;
				case PrimKind.Object:
					if (value.Kind == KConstKind.Void)
					{
						error = "значение 'void' нельзя передать в #[test_case]";
						return false;
					}

					result = value.Kind switch
					{
						KConstKind.Nil => KValue.Nil,
						KConstKind.None => KValue.None,
						KConstKind.Bool => KValue.Bool(value.AsBool),
						KConstKind.Char => KValue.Char(value.AsChar),
						KConstKind.Str => KValue.Str(value.AsStr),
						KConstKind.I64 => KValue.I64(value.AsI64),
						KConstKind.F64 => KValue.F64(value.AsF64),
						_ => KValue.None,
					};
					return true;
				default:
					error =
						$"значение '{value.Describe()}' не подходит для параметра типа '{type.Canonical}'";
					return false;
			}
		}
		catch (OverflowException)
		{
			error = $"значение '{value.Describe()}' вне диапазона типа '{type.Canonical}'";
			return false;
		}
	}

	private static double AsDouble(KConst value) =>
		value.Kind == KConstKind.F64 ? value.AsF64 : value.AsI64;
}
