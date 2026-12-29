using System.Numerics;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

public sealed partial class Interpreter
{
	// Сложение i32 в Kern — по модулю 2^32, поэтому порядок суммирования не влияет на результат.
	private static void ArraySumI32(ref OperandStack stack)
	{
		var last = stack.Pop();
		var initial = stack.Pop();
		if (stack.Pop().Ref is not KArray array || initial.Kind != ValueKind.I32)
			throw new KernPanic("Ожидались массив array<i32> и аккумулятор i32");

		var items = array.Items;
		var sum = initial.AsI32;
		if (!items.IsEmpty)
			last = items[^1];
		if (Vector.IsHardwareAccelerated && items.Length >= Vector<int>.Count)
		{
			Span<int> lanes = stackalloc int[Vector<int>.Count];
			var sums = Vector<int>.Zero;
			while (items.Length >= lanes.Length)
			{
				for (int i = 0; i < lanes.Length; i++)
					lanes[i] = RequireInteger(items[i]);
				sums += new Vector<int>(lanes);
				items = items[lanes.Length..];
			}
			sum = unchecked(sum + Vector.Sum(sums));
		}
		foreach (var item in items)
			sum = unchecked(sum + RequireInteger(item));
		stack.Push(KValue.I32(sum));
		stack.Push(last);

		static int RequireInteger(KValue value) => value.Kind == ValueKind.I32
			? value.AsI32 : throw new KernPanic("Ожидался элемент массива i32");
	}
}
