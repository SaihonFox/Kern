using Xunit;

namespace Kern.Tests.Features;

public sealed partial class AdvancedDiagnosticsTests
{
	[Fact]
	public void Lint_distinguishes_unrelated_calls_from_argument_reads()
	{
		var (code, _, error) = Run("lint", File("""
			fun log_number(i32 value) { println(value) }
			fun main {
				var x = 1
				log_number(0)
				x = 2
				log_number(x + 1)
				x = 3
				println(x)
			}
			"""));
		Assert.True(code == 0, error);
		Assert.Equal(1, error.Split("KRN2609").Length - 1);
	}

	[Fact]
	public void Lint_tracks_worker_reads_until_join()
	{
		var (code, _, error) = Run("lint", File("""
			use kern.threading[thread]
			fun main {
				var number = 2
				var items = [1]
				var alias = items
				var job = thread.spawn(fun -> i32 { number + items[0] })
				number = 3
				alias.add(4)
				println(job.join())
				number = 4
				items.add(5)
				println(number)
			}
			"""));
		Assert.True(code == 0, error);
		Assert.Equal(2, error.Split("KRN2613").Length - 1);
	}

	[Fact]
	public void Lint_tracks_guards_aliases_and_calls()
	{
		var (code, _, error) = Run("lint", File("""
			use kern.io[streamwriter]
			use kern.threading[mutex, thread, worker]
			fun finish(streamwriter output) { output.close() }
			fun send(streamwriter output) { output.write("oops") }
			fun wait_for(worker<i32> task) -> result<i32, str> task.join()
			fun mutate(list<i32> xs) { xs.add(42) }
			fun next_value() -> i32 1
			fun flow(str? text, bool ok) {
				if text { ret }
				println(1)
				var copy = text
				println(copy!)
				var value = 1
				println(value)
				value = next_value()
				if ok { value = 1 } else { value = 2 }
				println(value)
			}
			fun main {
				var sw = streamwriter("demo.txt")
				var alias = sw
				finish(alias)
				send(sw)
				var gate = mutex()
				var items = [1]
				var worker1 = thread.spawn(fun -> i32 {
					if items[0] == 1 {
						var ref1 = items
						mutate(ref1)
					}
					use var held = gate.guard()
					items.add(2)
					1
				})
				use var lock1 = gate.guard()
				if items[0] == 1 { println(wait_for(worker1)) }
			}
			"""));
		Assert.True(code == 0, error);
		string[] codes = ["KRN2609", "KRN2612", "KRN2613", "KRN2620", "KRN2621"];
		foreach (var id in codes)
			Assert.Equal(1, error.Split(id).Length - 1);
		Assert.DoesNotContain("KRN2622", error);
	}

	[Fact]
	public void Lint_excludes_uncertain_writes_and_synchronized_access()
	{
		var (code, _, error) = Run("lint", File("""
			use kern.threading[mutex, thread, conc_list]
			fun change(*str? value) { value = "ok" }
			fun write_ref(*i32 value) {
				value = 1
				value = 2
			}
			fun check(bool ok) {
				str? text = nil
				change(*text)
				println(text!)
				var number = 1
				if ok { number = 2 }
				println(number)
				var counter = 1
				var gate = mutex()
				conc_list<i32> safe = conc_list()
				var task = thread.spawn(fun -> i32 {
					safe.add(2)
					use var held = gate.guard()
					counter = 3
					counter
				})
				counter = 4
				counter = 5
			}
			"""));
		Assert.True(code == 0, error);
		Assert.DoesNotContain("KRN2609", error);
		Assert.DoesNotContain("KRN2612", error);
		Assert.DoesNotContain("KRN2613", error);
	}

	[Fact]
	public void Lint_stream_uses_and_leaks_across_branches()
	{
		var (code, _, error) = Run("lint", File("""
			use kern.io[streamwriter]
			fun check(bool ok) {
				var output = streamwriter("a.txt")
				var alias = output
				if ok { output.close() } else { alias.close() }
				alias.write("bad")
				if ok {
					var local = streamwriter("b.txt")
					local.write("leak")
				}
				var conditional = streamwriter("c.txt")
				if ok { conditional.close() }
				conditional.write("maybe")
			}
			"""));
		Assert.True(code == 0, error);
		Assert.Equal(1, error.Split("KRN2621").Length - 1);
		Assert.Equal(2, error.Split("KRN2622").Length - 1);
	}
}
