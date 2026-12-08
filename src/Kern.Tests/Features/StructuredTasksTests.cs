using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class StructuredTasksTests
{
	[Fact]
	public void Scope_drains_children_after_the_body_returns()
	{
		const string source = """
			fun worker_result(cancel_token token) -> task<i32> tasks.from_result(17)

			async fun probe() -> bool {
				var finished = false
				await tasks.scope(async fun(task_group group) {
					group.start(worker_result)
					group.start(async fun(cancel_token token) {
						await tasks.delay(5)
						finished = !token.cancelled
					})
				})
				finished
			}
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.RunAsync(source, "probe"));
	}

	[Fact]
	public void First_failure_cancels_the_sibling_and_waits_for_cleanup()
	{
		const string source = """
			async fun probe() -> bool {
				var cleaned = shared<bool>(false)
				var scoped = tasks.scope(async fun(task_group group) {
					group.start(async fun(cancel_token token) {
						await token.wait()
						await tasks.delay(5)
						cleaned.value = true
					})
					group.start(async fun(cancel_token token) {
						panic("ошибка дочерней задачи")
					})
				})
				loop !scoped.done { await tasks.delay(1) }
				scoped.failed && scoped.error! == "ошибка дочерней задачи" && cleaned.value
			}
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.RunAsync(source, "probe"));
	}

	[Theory]
	[InlineData("parent.cancel()")]
	[InlineData("scoped.cancel()")]
	public void Parent_or_scope_cancellation_waits_for_children(string cancellation)
	{
		string source = $$"""
			async fun probe() -> bool {
				var cleaned = shared<bool>(false)
				var parent = cancel_token()
				var scoped = tasks.scope(async fun(task_group group) {
					group.start(async fun(cancel_token token) {
						await token.wait()
						await tasks.delay(5)
						cleaned.value = true
					})
				}, parent)
				{{cancellation}}
				var pending = !scoped.done
				loop !scoped.done { await tasks.delay(1) }
				pending && scoped.cancelled && cleaned.value
			}
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.RunAsync(source, "probe"));
	}

	[Fact]
	public void Already_cancelled_parent_skips_the_scope_body()
	{
		const string source = """
			fun probe() -> bool {
				var parent = cancel_token()
				parent.cancel()
				var scoped = tasks.scope(async fun(task_group group) { panic("тело запустилось") }, parent)
				scoped.done && scoped.cancelled
			}
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "probe"));
	}
}
