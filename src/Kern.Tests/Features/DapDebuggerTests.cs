using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Kern.Cli;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Удалённая отладка по DAP (<c>kernc debug --dap &lt;порт&gt;</c>): подключение по TCP,
/// точки останова, стек, вычисление выражения и продолжение.
/// </summary>
[Collection("timing")]
public sealed partial class DapDebuggerTests
{
	[Fact]
	public async Task Dap_stdio_can_attach_to_a_short_program_before_main_runs()
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-dap-wait-" + Guid.NewGuid().ToString("N") + ".kern");
		File.WriteAllText(file, "fun main() { println(\"ran\") }");
		var cancellation = TestContext.Current.CancellationToken;
		try
		{
			using var target = StartCli("run", "--debug-wait", file);
			try
			{
				string? announcement;
				do
				{
					announcement = await target.StandardError.ReadLineAsync(cancellation).AsTask()
						.WaitAsync(TimeSpan.FromSeconds(15), cancellation);
					Assert.NotNull(announcement);
				}
				while (!announcement.Contains("перед запуском программы", StringComparison.Ordinal));

				Task<string?> printed = target.StandardOutput.ReadLineAsync(cancellation).AsTask();
				Assert.False(target.HasExited);
				using var adapter = StartCli("debug", "--dap-stdio", "--attach", target.Id.ToString());
				try
				{
					await Task.Run(() =>
					{
						Stream input = adapter.StandardInput.BaseStream;
						Stream output = adapter.StandardOutput.BaseStream;
						ReadUntil(output, "response", Send(input, "initialize", new JsonObject()));
						ReadUntil(output, "response", Send(input, "attach", new JsonObject()));
						ReadUntil(output, "event", eventName: "initialized");
						Assert.False(printed.IsCompleted);

						ReadUntil(output, "response", Send(input, "configurationDone", new JsonObject()));
						ReadUntil(output, "event", eventName: "stopped");
						Assert.False(printed.IsCompleted);
						ReadUntil(output, "response", Send(input, "continue", new JsonObject { ["threadId"] = 1 }));
						ReadUntil(output, "event", eventName: "terminated");
					}, cancellation).WaitAsync(TimeSpan.FromSeconds(18), cancellation);

					Assert.Equal("ran", await printed.WaitAsync(TimeSpan.FromSeconds(5), cancellation));
					await target.WaitForExitAsync(cancellation).WaitAsync(TimeSpan.FromSeconds(5), cancellation);
					Assert.Equal(0, target.ExitCode);
				}
				finally
				{
					if (!adapter.HasExited)
						adapter.Kill();
				}
			}
			finally
			{
				if (!target.HasExited)
					target.Kill();
			}
		}
		finally
		{
			File.Delete(file);
		}
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Dap_stdio_attaches_by_pid_and_disconnects_as_requested(bool terminate)
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-dap-attach-" + Guid.NewGuid().ToString("N") + ".kern");
		string finish = file + ".finish";
		File.WriteAllText(file, """
			async fun main(list<str> args) {
				var counter = 7
				println("ready")
				loop !file.exists(args[0]) {
					counter += 1
					await tasks.delay(15)
				}
			}
			""");
		var cancellation = TestContext.Current.CancellationToken;
		try
		{
			using var target = StartCli("run", "--debug", file, finish);
			try
			{
				string? ready = await target.StandardOutput.ReadLineAsync(cancellation).AsTask()
					.WaitAsync(TimeSpan.FromSeconds(15), cancellation);
				Assert.Equal("ready", ready);
				using var adapter = StartCli("debug", "--dap-stdio", "--attach", target.Id.ToString());
				try
				{
					await Task.Run(() =>
					{
						Stream input = adapter.StandardInput.BaseStream;
						Stream output = adapter.StandardOutput.BaseStream;
						ReadUntil(output, "response", Send(input, "initialize", new JsonObject()));
						ReadUntil(output, "response", Send(input, "attach", new JsonObject()));
						ReadUntil(output, "event", eventName: "initialized");
						ReadUntil(output, "response", Send(input, "setBreakpoints", new JsonObject
						{
							["source"] = new JsonObject { ["path"] = file },
							["breakpoints"] = new JsonArray(new JsonObject { ["line"] = 5 }),
						}));
						ReadUntil(output, "response", Send(input, "configurationDone", new JsonObject()));
						Assert.Equal("pause", (string?)ReadUntil(output, "event", eventName: "stopped")["body"]?["reason"]);
						ReadUntil(output, "response", Send(input, "continue", new JsonObject { ["threadId"] = 1 }));
						Assert.Equal("breakpoint", (string?)ReadUntil(output, "event", eventName: "stopped")["body"]?["reason"]);
						var stack = ReadUntil(output, "response", Send(input, "stackTrace", new JsonObject { ["threadId"] = 1 }));
						Assert.Equal(file, (string?)stack["body"]?["stackFrames"]?[0]?["source"]?["path"]);
						var values = ReadUntil(output, "response", Send(input, "variables", new JsonObject { ["variablesReference"] = 1 }));
						Assert.Contains(values["body"]!["variables"]!.AsArray(), value => (string?)value?["name"] == "counter");
						var disconnected = ReadUntil(output, "response", Send(input, "disconnect", new JsonObject
						{
							["terminateDebuggee"] = terminate,
						}));
						Assert.True((bool?)disconnected["success"]);
					}, cancellation).WaitAsync(TimeSpan.FromSeconds(18), cancellation);

					await adapter.WaitForExitAsync(cancellation).WaitAsync(TimeSpan.FromSeconds(8), cancellation);
					Assert.Equal(0, adapter.ExitCode);
					if (!terminate)
					{
						Assert.False(target.HasExited);
						File.WriteAllText(finish, "");
					}
					await target.WaitForExitAsync(cancellation).WaitAsync(TimeSpan.FromSeconds(8), cancellation);
					Assert.Equal(terminate ? 130 : 0, target.ExitCode);
				}
				finally
				{
					if (!adapter.HasExited)
						adapter.Kill();
				}
			}
			finally
			{
				if (!target.HasExited)
					target.Kill();
			}
		}
		finally
		{
			File.Delete(file);
			File.Delete(finish);
		}
	}

	private static Process StartCli(params string[] arguments)
	{
		var start = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,
			OperatingSystem.IsWindows() ? "kernc.exe" : "kernc"))
		{
			UseShellExecute = false,
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		foreach (string argument in arguments)
			start.ArgumentList.Add(argument);
		return Process.Start(start)!;
	}

	[Fact]
	public async Task Dap_stdio_launch_routes_program_output_and_preserves_arguments()
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-dap-" + Guid.NewGuid().ToString("N") + ".kern");
		File.WriteAllText(file, "fun main(list<str> args) { println(args[0]) }");
		var start = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,
			OperatingSystem.IsWindows() ? "kernc.exe" : "kernc"))
		{
			UseShellExecute = false,
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		foreach (string argument in new[] { "debug", "--dap-stdio", file, "--", "--time" })
			start.ArgumentList.Add(argument);
		try
		{
			using var process = Process.Start(start)!;
			try
			{
				var cancellation = TestContext.Current.CancellationToken;
				await Task.Run(() =>
				{
					Stream input = process.StandardInput.BaseStream;
					Stream output = process.StandardOutput.BaseStream;
					int initialize = Send(input, "initialize", new JsonObject());
					ReadUntil(output, "response", initialize);
					Send(input, "launch", new JsonObject { ["stopOnEntry"] = true });
					ReadUntil(output, "event", eventName: "initialized");
					int configuration = Send(input, "configurationDone", new JsonObject());
					ReadUntil(output, "response", configuration);
					var stopped = ReadUntil(output, "event", eventName: "stopped");
					Assert.Equal("entry", (string?)stopped["body"]?["reason"]);
					int stack = Send(input, "stackTrace", new JsonObject { ["threadId"] = 1 });
					var frames = ReadUntil(output, "response", stack);
					Assert.Equal(file, (string?)frames["body"]?["stackFrames"]?[0]?["source"]?["path"]);
					Send(input, "continue", new JsonObject { ["threadId"] = 1 });
					var printed = ReadUntil(output, "event", eventName: "output");
					Assert.Equal("--time", ((string?)printed["body"]?["output"])?.Trim());
					ReadUntil(output, "event", eventName: "terminated");
				}, cancellation).WaitAsync(TimeSpan.FromSeconds(15), cancellation);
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

	[Fact]
	public void Dap_client_stops_evaluates_and_continues()
	{
		const string source = """
			type Point(i32 x) {
				fun double() -> i32 x * 2
			}

			fun main {
				var point = Point(21)
				point.double()
			}
			""";

		int port = FreePort();
		string file = Path.Combine(Path.GetTempPath(), "kern-dap-" + Guid.NewGuid().ToString("N") + ".kern");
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
			JsonObject initialized = ReadUntil(stream, "response", initialize);
			Assert.True((bool?)initialized["success"]);

			int launch = Send(stream, "launch", new JsonObject { ["stopOnEntry"] = false });
			ReadUntil(stream, "event", 0, "initialized");

			int breakpoints = Send(stream, "setBreakpoints", new JsonObject
			{
				["source"] = new JsonObject { ["path"] = file },
				["breakpoints"] = new JsonArray(new JsonObject { ["line"] = 7 }),
			});
			Assert.True((bool?)ReadUntil(stream, "response", breakpoints)["success"]);

			int configuration = Send(stream, "configurationDone", new JsonObject());
			ReadUntil(stream, "response", configuration);

			JsonObject stopped = ReadUntil(stream, "event", 0, "stopped");
			Assert.Equal("breakpoint", (string?)stopped["body"]?["reason"]);

			int stack = Send(stream, "stackTrace", new JsonObject { ["threadId"] = 1 });
			JsonObject stackResponse = ReadUntil(stream, "response", stack);
			Assert.Equal("main", (string?)stackResponse["body"]?["stackFrames"]?[0]?["name"]);

			int evaluate = Send(stream, "evaluate", new JsonObject { ["expression"] = "point.x" });
			JsonObject evaluateResponse = ReadUntil(stream, "response", evaluate);
			Assert.Equal("21", (string?)evaluateResponse["body"]?["result"]);

			int continueRequest = Send(stream, "continue", new JsonObject { ["threadId"] = 1 });
			Assert.True((bool?)ReadUntil(stream, "response", continueRequest)["success"]);

			Assert.True(server.Join(TimeSpan.FromSeconds(20)), "программа должна завершиться");
			Assert.Equal(string.Empty, stderr.ToString());
			Assert.Equal(0, exitCode);
		}
		finally
		{
			File.Delete(file);
		}
	}

	[Fact]
	public void Dap_pause_request_stops_a_running_program()
	{
		const string source = """
			fun main {
				var total = 0
				loop total < 5000000 {
					total += 1
				}
				println(total)
			}
			""";

		int port = FreePort();
		string file = Path.Combine(Path.GetTempPath(), "kern-dap-" + Guid.NewGuid().ToString("N") + ".kern");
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
			ReadUntil(stream, "response", initialize);

			Send(stream, "launch", new JsonObject { ["stopOnEntry"] = false });
			ReadUntil(stream, "event", 0, "initialized");

			int configuration = Send(stream, "configurationDone", new JsonObject());
			ReadUntil(stream, "response", configuration);

			int pause = Send(stream, "pause", new JsonObject { ["threadId"] = 1 });
			Assert.True((bool?)ReadUntil(stream, "response", pause)["success"]);

			JsonObject stopped = ReadUntil(stream, "event", 0, "stopped");
			Assert.Equal("pause", (string?)stopped["body"]?["reason"]);

			int stack = Send(stream, "stackTrace", new JsonObject { ["threadId"] = 1 });
			Assert.Equal("main", (string?)ReadUntil(stream, "response", stack)["body"]?["stackFrames"]?[0]?["name"]);

			int continueRequest = Send(stream, "continue", new JsonObject { ["threadId"] = 1 });
			Assert.True((bool?)ReadUntil(stream, "response", continueRequest)["success"]);

			Assert.True(server.Join(TimeSpan.FromSeconds(60)), "программа должна завершиться");
			Assert.Equal(string.Empty, stderr.ToString());
			Assert.Equal(0, exitCode);
		}
		finally
		{
			File.Delete(file);
		}
	}

	[Fact]
	public async Task Dap_pause_request_stops_a_program_waiting_in_await()
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-dap-idle-" + Guid.NewGuid().ToString("N") + ".kern");
		File.WriteAllText(file, """
			async fun main {
				println("ready")
				await tasks.delay(30000)
				println("done")
			}
			""");
		var cancellation = TestContext.Current.CancellationToken;
		try
		{
			using var target = StartCli("run", "--debug", file);
			try
			{
				string? ready = await target.StandardOutput.ReadLineAsync(cancellation).AsTask()
					.WaitAsync(TimeSpan.FromSeconds(15), cancellation);
				Assert.Equal("ready", ready);

				using var adapter = StartCli("debug", "--dap-stdio", "--attach", target.Id.ToString());
				try
				{
					await Task.Run(() =>
					{
						Stream input = adapter.StandardInput.BaseStream;
						Stream output = adapter.StandardOutput.BaseStream;
						ReadUntil(output, "response", Send(input, "initialize", new JsonObject()));
						ReadUntil(output, "response", Send(input, "attach", new JsonObject()));
						ReadUntil(output, "event", eventName: "initialized");
						ReadUntil(output, "response", Send(input, "configurationDone", new JsonObject()));
						// Программа уже припаркована на await: остановка приходит из простоя.
						var stopped = ReadUntil(output, "event", eventName: "stopped");
						Assert.Equal("pause", (string?)stopped["body"]?["reason"]);
						var stack = ReadUntil(output, "response", Send(input, "stackTrace", new JsonObject
						{
							["threadId"] = 1,
						}));
						Assert.Equal("main", (string?)stack["body"]?["stackFrames"]?[0]?["name"]);

						ReadUntil(output, "response", Send(input, "continue", new JsonObject { ["threadId"] = 1 }));
						// Явный pause тоже должен сработать в простое, а не ждать 30 секунд.
						ReadUntil(output, "response", Send(input, "pause", new JsonObject { ["threadId"] = 1 }));
						var paused = ReadUntil(output, "event", 0, "stopped");
						Assert.Equal("pause", (string?)paused["body"]?["reason"]);
						var again = ReadUntil(output, "response", Send(input, "stackTrace", new JsonObject
						{
							["threadId"] = 1,
						}));
						Assert.Equal("main", (string?)again["body"]?["stackFrames"]?[0]?["name"]);

						var disconnected = ReadUntil(output, "response", Send(input, "disconnect", new JsonObject
						{
							["terminateDebuggee"] = true,
						}));
						Assert.True((bool?)disconnected["success"]);
					}, cancellation).WaitAsync(TimeSpan.FromSeconds(18), cancellation);

					await adapter.WaitForExitAsync(cancellation).WaitAsync(TimeSpan.FromSeconds(8), cancellation);
					Assert.Equal(0, adapter.ExitCode);
					await target.WaitForExitAsync(cancellation).WaitAsync(TimeSpan.FromSeconds(8), cancellation);
					Assert.Equal(130, target.ExitCode);
				}
				finally
				{
					if (!adapter.HasExited)
						adapter.Kill();
				}
			}
			finally
			{
				if (!target.HasExited)
					target.Kill();
			}
		}
		finally
		{
			File.Delete(file);
		}
	}

	[Fact]
	public async Task Dap_allows_a_second_client_after_a_clean_disconnect()
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-dap-reattach-" + Guid.NewGuid().ToString("N") + ".kern");
		string finish = file + ".finish";
		File.WriteAllText(file, """
			async fun main(list<str> args) {
				var counter = 7
				println("ready")
				loop !file.exists(args[0]) {
					counter += 1
					await tasks.delay(15)
				}
			}
			""");
		var cancellation = TestContext.Current.CancellationToken;
		try
		{
			using var target = StartCli("run", "--debug", file, finish);
			try
			{
				string? ready = await target.StandardOutput.ReadLineAsync(cancellation).AsTask()
					.WaitAsync(TimeSpan.FromSeconds(15), cancellation);
				Assert.Equal("ready", ready);

				await Task.Run(() => AttachAndContinue(target.Id, terminate: false), cancellation)
					.WaitAsync(TimeSpan.FromSeconds(18), cancellation);
				Assert.False(target.HasExited);

				await Task.Run(() => AttachAndContinue(target.Id, terminate: true), cancellation)
					.WaitAsync(TimeSpan.FromSeconds(18), cancellation);
				await target.WaitForExitAsync(cancellation).WaitAsync(TimeSpan.FromSeconds(8), cancellation);
				Assert.Equal(130, target.ExitCode);
			}
			finally
			{
				if (!target.HasExited)
					target.Kill();
			}
		}
		finally
		{
			File.Delete(file);
			File.Delete(finish);
		}
	}

	/// <summary>Один DAP-клиент: подключение по PID, остановка на входе, continue, отключение.</summary>
	private static void AttachAndContinue(int pid, bool terminate)
	{
		using Process adapter = StartCli("debug", "--dap-stdio", "--attach", pid.ToString());
		try
		{
			Stream input = adapter.StandardInput.BaseStream;
			Stream output = adapter.StandardOutput.BaseStream;
			ReadUntil(output, "response", Send(input, "initialize", new JsonObject()));
			ReadUntil(output, "response", Send(input, "attach", new JsonObject()));
			ReadUntil(output, "event", eventName: "initialized");
			ReadUntil(output, "response", Send(input, "configurationDone", new JsonObject()));
			var stopped = ReadUntil(output, "event", eventName: "stopped");
			Assert.Equal("pause", (string?)stopped["body"]?["reason"]);
			ReadUntil(output, "response", Send(input, "stackTrace", new JsonObject { ["threadId"] = 1 }));
			ReadUntil(output, "response", Send(input, "continue", new JsonObject { ["threadId"] = 1 }));
			var disconnected = ReadUntil(output, "response", Send(input, "disconnect", new JsonObject
			{
				["terminateDebuggee"] = terminate,
			}));
			Assert.True((bool?)disconnected["success"]);
			Assert.True(adapter.WaitForExit(10_000), "адаптер должен завершиться");
			Assert.Equal(0, adapter.ExitCode);
		}
		finally
		{
			if (!adapter.HasExited)
				adapter.Kill();
		}
	}

	private static int FreePort()
	{
		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		int port = ((IPEndPoint)listener.LocalEndpoint).Port;
		listener.Stop();
		return port;
	}

	private static TcpClient Connect(int port)
	{
		Exception? last = null;
		for (var attempt = 0; attempt < 100; attempt++)
		{
			try
			{
				var client = new TcpClient();
				client.Connect(IPAddress.Loopback, port);
				return client;
			}
			catch (SocketException exception)
			{
				last = exception;
				Thread.Sleep(50);
			}
		}

		throw new TimeoutException($"DAP-сервер не поднялся на порту {port}", last);
	}

	private static int Send(Stream stream, string command, JsonObject arguments)
	{
		int sequence = Interlocked.Increment(ref _sequence);
		var message = new JsonObject
		{
			["seq"] = sequence,
			["type"] = "request",
			["command"] = command,
			["arguments"] = arguments,
		};
		byte[] body = Encoding.UTF8.GetBytes(message.ToJsonString());
		byte[] header = Encoding.ASCII.GetBytes($"Content-Length: {body.Length}\r\n\r\n");
		stream.Write(header);
		stream.Write(body);
		stream.Flush();
		return sequence;
	}

	private static int _sequence;

	private static JsonObject ReadUntil(
		Stream stream,
		string type,
		int requestSequence = 0,
		string? eventName = null)
	{
		while (true)
		{
			JsonObject message = Read(stream);
			if ((string?)message["type"] != type)
				continue;
			if (type == "response" && requestSequence != 0 && (int?)message["request_seq"] != requestSequence)
				continue;
			if (eventName is not null && (string?)message["event"] != eventName)
				continue;
			return message;
		}
	}

	private static JsonObject Read(Stream stream)
	{
		int length = -1;
		while (true)
		{
			string? line = ReadLine(stream);
			if (line is null)
				throw new IOException("DAP: соединение закрыто");
			if (line.Length == 0)
				break;
			if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
				length = int.Parse(line["Content-Length:".Length..].Trim());
		}

		var body = new byte[length];
		var read = 0;
		while (read < length)
		{
			int chunk = stream.Read(body, read, length - read);
			if (chunk <= 0)
				throw new IOException("DAP: соединение закрыто");
			read += chunk;
		}

		return (JsonObject)JsonNode.Parse(body)!;
	}

	private static string? ReadLine(Stream stream)
	{
		var builder = new StringBuilder();
		while (true)
		{
			int value = stream.ReadByte();
			if (value < 0)
				return null;
			if (value == '\n')
				return builder.ToString().TrimEnd('\r');
			builder.Append((char)value);
		}
	}
}
