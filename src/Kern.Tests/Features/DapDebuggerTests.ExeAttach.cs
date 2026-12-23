using System.Diagnostics;
using System.Text.Json.Nodes;
using Kern.Tests.Features.Support;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class DapDebuggerTests
{
	private const string ExeAttachSource = """
		fun main(list<str> args) -> i32 {
			var value = 7
			println(args[0])
			value * 2
		}
		""";

	[Fact]
	public async Task Dap_stdio_attaches_to_self_built_exe_and_maps_sources()
	{
		using ExeDebugHost host = ExeDebugHost.BuildAndStart(ExeAttachSource, "--debug-wait", "hello");
		string sourcePath = Path.Combine(host.Root, "src", "main.kern");
		var cancellation = TestContext.Current.CancellationToken;
		using Process adapter = StartCli("debug", "--dap-stdio", "--attach", host.ProcessId.ToString());
		try
		{
			await Task.Run(() =>
			{
				Stream input = adapter.StandardInput.BaseStream;
				Stream output = adapter.StandardOutput.BaseStream;
				ReadUntil(output, "response", Send(input, "initialize", new JsonObject()));
				ReadUntil(output, "response", Send(input, "attach", new JsonObject()));
				ReadUntil(output, "event", eventName: "initialized");
				var breakpoints = ReadUntil(output, "response", Send(input, "setBreakpoints", new JsonObject
				{
					["source"] = new JsonObject { ["path"] = sourcePath },
					["breakpoints"] = new JsonArray(new JsonObject { ["line"] = 3 }),
				}));
				Assert.True((bool?)breakpoints["success"]);
				ReadUntil(output, "response", Send(input, "configurationDone", new JsonObject()));
				var stopped = ReadUntil(output, "event", eventName: "stopped");
				Assert.Equal("pause", (string?)stopped["body"]?["reason"]);
				ReadUntil(output, "response", Send(input, "continue", new JsonObject { ["threadId"] = 1 }));
				stopped = ReadUntil(output, "event", eventName: "stopped");
				Assert.Equal("breakpoint", (string?)stopped["body"]?["reason"]);

				var stack = ReadUntil(output, "response", Send(input, "stackTrace", new JsonObject { ["threadId"] = 1 }));
				Assert.Equal(sourcePath, (string?)stack["body"]?["stackFrames"]?[0]?["source"]?["path"]);
				int frameId = (int?)stack["body"]?["stackFrames"]?[0]?["id"] ?? -1;
				Assert.True(frameId >= 0);
				int locals = (frameId * 3) + 1;
				var variables = ReadUntil(output, "response", Send(input, "variables", new JsonObject
				{
					["variablesReference"] = locals,
				}));
				var values = variables["body"]!["variables"]!.AsArray();
				Assert.Contains(values, item => (string?)item?["name"] == "value" && (string?)item?["value"] == "7");

				var set = ReadUntil(output, "response", Send(input, "setVariable", new JsonObject
				{
					["variablesReference"] = locals,
					["name"] = "value",
					["value"] = "21",
				}));
				Assert.True((bool?)set["success"]);
				Assert.Equal("21", (string?)set["body"]?["value"]);
				ReadUntil(output, "response", Send(input, "continue", new JsonObject { ["threadId"] = 1 }));
				ReadUntil(output, "event", eventName: "terminated");
			}, cancellation).WaitAsync(TimeSpan.FromSeconds(25), cancellation);

			Assert.Equal("hello", await Task.Run(() => host.ReadOutputLine(TimeSpan.FromSeconds(10)), cancellation)
				.WaitAsync(TimeSpan.FromSeconds(15), cancellation));
			Assert.Equal(42, await Task.Run(() => host.Finish(TimeSpan.FromSeconds(20)), cancellation)
				.WaitAsync(TimeSpan.FromSeconds(25), cancellation));
		}
		finally
		{
			if (!adapter.HasExited)
				adapter.Kill();
		}
	}
}
