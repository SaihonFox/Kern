using System.Numerics;

namespace Kern.Bytecode;

/// <summary>Общие правила процентных операций для VM и свёртки констант.</summary>
public static class PercentMath
{
	// Приведение к разрядности операнда выполняется после единственного деления.
	// Даже произведение u64.MaxValue и (u64.MaxValue + 100) должно вычисляться точно.
	public static ulong Integer(OpCode op, long left, long right, bool signed)
	{
		BigInteger x = signed ? left : unchecked((ulong)left);
		BigInteger p = signed ? right : unchecked((ulong)right);
		var result = op switch
		{
			OpCode.PercentAdd => x * (100 + p) / 100,
			OpCode.PercentSub => x * (100 - p) / 100,
			OpCode.PercentMul => x * p / 100,
			OpCode.PercentDiv => x * 100 / p,
			_ => throw new ArgumentOutOfRangeException(nameof(op))
		};
		return (ulong)(result & ulong.MaxValue);
	}

	public static double Float(OpCode op, double x, double p) => op switch
	{
		OpCode.PercentAdd => x + x * (p / 100),
		OpCode.PercentSub => x - x * (p / 100),
		OpCode.PercentMul => x * (p / 100),
		OpCode.PercentDiv => x / (p / 100),
		_ => throw new ArgumentOutOfRangeException(nameof(op))
	};
}
