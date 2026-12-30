using Kern.Cli.Commands;
using Kern.Cli.Infrastructure;

namespace Kern.Cli;

/// <summary>
/// Разбор аргументов <c>kernc</c>. Не работает с <see cref="Console"/> напрямую, поэтому
/// команды можно проверять из тестов без запуска процесса.
/// Коды возврата: 0 — успех, 1 — ошибка в файле, 2 — неверные аргументы.
/// </summary>
public static class KernCli
{
	public const string Version = "0.1.0";

	public static int Run(string[] args) => Run(args, Console.Out, Console.Error);

	public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
	{
		ArgumentNullException.ThrowIfNull(args);
		ArgumentNullException.ThrowIfNull(stdout);
		ArgumentNullException.ThrowIfNull(stderr);

		// У однофайлового приложения даже имена команд CLI являются аргументами main.
		if (ProgramBundle.HasPayload || EmbeddedProgram.Exists && (args.Length == 0 || !KnownCommand(args[0])))
			return EmbeddedProgram.Run(args, stderr);

		if (args.Length == 0)
		{
			HelpText.Overview(stdout);
			return 1;
		}

		string command = args[0];
		if (command is "-h" or "--help") command = "help";
		else if (command is "-v" or "--version") command = "version";

		if (args is [_, "--help" or "-h"] && HelpText.Contains(command))
			return Help([command], stdout, stderr);

		// `--time` печатает общее время команды в stderr (spec §16, раунд 12).
		var watch = args.Contains("--time") ? System.Diagnostics.Stopwatch.StartNew() : null;
		int code = command switch
		{
			"help" => Help(args[1..], stdout, stderr),
			"version" => ShowVersion(stdout),
			"expand" => ExpandCommand.Run(args[1..], stdout, stderr),
			"run" => RunCommand.Run(args[1..], stdout, stderr),
			"debug" => DebugCommand.Run(args[1..], stdout, stderr),
			"lint" => CheckCommand.Run(args[1..], stdout, stderr, lint: true),
			"check" => CheckCommand.Run(args[1..], stdout, stderr),
			"test" => TestCommand.Run(args[1..], stdout, stderr),
			"build" => BuildCommand.Run(args[1..], stdout, stderr),
			"dll" => DllCommand.Run(args[1..], stdout, stderr),
			"wasm" => WasmCommand.Run(args[1..], stdout, stderr),
			"exe" => ExeCommand.Run(args[1..], stdout, stderr),
			"dist" => DistCommand.Run(args[1..], stdout, stderr),
			"tasks" => TasksCommand.Run(args[1..], stdout, stderr),
			"do" => DoCommand.Run(args[1..], stdout, stderr),
			"clean" => CleanCommand.Run(args[1..], stdout, stderr),
			"new" => NewCommand.Run(args[1..], stdout, stderr),
			"doc" => DocCommand.Run(args[1..], stdout, stderr),
			"fmt" => FmtCommand.Run(args[1..], stdout, stderr),
			"repl" => ReplCommand.Run(args[1..], stdout, stderr),
			"dis" => DisCommand.Run(args[1..], stdout, stderr),
			"lsp" => LspCommand.Run(args[1..], stdout, stderr),
			"explain-type" => ExplainTypeCommand.Run(args[1..], stdout, stderr),
			_ => Unknown(command, stderr),
		};

		if (watch is not null)
			stderr.WriteLine($"время: {watch.ElapsedMilliseconds} мс");
		return code;
	}

	private static int Help(string[] args, TextWriter stdout, TextWriter stderr)
	{
		if (args.Length == 0)
		{
			HelpText.Overview(stdout);
			return 0;
		}

		if (args.Length != 1)
		{
			stderr.WriteLine("Использование: kernc help [команда]");
			return 2;
		}

		if (HelpText.TryGet(args[0], out string? text))
		{
			stdout.WriteLine(text);
			return 0;
		}

		stderr.WriteLine($"ошибка: нет справки по '{args[0]}'");
		stderr.WriteLine("Использование: kernc help [команда]");
		return 2;
	}

	private static int ShowVersion(TextWriter stdout)
	{
		stdout.WriteLine($"kernc {Version}");
		return 0;
	}

	private static int Unknown(string command, TextWriter stderr)
	{
		stderr.WriteLine($"ошибка: неизвестная команда '{command}'");
		stderr.WriteLine("Использование: kernc <команда> [аргументы]; список команд: kernc help");
		return 2;
	}

	private static bool KnownCommand(string command) =>
		HelpText.Contains(command) || command is "-h" or "--help" or "-v" or "--version";
}
