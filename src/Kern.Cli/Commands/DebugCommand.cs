using Kern.Cli.Debug;

namespace Kern.Cli.Commands;

/// <summary>
/// <c>kernc debug &lt;файл.kern | папка&gt; [аргумент ...]</c>: запускает программу под
/// интерактивным отладчиком (docs/DEBUGGER.md). С <c>--dap &lt;порт&gt;</c> вместо консоли
/// поднимается DAP-сервер для IDE/удалённой отладки. С <c>--attach &lt;pid&gt;</c>
/// подключается к процессу, запущенному с <c>kernc run --debug</c>. Аргументы после
/// исходника — как у <c>run</c>.
/// </summary>
internal static class DebugCommand
{
	public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
	{
		if (args is ["--dap-stdio", .. var launch])
		{
			if (TryAttach(launch, out int attachPid, out string? dapError))
			{
				if (dapError is not null)
				{
					stderr.WriteLine(dapError);
					return 2;
				}
				return DapAttachClient.Run(attachPid, Console.OpenStandardInput(), Console.OpenStandardOutput(), stderr);
			}
			return RunStdio(launch);
		}

		if (TryAttach(args, out int processId, out string? attachError))
		{
			if (attachError is not null)
			{
				stderr.WriteLine(attachError);
				return 2;
			}

			return RemoteDebugClient.Run(processId, Console.In, stdout, stderr);
		}

		int? port = DapPort(args);
		if (port is { } dapPort)
		{
			using var debugger = RemoteDebugHost.LaunchDap(dapPort);
			int code = RunCommand.Run(args, stdout, stderr, debugger, "debug");
			debugger.Complete(code);
			return code;
		}

		if (args.Contains("--dap"))
		{
			// Порт неверный или не указан: ошибку и код возврата даст общий разбор аргументов,
			// без запуска DAP-сервера (он ждал бы клиента).
			return RunCommand.Run(args, stdout, stderr, commandName: "debug");
		}

		stdout.WriteLine("отладка: help — команды; break <строка|файл:строка|функция>, step, next, continue, locals, stack, quit");
		var console = new ConsoleDebugger(Console.In, stdout);
		return RunCommand.Run(args, stdout, stderr, console, "debug");
	}

	private static int RunStdio(string[] args)
	{
		using var debugger = new DapDebugger(Console.OpenStandardInput(), Console.OpenStandardOutput());
		if (!debugger.WaitForLaunch())
			return 130;

		var previousOutput = Console.Out;
		var previousError = Console.Error;
		var previousInput = Console.In;
		try
		{
			using var stdout = new DapConsoleWriter(debugger, "stdout");
			using var stderr = new DapConsoleWriter(debugger, "stderr");
			Console.SetOut(stdout);
			Console.SetError(stderr);
			Console.SetIn(TextReader.Null);
			int code = RunCommand.Run(args, stdout, stderr, debugger, "debug");
			debugger.Complete(code);
			return code;
		}
		finally
		{
			Console.SetOut(previousOutput);
			Console.SetError(previousError);
			Console.SetIn(previousInput);
		}
	}

	private static bool TryAttach(string[] args, out int processId, out string? error)
	{
		processId = 0;
		error = null;
		int index = Array.IndexOf(args, "--attach");
		if (index < 0)
			return false;
		if (args.Length != 2 || index != 0)
		{
			error = "ошибка: использование: kernc debug --attach <pid>";
			return true;
		}
		if (!int.TryParse(args[1], out processId) || processId <= 0)
		{
			error = "ошибка: --attach требует PID процесса (положительное число)";
			processId = 0;
			return true;
		}
		return true;
	}

	private static int? DapPort(string[] args)
	{
		for (var index = 0; index < args.Length - 1; index++)
			if (args[index] == "--dap" &&
				int.TryParse(args[index + 1], out int port) &&
				port is > 0 and <= 65535)
				return port;
		return null;
	}
}
