using Kern.Cli.Build;
using Kern.Tests.Features.Support;
using Xunit;

namespace Kern.Tests.Features;

public sealed class WasmHttpTests
{
	[Fact]
	public void Browser_links_fetch_methods_and_reply_members_but_wasi_does_not()
	{
		const string source = """
			async fun main() {
				var pending = http.get("/slow")
				pending.cancel()
				println(pending.cancelled)
				println(pending.done)
				println(pending.failed)
				println(pending.error)
				println(await http.post("/", "{}"))
				println(await http.put("/", "{}"))
				println(await http.delete("/"))
				println(await http.post_json("/", 42))
				match await http.request("PATCH", "/", "{}") {
					Ok(reply) => {
						println(reply.status)
						println(reply.body)
						println(reply.headers)
						println(reply.header("Content-Type"))
					}
					Err(message) => println(message)
				}
			}
			""";
		var module = StdPipeline.Compile(source).Module;
		WasmCompiler.CheckProfile(module, browser: true);
		var error = Assert.Throws<BuildException>(() => WasmCompiler.CheckProfile(module));
		Assert.Contains("http.get", error.Message);
		Assert.DoesNotContain("task.cancel", error.Message);
	}
}
