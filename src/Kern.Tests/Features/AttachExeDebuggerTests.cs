using System.Net;
using System.Net.Sockets;
using Kern.Cli;
using Kern.Tests.Features.Support;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Attach по PID к самостоятельно собранному EXE (<c>kernc exe</c>): встроенные флаги
/// <c>--debug</c>/<c>--debug-wait</c>/<c>--debug-port</c>, точки останова, присваивание
/// и отключение через консоль без завершения программы.
/// </summary>
[Collection("timing")]
public sealed class AttachExeDebuggerTests
{
	private const string WaitingSource = """
		fun main(list<str> args) -> i32 {
			var value = 7
			println(args[0])
			println(args[1])
			value * 2
		}
		""";

	private const string RunningSource = """
		async fun main(list<str> args) {
			var counter = 7
			println("ready")
			loop !file.exists(args[0]) {
				counter += 1
				await tasks.delay(15)
			}
		}
		""";

	[Fact]
	public void Console_attach_to_exe_stops_assigns_and_detaches()
	{
		using ExeDebugHost host = ExeDebugHost.BuildAndStart(
			WaitingSource, "--debug-wait", "--", "--time", "second");
		Assert.Contains($"процесс {host.ProcessId}", host.Announcement);
		Assert.True(host.Port > 0);

		var output = new StringWriter();
		var error = new StringWriter();
		TextReader previous = Console.In;
		int code;
		try
		{
			Console.SetIn(new StringReader(
				"break 3\n" +
				"break 5\n" +
				"continue\n" +
				"locals\n" +
				"set value = 21\n" +
				"continue\n" +
				"print(value)\n" +
				"detach\n"));
			code = KernCli.Run(["debug", "--attach", host.ProcessId.ToString()], output, error);
		}
		finally
		{
			Console.SetIn(previous);
		}

		Assert.Equal(0, code);
		Assert.Equal(string.Empty, error.ToString());
		string text = output.ToString();
		Assert.Contains($"подключено к процессу {host.ProcessId}", text);
		Assert.Contains("value = 7", text);
		Assert.Contains("value = 21", text);
		Assert.Contains("отладчик отключён", text);

		Assert.Equal("--time", host.ReadOutputLine(TimeSpan.FromSeconds(10)));
		Assert.Equal("second", host.ReadOutputLine(TimeSpan.FromSeconds(10)));
		Assert.Equal(42, host.Finish(TimeSpan.FromSeconds(20)));
		Assert.Contains("отладка: ожидание подключения", host.Error);
	}

	[Fact]
	public void Console_attach_to_running_exe_uses_the_fixed_debug_port()
	{
		string root = ExeDebugHost.Build(RunningSource);
		string finish = Path.Combine(root, "finish");
		int port = FreePort();
		try
		{
			using ExeDebugHost host = ExeDebugHost.Start(root, "--debug-port", port.ToString(), finish);
			Assert.Equal(port, host.Port);
			Assert.Equal("ready", host.ReadOutputLine(TimeSpan.FromSeconds(10)));

			var output = new StringWriter();
			var error = new StringWriter();
			TextReader previous = Console.In;
			int code;
			try
			{
				Console.SetIn(new StringReader("locals\ndetach\n"));
				code = KernCli.Run(["debug", "--attach", host.ProcessId.ToString()], output, error);
			}
			finally
			{
				Console.SetIn(previous);
			}

			Assert.Equal(0, code);
			Assert.Equal(string.Empty, error.ToString());
			Assert.Contains("counter = ", output.ToString());
			Assert.Contains("отладчик отключён", output.ToString());
			Assert.False(host.Process.HasExited);

			File.WriteAllText(finish, "");
			Assert.Equal(0, host.Finish(TimeSpan.FromSeconds(20)));
		}
		finally
		{
			ExeDebugHost.Delete(root);
		}
	}

	[Fact]
	public void Exe_debug_flags_validate_the_port_and_run_with_debug()
	{
		string root = ExeDebugHost.Build("fun main { println(\"ok\") }");
		try
		{
			string[][] invalid =
			[
				["--debug-port"],
				["--debug-port", "0"],
				["--debug-port", "70000"],
				["--debug-port", "abc"],
			];
			foreach (string[] arguments in invalid)
			{
				var result = ExeDebugHost.RunHost(root, arguments);
				Assert.Equal(2, result.Code);
				Assert.Equal(string.Empty, result.Stdout);
				Assert.Contains("ошибка: параметр --debug-port требует TCP-порт 1..65535", result.Stderr);
			}

			var debug = ExeDebugHost.RunHost(root, "--debug");
			Assert.Equal(0, debug.Code);
			Assert.Contains("ok", debug.Stdout);
			Assert.Contains("отладка: процесс ", debug.Stderr);
		}
		finally
		{
			ExeDebugHost.Delete(root);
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
}
