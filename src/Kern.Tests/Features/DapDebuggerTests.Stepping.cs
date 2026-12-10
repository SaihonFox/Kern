using System.Text.Json.Nodes;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class DapDebuggerTests
{
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Dap_steps_by_source_line_and_stops_in_the_selected_match_arm(bool enterCall)
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-dap-step-" + Guid.NewGuid().ToString("N") + ".kern");
		File.WriteAllText(file, """
			fun choose(i32 value) -> i32 value + 1
			fun main {
				var input = choose(1)
				var output = match input {
					1 => "первая"
					i32 selected if selected == 2 => "вторая"
					_ => "запасная"
				}
				println(output)
			}
			""");
		try
		{
			using var process = StartCli("debug", "--dap-stdio", file);
			try
			{
				var cancellation = TestContext.Current.CancellationToken;
				await Task.Run(() =>
				{
					Stream input = process.StandardInput.BaseStream;
					Stream output = process.StandardOutput.BaseStream;
					Request("initialize");
					Request("launch", new JsonObject { ["stopOnEntry"] = true });
					ReadUntil(output, "event", eventName: "initialized");
					Request("configurationDone");
					AssertStop("entry", 3);
					if (enterCall)
					{
						Request("stepIn");
						AssertStop("step", 1);
						var args = Request("variables", new JsonObject { ["variablesReference"] = 2 })["body"]!["variables"]!;
						Assert.Contains(args.AsArray(), item =>
							(string?)item?["name"] == "value" && (string?)item?["value"] == "1");
						Request("stepOut");
					}
					else
					{
						Request("next");
					}
					AssertStop("step", 4);
					Request("next");
					AssertStop("step", 6);

					var locals = Request("variables", new JsonObject { ["variablesReference"] = 1 })["body"]!["variables"]!;
					Assert.Contains(locals.AsArray(), item =>
						(string?)item?["name"] == "selected" && (string?)item?["value"] == "2");
					var execution = Request("variables", new JsonObject { ["variablesReference"] = 3 })["body"]!["variables"]!;
					Assert.Contains(execution.AsArray(), item => (string?)item?["name"] == "Следующая инструкция");

					Request("next");
					AssertStop("step", 9);
					Request("continue");
					var printed = ReadUntil(output, "event", eventName: "output");
					Assert.Equal("вторая", ((string?)printed["body"]?["output"])?.Trim());
					ReadUntil(output, "event", eventName: "terminated");

					JsonObject Request(string command, JsonObject? args = null) =>
						ReadUntil(output, "response", Send(input, command, args ?? new JsonObject { ["threadId"] = 1 }));

					void AssertStop(string reason, int line)
					{
						var stopped = ReadUntil(output, "event", eventName: "stopped");
						Assert.Equal(reason, (string?)stopped["body"]?["reason"]);
						var stack = Request("stackTrace");
						Assert.Equal(line, (int?)stack["body"]?["stackFrames"]?[0]?["line"]);
					}
				}, cancellation).WaitAsync(TimeSpan.FromSeconds(18), cancellation);
				await process.WaitForExitAsync(cancellation).WaitAsync(TimeSpan.FromSeconds(5), cancellation);
				Assert.Equal(0, process.ExitCode);
			}
			finally
			{
				if (!process.HasExited)
					process.Kill();
			}
		}
		finally
		{
			File.Delete(file);
		}
	}
}
