using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Kern.Bytecode;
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

	[Fact]
	public async Task Tcp_launch_clients_share_the_vm_and_receive_the_exit()
	{
		using var host = RemoteDebugHost.LaunchDap(0);
		using var first = Connect(host.Port);
		using var second = Connect(host.Port);
		first.ReceiveTimeout = second.ReceiveTimeout = 5000;
		first.SendTimeout = second.SendTimeout = 5000;
		var primary = first.GetStream();
		var peer = second.GetStream();
		Launch(primary, stopOnEntry: true);
		Assert.True(host.WaitForDebugger(TestContext.Current.CancellationToken));

		var entry = new FunctionDef { Name = "main" };
		Assert.True(host.ShouldPause(entry, 0, 5, 1));
		var pause = new DebugPauseInfo { Function = "main", Line = 5, Stack = [], Locals = [] };
		var cancellation = TestContext.Current.CancellationToken;
		var vm = Task.Run(() => host.Pause(pause), cancellation);
		Assert.Equal("entry", (string?)ReadUntil(primary, "event", eventName: "stopped")["body"]?["reason"]);

		Launch(peer, stopOnEntry: false);
		ReadUntil(peer, "event", eventName: "stopped");
		ReadUntil(peer, "response", Send(peer, "next", new JsonObject { ["threadId"] = 1 }));
		ReadUntil(primary, "event", eventName: "continued");
		Assert.True(await vm.WaitAsync(TimeSpan.FromSeconds(5), cancellation));
		ReadUntil(primary, "response", Send(primary, "disconnect", new JsonObject()));
		host.Complete(42);
		Assert.Equal(42, (int?)ReadUntil(peer, "event", eventName: "exited")["body"]?["exitCode"]);
		ReadUntil(peer, "event", eventName: "terminated");

		static void Launch(NetworkStream stream, bool stopOnEntry)
		{
			ReadUntil(stream, "response", Send(stream, "initialize", new JsonObject()));
			ReadUntil(stream, "response", Send(stream, "launch", new JsonObject { ["stopOnEntry"] = stopOnEntry }));
			ReadUntil(stream, "event", eventName: "initialized");
			ReadUntil(stream, "response", Send(stream, "configurationDone", new JsonObject()));
		}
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
