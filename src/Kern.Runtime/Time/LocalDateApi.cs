using System.Globalization;
using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Time;

/// <summary>
/// <c>local_date</c>: календарная дата без времени и часового пояса
/// (тип TOML local date, spec §16).
/// </summary>
[KernType("local_date")]
public sealed class KernLocalDate(DateOnly value)
{
	public DateOnly Value { get; } = value;

	public override string ToString() => Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

/// <summary>Фабрики и члены <c>local_date</c>.</summary>
[KernType("local_date")]
public static class LocalDateApi
{
	[KernStatic]
	public static KernLocalDate Of(long year, long month, long day) =>
		new(new DateOnly((int)year, (int)month, (int)day));

	[KernProperty]
	public static long Year(KNativeBox self) => Box(self).Year;

	[KernProperty]
	public static long Month(KNativeBox self) => Box(self).Month;

	[KernProperty]
	public static long Day(KNativeBox self) => Box(self).Day;

	/// <summary><c>local_date.weekday</c>: день недели по ISO (1 — понедельник).</summary>
	[KernProperty]
	public static long Weekday(KNativeBox self) => ((int)Box(self).DayOfWeek + 6) % 7 + 1;

	[KernName("to_str")]
	[KernMember]
	public static string ToStr(KNativeBox self) => Require(self).ToString();

	[KernMember(Operator = "==")]
	public static bool Equal(KNativeBox self, KernLocalDate other) => Box(self) == other.Value;

	[KernMember(Operator = "!=")]
	public static bool NotEqual(KNativeBox self, KernLocalDate other) => Box(self) != other.Value;

	[KernMember(Operator = "<")]
	public static bool Less(KNativeBox self, KernLocalDate other) => Box(self) < other.Value;

	[KernMember(Operator = "<=")]
	public static bool LessOrEqual(KNativeBox self, KernLocalDate other) => Box(self) <= other.Value;

	[KernMember(Operator = ">")]
	public static bool Greater(KNativeBox self, KernLocalDate other) => Box(self) > other.Value;

	[KernMember(Operator = ">=")]
	public static bool GreaterOrEqual(KNativeBox self, KernLocalDate other) => Box(self) >= other.Value;

	private static DateOnly Box(KNativeBox self) => Require(self).Value;

	private static KernLocalDate Require(KNativeBox self) =>
		self.Value is KernLocalDate date
			? date
			: throw new KernPanic("local_date: ожидалась дата");
}

/// <summary>
/// <c>local_time</c>: время суток без даты и часового пояса
/// (тип TOML local time, spec §16).
/// </summary>
[KernType("local_time")]
public sealed class KernLocalTime(TimeOnly value)
{
	public TimeOnly Value { get; } = value;

	/// <summary>Доля секунды в наносекундах (точность хранения — 100 нс).</summary>
	public long Nanosecond => Value.Ticks % TimeSpan.TicksPerSecond * 100;

	public override string ToString()
	{
		string text = Value.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
		long ticks = Value.Ticks % TimeSpan.TicksPerSecond;
		if (ticks == 0)
			return text;
		return text + "." + ticks.ToString("D7", CultureInfo.InvariantCulture).TrimEnd('0');
	}
}

/// <summary>Фабрики и члены <c>local_time</c>.</summary>
[KernType("local_time")]
public static class LocalTimeApi
{
	[KernStatic]
	public static KernLocalTime Of(long hour, long minute, long second) =>
		new(new TimeOnly((int)hour, (int)minute, (int)second));

	[KernStatic]
	public static KernLocalTime Of(long hour, long minute, long second, long nanosecond)
	{
		if (nanosecond is < 0 or > 999_999_999)
			throw new KernPanic("local_time.of: наносекунды должны быть в диапазоне 0..999999999");
		var time = new TimeOnly((int)hour, (int)minute, (int)second);
		return new KernLocalTime(time.Add(TimeSpan.FromTicks(nanosecond / 100)));
	}

	[KernProperty]
	public static long Hour(KNativeBox self) => Box(self).Hour;

	[KernProperty]
	public static long Minute(KNativeBox self) => Box(self).Minute;

	[KernProperty]
	public static long Second(KNativeBox self) => Box(self).Second;

	[KernProperty]
	public static long Nanosecond(KNativeBox self) => Require(self).Nanosecond;

	[KernName("to_str")]
	[KernMember]
	public static string ToStr(KNativeBox self) => Require(self).ToString();

	[KernMember(Operator = "==")]
	public static bool Equal(KNativeBox self, KernLocalTime other) => Box(self) == other.Value;

	[KernMember(Operator = "!=")]
	public static bool NotEqual(KNativeBox self, KernLocalTime other) => Box(self) != other.Value;

	[KernMember(Operator = "<")]
	public static bool Less(KNativeBox self, KernLocalTime other) => Box(self) < other.Value;

	[KernMember(Operator = "<=")]
	public static bool LessOrEqual(KNativeBox self, KernLocalTime other) => Box(self) <= other.Value;

	[KernMember(Operator = ">")]
	public static bool Greater(KNativeBox self, KernLocalTime other) => Box(self) > other.Value;

	[KernMember(Operator = ">=")]
	public static bool GreaterOrEqual(KNativeBox self, KernLocalTime other) => Box(self) >= other.Value;

	private static TimeOnly Box(KNativeBox self) => Require(self).Value;

	private static KernLocalTime Require(KNativeBox self) =>
		self.Value is KernLocalTime time
			? time
			: throw new KernPanic("local_time: ожидалось время");
}
