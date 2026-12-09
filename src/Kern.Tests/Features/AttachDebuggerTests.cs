using Kern.Binding.Resolution;
using Kern.Cli;
using Kern.Cli.Debug;
using Kern.Cli.Infrastructure;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Attach к уже запущенному процессу (<c>kernc run --debug</c> + <c>kernc debug --attach
/// &lt;pid&gt;</c>): обнаружение по PID, остановка на следующей инструкции, точки останова,
/// просмотр локальных переменных и отключение без завершения программы.
/// </summary>
[Collection("timing")]
public sealed class AttachDebuggerTests
{
	private const string Source = """
		fun touch(i32 value) -> i32 value

		fun main() -> i32 {
			i32 y = 7
			touch(y)
		}
		""";

	[Fact]
	public void Attach_stops_the_program_sets_breakpoints_and_detaches()
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-attach-" + Guid.NewGuid().ToString("N") + ".kern");
		File.WriteAllText(file, Source);
		using var remote = new RemoteDebugHost(null, file);
		CompileResult compiled = SourceCompiler.Compile(file);
		Assert.True(compiled.Success, string.Join(Environment.NewLine, compiled.Diagnostics));
		var interpreter = new Interpreter(
			compiled.Program!.Module,
			new NativeResolver(compiled.Program.Catalog))
		{
			Debugger = remote,
		};
		var output = new StringWriter();
		var error = new StringWriter();
		int exitCode = -1;
		KValue? result = null;
		Exception? failure = null;
		var client = new Thread(() =>
		{
			exitCode = RemoteDebugClient.Run(
				Environment.ProcessId,
				new StringReader("break 5\ncontinue\nprint(y)\nlocals\nstack\nquit\n"),
				output,
				error);
		})
		{
			IsBackground = true,
			Name = "kern-attach-client",
		};
		var vm = new Thread(() =>
		{
			try
			{
				result = interpreter.Run("main");
			}
			catch (Exception exception)
			{
				failure = exception;
			}
		})
		{
			IsBackground = true,
			Name = "kern-attach-vm",
		};

		try
		{
			client.Start();
			Assert.True(WaitFor(() => remote.IsAttached, TimeSpan.FromSeconds(5)), "клиент должен подключиться к процессу");
			vm.Start();

			bool clientDone = client.Join(TimeSpan.FromSeconds(20));
			if (!clientDone)
				remote.Dispose();
			Assert.True(clientDone, "клиент attach должен завершиться, а не ждать вечно:\n" + output);
			Assert.Equal(0, exitCode);
			Assert.True(vm.Join(TimeSpan.FromSeconds(10)), "программа должна продолжить работу после detach");
			Assert.Null(failure);
			Assert.Equal(KValue.I32(7), result);

			string text = output.ToString();
			Assert.Contains("подключено к процессу", text);
			Assert.Contains("остановлено:", text);
			Assert.Contains("точка останова 1", text);
			Assert.Contains("y = 7", text);
			Assert.Contains("main", text);
			Assert.Contains("отладчик отключён", text);
			Assert.Equal("", error.ToString());
		}
		finally
		{
			File.Delete(file);
		}
	}

	private static bool WaitFor(Func<bool> condition, TimeSpan timeout)
	{
		DateTime deadline = DateTime.UtcNow + timeout;
		while (DateTime.UtcNow < deadline)
		{
			if (condition())
				return true;
			Thread.Sleep(10);
		}

		return condition();
	}

	[Fact]
	public void Attach_to_an_unknown_pid_reports_an_error()
	{
		var output = new StringWriter();
		var error = new StringWriter();

		int exitCode = RemoteDebugClient.Run(int.MaxValue - 1, new StringReader(""), output, error);

		Assert.Equal(1, exitCode);
		Assert.Contains("не найден", error.ToString());
	}

	[Fact]
	public void Cli_rejects_bad_attach_arguments_and_ports()
	{
		var stdout = new StringWriter();
		var stderr = new StringWriter();

		Assert.Equal(2, KernCli.Run(["debug", "--attach"], stdout, stderr));
		Assert.Equal(2, KernCli.Run(["debug", "--attach", "abc"], stdout, stderr));
		Assert.Equal(2, KernCli.Run(["debug", "--attach", "0"], stdout, stderr));
		Assert.Equal(2, KernCli.Run(["debug", "--attach", "1", "extra"], stdout, stderr));
		Assert.Equal(1, KernCli.Run(["debug", "--attach", (int.MaxValue - 1).ToString()], stdout, stderr));
		Assert.Contains("не найден", stderr.ToString());

		// Неверный порт DAP отвергается сразу, без ожидания клиента.
		Assert.Equal(2, KernCli.Run(["debug", "--dap", "0", "missing.kern"], stdout, stderr));
		Assert.Contains("--dap", stderr.ToString());
	}

	[Fact]
	public void Debug_flag_is_rejected_with_watch_and_console_debugger()
	{
		var stdout = new StringWriter();
		var stderr = new StringWriter();

		Assert.Equal(2, KernCli.Run(["run", "--debug", "--watch", "missing.kern"], stdout, stderr));
		Assert.Equal(2, KernCli.Run(["run", "--debug-wait", "--watch", "missing.kern"], stdout, stderr));
		Assert.Equal(2, KernCli.Run(["debug", "--debug", "missing.kern"], stdout, stderr));
	}

	[Fact]
	public void Discovery_file_is_published_and_removed_with_the_host()
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-attach-" + Guid.NewGuid().ToString("N") + ".kern");
		File.WriteAllText(file, Source);
		try
		{
			DebugEndpoint? before;
			using (var remote = new RemoteDebugHost(null, file))
			{
				before = DebugDiscovery.Find(Environment.ProcessId);
				Assert.NotNull(before);
				Assert.Equal(remote.Port, before.Port);
				Assert.Equal(file, before.Program);
			}

			Assert.Null(DebugDiscovery.Find(Environment.ProcessId));
		}
		finally
		{
			File.Delete(file);
		}
	}
}
