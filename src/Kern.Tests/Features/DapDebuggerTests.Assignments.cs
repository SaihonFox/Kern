using System.Text.Json.Nodes;
using Kern.Cli;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class DapDebuggerTests
{
	[Fact]
	public void Dap_set_variable_and_evaluate_assignment_change_the_program_value()
	{
		const string source = """
			fun main() -> i32 {
				var value = 7
				var doubled = value * 2
				doubled
			}
			""";

		int port = FreePort();
		string file = Path.Combine(Path.GetTempPath(), "kern-dap-assign-" + Guid.NewGuid().ToString("N") + ".kern");
		File.WriteAllText(file, source);
		var stdout = new StringWriter();
		var stderr = new StringWriter();
		var exitCode = -1;
		var server = new Thread(() =>
		{
			exitCode = KernCli.Run(["debug", "--dap", port.ToString(), file], stdout, stderr);
		})
		{
			IsBackground = true,
		};
		server.Start();

		try
		{
			using var client = Connect(port);
			using var stream = client.GetStream();
			stream.ReadTimeout = 15_000;

			int initialize = Send(stream, "initialize", new JsonObject());
			JsonObject capabilityResponse = ReadUntil(stream, "response", initialize);
			Assert.True((bool?)capabilityResponse["success"]);
			Assert.True((bool?)capabilityResponse["body"]?["supportsSetVariable"]);

			Send(stream, "launch", new JsonObject { ["stopOnEntry"] = false });
			ReadUntil(stream, "event", 0, "initialized");

			int breakpoints = Send(stream, "setBreakpoints", new JsonObject
			{
				["source"] = new JsonObject { ["path"] = file },
				["breakpoints"] = new JsonArray(new JsonObject { ["line"] = 3 }),
			});
			Assert.True((bool?)ReadUntil(stream, "response", breakpoints)["success"]);

			int configuration = Send(stream, "configurationDone", new JsonObject());
			ReadUntil(stream, "response", configuration);
			var stopped = ReadUntil(stream, "event", 0, "stopped");
			Assert.Equal("breakpoint", (string?)stopped["body"]?["reason"]);

			int stack = Send(stream, "stackTrace", new JsonObject { ["threadId"] = 1 });
			JsonArray frames = ReadUntil(stream, "response", stack)["body"]!["stackFrames"]!.AsArray();
			int frameId = (int?)frames[0]?["id"] ?? -1;
			Assert.True(frameId >= 0);

			int scopesRequest = Send(stream, "scopes", new JsonObject { ["frameId"] = frameId });
			JsonArray scopes = ReadUntil(stream, "response", scopesRequest)["body"]!["scopes"]!.AsArray();
			JsonNode? localsScope = scopes.First(scope => (string?)scope?["name"] == "Локальные");
			int localsReference = (int?)localsScope?["variablesReference"] ?? 0;
			Assert.True(localsReference > 0);

			int variables = Send(stream, "variables", new JsonObject { ["variablesReference"] = localsReference });
			JsonArray values = ReadUntil(stream, "response", variables)["body"]!["variables"]!.AsArray();
			JsonNode? value = values.First(item => (string?)item?["name"] == "value");
			Assert.Equal("7", (string?)value?["value"]);
			Assert.Equal("value", (string?)value?["evaluateName"]);

			int setVariable = Send(stream, "setVariable", new JsonObject
			{
				["variablesReference"] = localsReference,
				["name"] = "value",
				["value"] = "21",
			});
			JsonObject setResponse = ReadUntil(stream, "response", setVariable);
			Assert.True((bool?)setResponse["success"]);
			Assert.Equal("21", (string?)setResponse["body"]?["value"]);

			int evaluate = Send(stream, "evaluate", new JsonObject
			{
				["expression"] = "set value = value + 10",
				["frameId"] = frameId,
			});
			JsonObject evaluateResponse = ReadUntil(stream, "response", evaluate);
			Assert.True((bool?)evaluateResponse["success"]);
			Assert.Equal("31", (string?)evaluateResponse["body"]?["result"]);

			int read = Send(stream, "evaluate", new JsonObject
			{
				["expression"] = "value",
				["frameId"] = frameId,
			});
			Assert.Equal("31", (string?)ReadUntil(stream, "response", read)["body"]?["result"]);

			int missing = Send(stream, "setVariable", new JsonObject
			{
				["variablesReference"] = localsReference,
				["name"] = "missing",
				["value"] = "1",
			});
			Assert.False((bool?)ReadUntil(stream, "response", missing)["success"]);

			int execution = Send(stream, "setVariable", new JsonObject
			{
				["variablesReference"] = (frameId * 3) + 3,
				["name"] = "Функция",
				["value"] = "x",
			});
			Assert.False((bool?)ReadUntil(stream, "response", execution)["success"]);

			int badType = Send(stream, "evaluate", new JsonObject
			{
				["expression"] = "value = \"str\"",
				["frameId"] = frameId,
			});
			Assert.False((bool?)ReadUntil(stream, "response", badType)["success"]);

			int badTarget = Send(stream, "evaluate", new JsonObject
			{
				["expression"] = "missing = 1",
				["frameId"] = frameId,
			});
			Assert.False((bool?)ReadUntil(stream, "response", badTarget)["success"]);

			int continueRequest = Send(stream, "continue", new JsonObject { ["threadId"] = 1 });
			Assert.True((bool?)ReadUntil(stream, "response", continueRequest)["success"]);

			Assert.True(server.Join(TimeSpan.FromSeconds(20)), "программа должна завершиться");
			Assert.Equal(string.Empty, stderr.ToString());
			Assert.Equal(62, exitCode);
		}
		finally
		{
			File.Delete(file);
		}
	}
}
