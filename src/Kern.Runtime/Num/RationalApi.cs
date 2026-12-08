using System.Globalization;
using System.Numerics;
using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Num;

/// <summary>
/// Рациональное число <c>rational</c> с компонентами <c>i64</c>. Значение всегда
/// нормализовано: знаменатель положителен, общие делители сокращены.
/// </summary>
[KernType("rational")]
public sealed class KernRational
{
	public KernRational(long numerator, long denominator)
	{
		if (denominator == 0)
			throw new KernPanic("rational: знаменатель не может быть нулём");
		var top = new BigInteger(numerator);
		var bottom = new BigInteger(denominator);
		if (bottom.Sign < 0)
		{
			top = -top;
			bottom = -bottom;
		}

		BigInteger divisor = BigInteger.GreatestCommonDivisor(top, bottom);
		Num = ToI64(top / divisor);
		Den = ToI64(bottom / divisor);
	}

	private KernRational(BigInteger numerator, BigInteger denominator)
	{
		if (denominator.Sign < 0)
		{
			numerator = -numerator;
			denominator = -denominator;
		}

		BigInteger divisor = BigInteger.GreatestCommonDivisor(numerator, denominator);
		Num = ToI64(divisor.IsZero ? numerator : numerator / divisor);
		Den = ToI64(divisor.IsZero ? denominator : denominator / divisor);
	}

	/// <summary>Числитель.</summary>
	public long Num { get; }

	/// <summary>Знаменатель (всегда положителен).</summary>
	public long Den { get; }

	public override string ToString() => Den == 1
		? Num.ToString(CultureInfo.InvariantCulture)
		: $"{Num}/{Den}";

	internal static KernRational From(BigInteger numerator, BigInteger denominator) =>
		new(numerator, denominator);

	private static long ToI64(BigInteger value) =>
		value >= long.MinValue && value <= long.MaxValue
			? (long)value
			: throw new KernPanic("rational: переполнение i64");
}

/// <summary>Конструктор, члены и операторы <c>rational</c>.</summary>
[KernType("rational")]
public static class RationalApi
{
	/// <summary><c>rational(num, den)</c>; значение сокращается.</summary>
	[KernCtor]
	[KernName("rational")]
	public static KernRational Create(long num, long den) => new(num, den);

	/// <summary><c>r.num</c>: числитель.</summary>
	[KernProperty]
	public static long Num(KNativeBox self) => Require(self).Num;

	/// <summary><c>r.den</c>: знаменатель.</summary>
	[KernProperty]
	public static long Den(KNativeBox self) => Require(self).Den;

	/// <summary><c>r.to_f64()</c>: приближение числом <c>f64</c>.</summary>
	[KernMember]
	[KernName("to_f64")]
	public static double ToF64(KNativeBox self)
	{
		KernRational value = Require(self);
		return (double)value.Num / value.Den;
	}

	/// <summary><c>r.to_str()</c>: <c>3/4</c> или <c>2</c> для целого.</summary>
	[KernMember]
	[KernName("to_str")]
	public static string ToStr(KNativeBox self) => Require(self).ToString();

	/// <summary><c>a + b</c>.</summary>
	[KernMember(Operator = "+")]
	public static KernRational Add(KNativeBox self, KernRational other)
	{
		KernRational a = Require(self);
		return From(
			(BigInteger)a.Num * other.Den + (BigInteger)other.Num * a.Den,
			(BigInteger)a.Den * other.Den);
	}

	/// <summary><c>a - b</c>.</summary>
	[KernMember(Operator = "-")]
	public static KernRational Subtract(KNativeBox self, KernRational other)
	{
		KernRational a = Require(self);
		return From(
			(BigInteger)a.Num * other.Den - (BigInteger)other.Num * a.Den,
			(BigInteger)a.Den * other.Den);
	}

	/// <summary><c>a * b</c>.</summary>
	[KernMember(Operator = "*")]
	public static KernRational Multiply(KNativeBox self, KernRational other)
	{
		KernRational a = Require(self);
		return From((BigInteger)a.Num * other.Num, (BigInteger)a.Den * other.Den);
	}

	/// <summary><c>a / b</c>: деление (паника при нуле).</summary>
	[KernMember(Operator = "/")]
	public static KernRational Divide(KNativeBox self, KernRational other)
	{
		if (other.Num == 0)
			throw new KernPanic("rational: деление на ноль");
		KernRational a = Require(self);
		return From((BigInteger)a.Num * other.Den, (BigInteger)a.Den * other.Num);
	}

	/// <summary><c>a + k</c>: прибавить целое.</summary>
	[KernMember(Operator = "+")]
	public static KernRational AddScalar(KNativeBox self, long scalar)
	{
		KernRational a = Require(self);
		return From((BigInteger)a.Num + (BigInteger)scalar * a.Den, a.Den);
	}

	/// <summary><c>a - k</c>: вычесть целое.</summary>
	[KernMember(Operator = "-")]
	public static KernRational SubtractScalar(KNativeBox self, long scalar)
	{
		KernRational a = Require(self);
		return From((BigInteger)a.Num - (BigInteger)scalar * a.Den, a.Den);
	}

	/// <summary><c>a * k</c>: умножить на целое.</summary>
	[KernMember(Operator = "*")]
	public static KernRational MultiplyScalar(KNativeBox self, long scalar)
	{
		KernRational a = Require(self);
		return From((BigInteger)a.Num * scalar, a.Den);
	}

	/// <summary><c>a / k</c>: разделить на целое (паника при нуле).</summary>
	[KernMember(Operator = "/")]
	public static KernRational DivideScalar(KNativeBox self, long scalar)
	{
		if (scalar == 0)
			throw new KernPanic("rational: деление на ноль");
		KernRational a = Require(self);
		return From(a.Num, (BigInteger)a.Den * scalar);
	}

	/// <summary><c>a &lt; b</c>.</summary>
	[KernMember(Operator = "<")]
	public static bool Less(KNativeBox self, KernRational other) =>
		(BigInteger)Require(self).Num * other.Den < (BigInteger)other.Num * Require(self).Den;

	/// <summary><c>a &lt;= b</c>.</summary>
	[KernMember(Operator = "<=")]
	public static bool LessOrEqual(KNativeBox self, KernRational other) =>
		(BigInteger)Require(self).Num * other.Den <= (BigInteger)other.Num * Require(self).Den;

	/// <summary><c>a &gt; b</c>.</summary>
	[KernMember(Operator = ">")]
	public static bool Greater(KNativeBox self, KernRational other) =>
		(BigInteger)Require(self).Num * other.Den > (BigInteger)other.Num * Require(self).Den;

	/// <summary><c>a &gt;= b</c>.</summary>
	[KernMember(Operator = ">=")]
	public static bool GreaterOrEqual(KNativeBox self, KernRational other) =>
		(BigInteger)Require(self).Num * other.Den >= (BigInteger)other.Num * Require(self).Den;

	/// <summary><c>a == b</c>.</summary>
	[KernMember(Operator = "==")]
	public static bool Equal(KNativeBox self, KernRational other) =>
		Require(self).Num == other.Num && Require(self).Den == other.Den;

	/// <summary><c>a != b</c>.</summary>
	[KernMember(Operator = "!=")]
	public static bool NotEqual(KNativeBox self, KernRational other) => !Equal(self, other);

	private static KernRational From(BigInteger numerator, BigInteger denominator) =>
		KernRational.From(numerator, denominator);

	private static KernRational Require(KNativeBox self) => self.Value switch
	{
		KernRational value => value,
		_ => throw new KernPanic($"ожидался rational, получено {self.Value.GetType().Name}"),
	};
}
