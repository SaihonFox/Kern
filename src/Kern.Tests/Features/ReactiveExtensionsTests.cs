using Kern.Cli;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class ReactiveExtensionsTests
{
	[Fact]
	public void Combine_compute_and_await_stream_events()
	{
		const string source = """
			use kern.reactive[event_stream, computed]

			async fun main {
				var source = event_stream<i32>()
				var other = event_stream<str>()
				var joined = source.combine<str, str>(other, fun(i32 n, str s) -> str f"${n}${s}")
				var listener = joined.listen(fun(str s) { println(s) })
				var fast = source.throttle(60000)
				fast.subscribe(fun(i32 n) { println(f"t${n}") })
				var slow = source.debounce(5)
				var last = slow.next_value()
				var prop = computed<i32, i32>(2, source.updates, fun(i32 n) -> i32 n * 2)
				println(prop.value)
				var pending = source.next_value()
				source.emit(1)
				other.emit("a")
				source.emit(2)
				other.emit("b")
				println(prop.value)
				listener.dispose()
				listener.dispose()
				prop.dispose()
				source.emit(3)
				println(await pending)
				println(await last)
				println(prop.value)
				joined.dispose()
				fast.dispose()
				slow.dispose()
				println(source.updates.len)
				println(other.updates.len)
				var closing = other.next_value()
				other.dispose()
				println(await closing == nil)
			}
			""";
		Assert.Equal("4\nt1\n1a\n2a\n2b\n4\n1\n3\n4\n0\n0\ntrue\n", Run(source));
	}

	[Fact]
	public void Disposing_derivations_removes_their_upstream_handlers()
	{
		const string source = """
			use kern.reactive[event_stream]

			fun main {
				var source = event_stream<i32>()
				var selected = source.filter(fun(i32 n) -> bool n > 0)
				var mapped = selected.map<i32>(fun(i32 n) -> i32 n * 2)
				mapped.subscribe(fun(i32 n) { println(n) })
				source.emit(1)
				mapped.dispose()
				mapped.dispose()
				println(selected.updates.len)
				selected.dispose()
				println(source.updates.len)
				source.emit(2)
			}
			""";
		Assert.Equal("2\n0\n0\n", Run(source));
	}

	private static string Run(string source)
	{
		string directory = Directory.CreateTempSubdirectory("kern-libraries-").FullName;
		TextWriter previous = Console.Out;
		try
		{
			string path = Path.Combine(directory, "app.kern");
			File.WriteAllText(path, source);
			using var output = new StringWriter();
			using var error = new StringWriter();
			Console.SetOut(output);
			int code = KernCli.Run(["run", path], output, error);
			Assert.True(code == 0, error.ToString());
			return output.ToString().Replace("\r\n", "\n");
		}
		finally
		{
			Console.SetOut(previous);
			Directory.Delete(directory, recursive: true);
		}
	}
}
