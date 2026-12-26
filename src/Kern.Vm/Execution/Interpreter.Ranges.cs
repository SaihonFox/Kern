using Kern.Bytecode;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

public sealed partial class Interpreter
{
	private static void ExecuteRange(OpCode op, ref OperandStack stack)
	{
		if (op == OpCode.NewRange)
		{
			var inclusive = stack.Pop().AsBool;
			var step = stack.Pop();
			var end = stack.Pop();
			var value = new KRange(stack.Pop(), end, step, inclusive);
			if (value.Stride == 0)
				throw new KernPanic("Недопустимый шаг диапазона 0");
			stack.Push(KValue.Obj(value));
			return;
		}

		int index = op == OpCode.RangeAt ? stack.Pop().AsI32 : 0;
		var range = stack.Pop().AsObject<KRange>();
		try
		{
			var result = op switch
			{
				OpCode.RangeStart => range.Start,
				OpCode.RangeEnd => range.End,
				OpCode.RangeStep => range.Step,
				OpCode.RangeInclusive => KValue.Bool(range.Inclusive),
				OpCode.RangeLength => KValue.I32(range.Length()),
				OpCode.RangeContains => KValue.Bool(range.Contains(stack.Pop())),
				OpCode.RangeAt => range.At(index),
				OpCode.RangeSlice => RangeSlice(stack.Pop(), range),
				_ => throw new InvalidOperationException()
			};
			stack.Push(result);
		}
		catch (OverflowException)
		{
			throw new KernPanic("Переполнение при вычислении диапазона");
		}
	}

	private static KValue RangeSlice(KValue target, KRange range)
	{
		var count = target.Ref switch
		{
			string text => text.Length,
			KList list => list.Count,
			KArray array => array.Length,
			_ => throw new KernPanic("Срез требует строку, массив или список")
		};
		var step = range.Step.AsI32;
		bool reverse = step < 0;
		long from = reverse ? count - 1 : 0;
		long to = reverse ? -1 : count;
		if (range.Start.Kind != ValueKind.Nil)
			from = NormalizeIndex(range.Start.AsI32, count);
		if (range.End.Kind != ValueKind.Nil)
		{
			to = NormalizeIndex(range.End.AsI32, count);
			if (reverse && to > from)
				throw new KernPanic("Отрицательный шаг требует движения от большего индекса к меньшему");
			if (to < 0 || to > count || (reverse || range.Inclusive) && to == count)
				throw new KernPanic("Конец среза вне границ коллекции");
			if (range.Inclusive)
				to += reverse ? -1 : 1;
		}
		if (from < 0 && range.Start.Kind != ValueKind.Nil || (reverse ? from >= count || from < to : from > to))
			throw new KernPanic("Неверные границы или шаг среза");

		if (target.Ref is string s)
		{
			var text = new System.Text.StringBuilder();
			for (long i = from; reverse ? i > to : i < to; i += step)
				text.Append(s[(int)i]);
			return KValue.Str(text.ToString());
		}
		var items = new List<KValue>();
		for (long i = from; reverse ? i > to : i < to; i += step)
			items.Add(target.Ref is KList l ? l[(int)i] : target.AsObject<KArray>()[(int)i]);
		return KValue.Obj(new KList(target.Ref is KList source ? source.ElementType : target.AsObject<KArray>().ElementType, items));
	}
}
