using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class TaskTimingTests
{
	[Fact]
	public void Debounce_replaces_old_wait_and_can_be_reused_after_cancel()
	{
		const string source = """
			async fun probe() -> bool {
				var gate = tasks.debounce(duration.from_ms(80))
				var first = gate.trigger()
				var second = gate.trigger()
				gate.cancel()
				var last = await gate.trigger()
				!first.result && !second.result && last
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.RunAsync(source, "probe"));
	}

	[Fact]
	public void Rate_limit_counts_reservations_and_waits_for_available_slot()
	{
		const string source = """
			async fun probe() -> bool {
				var limit = tasks.rate_limit(2, duration.from_ms(60))
				if !limit.try_acquire() || !limit.try_acquire() || limit.try_acquire() { ret false }
				var next_slot = limit.wait()
				if next_slot.done { ret false }
				await next_slot
				var single = tasks.throttle(duration.from_seconds(3))
				single.try_acquire() && !single.try_acquire()
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.RunAsync(source, "probe"));
	}

	[Fact]
	public void Task_queue_sorts_stably_and_awaits_before_next_callback()
	{
		const string source = """
			async fun probe() -> str {
				var order = ""
				var queue = tasks.priority_queue()
				queue.enqueue(0, fun() { order = order + "c" })
				queue.enqueue_async(2, async fun() {
					await tasks.delay(5)
					order = order + "a"
				})
				queue.enqueue(2, fun() { order = order + "b" })
				await queue.run()
				order
			}
			""";
		Assert.Equal(KValue.Str("abc"), StdPipeline.RunAsync(source, "probe"));
	}
}
