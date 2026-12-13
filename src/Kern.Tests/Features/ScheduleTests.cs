using Kern.Runtime.Schedule;
using Kern.Runtime.Time;
using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class ScheduleTests
{
	[Fact]
	public void Weekday_schedule_skips_weekend_and_excludes_start()
	{
		var friday = new DateTime(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);
		var next = ScheduleApi.NextCron("0 9 * * 1-5", new KernDateTime(friday));
		Assert.Equal(friday.AddDays(3), next.Value);
	}

	[Fact]
	public void Repeated_callback_runs_on_vm_and_stops_after_cancel()
	{
		const string source = """
			use kern.schedule.*
			async fun probe() -> bool {
				var calls = 0
				var job = schedule.every(duration.from_ms(2), fun() { calls += 1 })
				job.pause()
				await tasks.delay(10)
				if !job.paused || calls != 0 { ret false }
				job.resume()
				var tries = 0
				loop calls < 2 && tries < 100 {
					await tasks.delay(5)
					tries += 1
				}
				job.cancel()
				job.resume()
				var before = calls
				await job.wait()
				await tasks.delay(10)
				job.cancelled && calls == before && calls >= 2 && job.runs == (calls:>i64)
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.RunAsync(source, "probe"));
	}

	[Fact]
	public void Calendar_jobs_accept_named_callbacks()
	{
		const string source = """
			use kern.schedule.*
			fun notify() {}
			fun probe() -> bool {
				var a = schedule.daily("12:30", notify)
				var b = schedule.cron("0 9 * * 1-5", notify)
				a.cancel()
				b.cancel()
				a.cancelled && b.cancelled && b.wait().done
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "probe"));
	}

	[Fact]
	public void Handler_failure_stops_repetition_and_is_observable()
	{
		const string source = """
			use kern.schedule.*
			fun fail_job() { panic("сбой") }
			async fun probe() -> bool {
				var job = schedule.every(duration.from_ms(1), fail_job)
				var result = job.wait()
				var tries = 0
				loop !result.done && tries < 100 {
					await tasks.delay(5)
					tries += 1
				}
				result.failed && result.error! == "сбой" && job.runs == 1
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.RunAsync(source, "probe"));
	}

	[Theory]
	[InlineData("daily(\"24:00\", notify)")]
	[InlineData("cron(\"61 * * * *\", notify)")]
	[InlineData("every(duration.from_ms(0), notify)")]
	public void Invalid_schedule_panics_before_arming(string call)
	{
		string source = $$"""
			use kern.schedule.*
			fun notify() {}
			fun probe() { var job = schedule.{{call}} }
			""";
		Assert.Contains("schedule", StdPipeline.RunPanics(source, "probe").Message);
	}
}
