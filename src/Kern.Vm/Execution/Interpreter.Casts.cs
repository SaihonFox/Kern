using System.Globalization;
using Kern.Bytecode;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

public sealed partial class Interpreter
{
	/// <summary>
	/// <c>OpCode.CastType</c>: снять значение, проверить фактический тип и положить обратно.
	/// Несовпадение — паника (spec §3/§12, явное приведение <c>expr:&gt;T</c>).
	/// </summary>
	private void CastTypeValue(int sigIndex, KType[]? typeArgs, ref OperandStack stack, bool safe = false)
	{
		var signature = _module.TypeSigPool[sigIndex];
		KType expected = typeArgs is null ? _types.FromSig(signature) : _types.FromSig(signature, typeArgs);
		KValue value = stack.Pop();
		KType actual = InferType(value);
		if (IsInstanceOf(actual, expected))
			stack.Push(value);
		else if (safe)
			stack.Push(KValue.Nil);
		else
			throw new KernPanic($"Невозможно привести '{actual}' к '{expected}'");
	}

	private void ParseScalarValue(int sigIndex, ref OperandStack stack)
	{
		if (_types.FromSig(_module.TypeSigPool[sigIndex]) is not KPrimType primitive)
			throw new KernPanic("Ожидался скалярный тип для :?>");
		stack.Push(ParseScalar(stack.Pop().AsStr, primitive.Prim));
	}

	private static KValue ParseScalar(string text, PrimKind kind)
	{
		var culture = CultureInfo.InvariantCulture;
		return kind switch
		{
			PrimKind.I8 when sbyte.TryParse(text, NumberStyles.Integer, culture, out var value) => KValue.I8(value),
			PrimKind.I16 when short.TryParse(text, NumberStyles.Integer, culture, out var value) => KValue.I16(value),
			PrimKind.I32 when int.TryParse(text, NumberStyles.Integer, culture, out var value) => KValue.I32(value),
			PrimKind.I64 when long.TryParse(text, NumberStyles.Integer, culture, out var value) => KValue.I64(value),
			PrimKind.U8 when byte.TryParse(text, NumberStyles.Integer, culture, out var value) => KValue.U8(value),
			PrimKind.U16 when ushort.TryParse(text, NumberStyles.Integer, culture, out var value) => KValue.U16(value),
			PrimKind.U32 when uint.TryParse(text, NumberStyles.Integer, culture, out var value) => KValue.U32(value),
			PrimKind.U64 when ulong.TryParse(text, NumberStyles.Integer, culture, out var value) => KValue.U64(value),
			PrimKind.F16 when Half.TryParse(text, NumberStyles.Float, culture, out var value) => KValue.F16(value),
			PrimKind.F32 when float.TryParse(text, NumberStyles.Float, culture, out var value) => KValue.F32(value),
			PrimKind.F64 when double.TryParse(text, NumberStyles.Float, culture, out var value) => KValue.F64(value),
			PrimKind.Bool when bool.TryParse(text, out var value) => KValue.Bool(value),
			PrimKind.Char when text.Length == 1 => KValue.Char(text[0]),
			_ => KValue.Nil,
		};
	}

	private static KValue SafeIndex(KValue receiver, KValue key)
	{
		if (receiver.Ref is KDict dict)
			return dict.TryGet(key, out var value) ? value : KValue.Nil;
		int count = receiver.Ref switch
		{
			KList list => list.Count,
			KArray array => array.Length,
			string text => text.Length,
			_ => throw new KernPanic("Неверный приёмник ?[]"),
		};
		int index = NormalizeIndex(key.AsI32, count);
		if ((uint)index >= (uint)count)
			return KValue.Nil;
		return receiver.Ref switch
		{
			KList list => list[index],
			KArray array => array[index],
			_ => KValue.Char(receiver.AsStr[index]),
		};
	}
}
