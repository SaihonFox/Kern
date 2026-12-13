using System.Globalization;
using Cronos;
using Kern.Binding.Attributes;
using Kern.Runtime.Time;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Schedule;

/// <summary>Периодические вызовы в цикле событий VM. Календарное время задаётся в UTC.</summary>
[KernModule("kern.schedule")]
public static class ScheduleApi
{
	/// <summary>Повторяет вызов через заданный интервал после завершения предыдущего. Первый запуск после интервала.</summary>
	[KernMember]
	public static ScheduledJob Every(Interpreter interpreter, KernDuration interval,
		[KernParameterType("fun()->void")] KValue callback)
	{
		if (interval.Milliseconds <= 0)
			throw new KernPanic("schedule.every: интервал должен быть положительным");
		return new ScheduledJob(interpreter, callback, interval.Milliseconds);
	}

	/// <summary>Вызывает функцию ежедневно по времени UTC в формате ЧЧ:ММ.</summary>
	[KernMember]
	public static ScheduledJob Daily(Interpreter interpreter, string time, [KernParameterType("fun()->void")] KValue callback)
	{
		if (!TimeOnly.TryParseExact(time, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var daily) ||
			time != daily.ToString("HH:mm", CultureInfo.InvariantCulture))
			throw new KernPanic("schedule.daily: ожидалось время UTC в формате ЧЧ:ММ");
		return Cron(interpreter, FormattableString.Invariant($"{daily.Minute} {daily.Hour} * * *"), callback);
	}

	/// <summary>Повторяет вызов по пяти полям Cronos (минута, час, день, месяц, день недели) в UTC.</summary>
	[KernMember]
	public static ScheduledJob Cron(Interpreter interpreter, string expression, [KernParameterType("fun()->void")] KValue callback) =>
		new(interpreter, callback, 0, Parse(expression));

	/// <summary>Ближайшее совпадение UTC строго после указанного момента. Не запускает задание.</summary>
	[KernMember]
	public static KernDateTime NextCron(string expression, KernDateTime after) =>
		new(Next(Parse(expression), after.Value));

	internal static DateTime Next(CronExpression rule, DateTime after) =>
		rule.GetNextOccurrence(after) ?? throw new KernPanic("schedule: для расписания нет следующей даты");

	private static CronExpression Parse(string expression)
	{
		try
		{
			return CronExpression.Parse(expression);
		}
		catch (CronFormatException)
		{
			throw new KernPanic("schedule: некорректное расписание cron, ожидались минута, час, день, месяц и день недели");
		}
	}
}
