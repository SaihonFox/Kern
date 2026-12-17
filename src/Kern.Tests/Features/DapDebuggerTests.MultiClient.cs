using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Kern.Cli.Debug;
using Kern.Vm.Execution;
using Xunit;

namespace Kern.Tests.Features;

public sealed partial class DapDebuggerTests
{
	[Fact]
	public async Task Pid_clients_share_pause_and_resume_and_detach_independently()
	{
		using var host = new RemoteDebugHost(null, "sample.kern");
		using var console = Connect(host, false);
		using var reader = new StreamReader(console.GetStream());
		using var writer = new StreamWriter(console.GetStream(), new UTF8Encoding(false)) { AutoFlush = true };
		void Command(string text) => writer.WriteLine(new JsonObject { ["type"] = "command", ["text"] = text }.ToJsonString());
		void Expect(string type) => Assert.Equal(type, (string?)JsonNode.Parse(reader.ReadLine()!)!["type"]);
		Assert.True(host.ShouldPauseWhileIdle());
		var pause = new DebugPauseInfo { Function = "main", Line = 5, Stack = [], Locals = [] };
		var cancellation = TestContext.Current.CancellationToken;
		var vm = Task.Run(() => host.Pause(pause), cancellation);
		Expect("paused");
		using var dap = Connect(host, true);
		var stream = dap.GetStream();
		ReadUntil(stream, "response", Send(stream, "initialize", new JsonObject()));
		ReadUntil(stream, "response", Send(stream, "attach", new JsonObject()));
		ReadUntil(stream, "event", eventName: "initialized");
		ReadUntil(stream, "response", Send(stream, "configurationDone", new JsonObject()));
		ReadUntil(stream, "event", eventName: "stopped");
		Command("continue");
		Expect("resumed");
		ReadUntil(stream, "event", eventName: "continued");
		Assert.True(await vm.WaitAsync(TimeSpan.FromSeconds(5), cancellation));
		Command("pause");
		Assert.True(SpinWait.SpinUntil(host.ShouldPauseWhileIdle, TimeSpan.FromSeconds(5)));
		vm = Task.Run(() => host.Pause(pause), cancellation);
		Expect("paused");
		ReadUntil(stream, "event", eventName: "stopped");
		ReadUntil(stream, "response", Send(stream, "disconnect", new JsonObject()));
		Command("locals");
		string? line;
		do { line = reader.ReadLine(); } while (line is not null && (string?)JsonNode.Parse(line)!["type"] == "output");
		Assert.Equal("prompt", (string?)JsonNode.Parse(line!)!["type"]);
		Assert.False(vm.IsCompleted);
		Command("quit");
		Expect("detached");
		Assert.True(await vm.WaitAsync(TimeSpan.FromSeconds(5), cancellation));
	}

	private static TcpClient Connect(RemoteDebugHost host, bool dap)
	{
		var endpoint = DebugDiscovery.Find(Environment.ProcessId)!;
		var client = new TcpClient { ReceiveTimeout = 5000, SendTimeout = 5000 };
		client.Connect(IPAddress.Loopback, host.Port);
		var stream = client.GetStream();
		var hello = new JsonObject { ["type"] = "hello", ["token"] = endpoint.Token, ["protocol"] = dap ? "dap" : "console" };
		stream.Write(Encoding.UTF8.GetBytes(hello.ToJsonString() + "\n"));
		using var reader = new StreamReader(stream, leaveOpen: true);
		Assert.Equal("welcome", (string?)JsonNode.Parse(reader.ReadLine()!)!["type"]);
		return client;
	}
}
