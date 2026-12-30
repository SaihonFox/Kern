using System.Numerics;
using Kern.Bytecode;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

public sealed partial class Interpreter
{
	private static void ReduceArray(OpCode op, ref OperandStack stack)
	{
		var last = stack.Pop();
		var initial = stack.Pop();
		if (stack.Pop().Ref is not KArray array)
			throw new KernPanic("Для свёртки ожидался массив");

		var items = array.Items;
		if (!items.IsEmpty)
			last = items[^1];
		bool square = op is OpCode.ArraySumSquares or OpCode.ArraySubtractSquares or OpCode.ArrayProductSquares;
		bool product = op is OpCode.ArrayProduct or OpCode.ArrayProductSquares;
		bool subtract = op is OpCode.ArraySubtract or OpCode.ArraySubtractSquares;
		stack.Push(initial.Kind switch
		{
			ValueKind.I32 => ReduceIntegers(items, initial.AsI32, product, subtract, square),
			ValueKind.F32 or ValueKind.F64 => ReduceFloats(items, initial, product, subtract, square),
			_ => throw new KernPanic("Для свёртки ожидался аккумулятор i32, f32 или f64")
		});
		stack.Push(last);
	}

	// Операции i32 выполняются по модулю 2^32, поэтому можно перегруппировать слагаемые и множители.
	private static KValue ReduceIntegers(ReadOnlySpan<KValue> items, int result, bool product, bool subtract, bool square)
	{
		if (Vector.IsHardwareAccelerated && items.Length >= Vector<int>.Count)
		{
			Span<int> lanes = stackalloc int[Vector<int>.Count];
			var partials = product ? Vector<int>.One : Vector<int>.Zero;
			while (items.Length >= lanes.Length)
			{
				for (int i = 0; i < lanes.Length; i++)
					lanes[i] = RequireInteger(items[i]);
				var values = new Vector<int>(lanes);
				if (square)
					values *= values;
				partials = product ? partials * values : partials + values;
				items = items[lanes.Length..];
			}
			for (int i = 0; i < lanes.Length; i++)
				result = Combine(result, partials[i], product, subtract);
		}
		foreach (var item in items)
		{
			int value = RequireInteger(item);
			result = Combine(result, square ? unchecked(value * value) : value, product, subtract);
		}
		return KValue.I32(result);

		static int RequireInteger(KValue value) => value.Kind == ValueKind.I32
			? value.AsI32 : throw new KernPanic("Ожидался элемент массива i32");

		static int Combine(int a, int b, bool multiply, bool minus) =>
			unchecked(multiply ? a * b : minus ? a - b : a + b);
	}

	// SIMD только для независимых произведений. Порядок накопления и округление после
	// каждой операции совпадают с KValueMath, включая промежуточный double для f32.
	private static KValue ReduceFloats(ReadOnlySpan<KValue> items, KValue initial, bool product, bool subtract, bool square)
	{
		var kind = initial.Kind;
		bool single = kind == ValueKind.F32;
		double result = initial.AsF64;
		if (square && Vector.IsHardwareAccelerated && items.Length >= Vector<double>.Count)
		{
			Span<double> lanes = stackalloc double[Vector<double>.Count];
			while (items.Length >= lanes.Length)
			{
				for (int i = 0; i < lanes.Length; i++)
					lanes[i] = Read(items[i], kind);
				var values = new Vector<double>(lanes);
				var squares = values * values;
				for (int i = 0; i < lanes.Length; i++)
					result = Combine(result, single ? (float)squares[i] : squares[i], product, subtract, single);
				items = items[lanes.Length..];
			}
		}
		foreach (var item in items)
		{
			double value = Read(item, kind);
			if (square)
				value = single ? (float)(value * value) : value * value;
			result = Combine(result, value, product, subtract, single);
		}
		return single ? KValue.F32((float)result) : KValue.F64(result);

		static double Read(KValue item, ValueKind expected) => item.Kind == expected
			? item.AsF64 : throw new KernPanic("Тип элемента массива не совпадает с аккумулятором");

		static double Combine(double a, double b, bool multiply, bool minus, bool round)
		{
			double c = multiply ? a * b : minus ? a - b : a + b;
			return round ? (float)c : c;
		}
	}
}
