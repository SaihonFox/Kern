namespace Kern.Cli.Infrastructure;

/// <summary>Что передали команде: один файл <c>.kern</c> или папку проекта.</summary>
internal enum SourceKind
{
	File,
	Project,
	Bytecode,
}

/// <summary>Флаги компиляции из командной строки (docs/BUILDER.md §7): <c>-O0..-O2</c>, <c>--time</c>, <c>-p</c>.</summary>
internal sealed record CliOptions
{
	public int? Optimize { get; init; }

	public bool Verbose { get; init; }

	public bool Lint { get; init; }

	public bool Time { get; init; }

	public string? Profile { get; init; }

	/// <summary><c>--deny-warnings</c>: любое предупреждение делает сборку неуспешной.</summary>
	public bool DenyWarnings { get; init; }

	/// <summary><c>--profile</c> у <c>run</c>: замерить вызовы и время функций.</summary>
	public bool RunProfile { get; init; }

	/// <summary><c>--native</c> у <c>build</c>: публикация хоста VM в каталог.</summary>
	public bool Native { get; init; }

	public bool Tiny { get; init; }

	public bool Full { get; init; }

	/// <summary><c>--target &lt;rid&gt;</c> для <c>--native</c> (<c>linux-x64</c> и т.п.).</summary>
	public string? TargetRid { get; init; }

	/// <summary><c>--deny</c> capabilities: запрещённые имена.</summary>
	public IReadOnlyList<string>? DenyCapabilities { get; init; }

	/// <summary><c>debug --dap &lt;порт&gt;</c>: отладочный сервер DAP вместо консоли.</summary>
	public int? DapPort { get; init; }

	/// <summary><c>run --debug</c>: поднять отладочный сервер для attach по PID.</summary>
	public bool Debug { get; init; }

	/// <summary><c>run --debug-wait</c>: дождаться отладчика перед запуском VM.</summary>
	public bool DebugWait { get; init; }

	/// <summary><c>--debug-port &lt;порт&gt;</c>: фиксированный порт отладочного сервера.</summary>
	public int? DebugPort { get; init; }

	public CompileOptions Apply(CompileOptions defaults) =>
		defaults with
		{
			Optimize = Optimize is { } level ? level : defaults.Optimize,
			Verbose = Verbose,
			Lint = Lint,
			WarningsAsErrors = defaults.WarningsAsErrors || DenyWarnings,
		};
}

/// <summary>
/// Разбор аргументов <c>run</c>/<c>build</c>/<c>check</c>: ровно один исходник — файл
/// <c>.kern</c> или существующая папка проекта (docs/BUILDER.md §2). У <c>build</c>
/// дополнительно <c>-o &lt;файл.kbc&gt;</c>. У <c>run</c> всё после исходника — аргументы
/// программы (spec §13), у <c>build</c>/<c>check</c> любой лишний параметр — ошибка.
/// </summary>
internal static class SourceArguments
{
	public static bool TryParse(
		string[] args,
		string command,
		bool allowOutput,
		bool allowProgramArguments,
		TextWriter stderr,
		out string source,
		out SourceKind kind,
		out string? output,
		out IReadOnlyList<string> programArguments,
		out CliOptions options)
	{
		source = string.Empty;
		kind = SourceKind.File;
		output = null;
		programArguments = [];
		options = new CliOptions();
		string? first = null;
		List<string> rest = [];
		List<string> program = [];

		for (var index = 0; index < args.Length; index++)
		{
			string argument = args[index];
			if (argument == "--" && first is not null && allowProgramArguments)
			{
				program.AddRange(args[(index + 1)..]);
				break;
			}
			if (argument == "-o" && allowOutput)
			{
				if (index + 1 >= args.Length || args[index + 1].StartsWith('-'))
				{
					stderr.WriteLine("ошибка: укажите путь после -o");
					return false;
				}

				if (output is not null)
				{
					stderr.WriteLine("ошибка: параметр -o указан дважды");
					return false;
				}

				output = args[++index];
				continue;
			}

			if (argument is "-O0" or "-O1" or "-O2")
			{
				options = options with { Optimize = argument[2] - '0' };
				continue;
			}

			if (argument == "--time")
			{
				options = options with { Time = true };
				continue;
			}

			if (argument == "--deny-warnings")
			{
				options = options with { DenyWarnings = true };
				continue;
			}

			if (argument == "--profile")
			{
				options = options with { RunProfile = true };
				continue;
			}

			if (argument == "--dap")
			{
				if (index + 1 >= args.Length || !int.TryParse(args[index + 1], out int port) || port <= 0 || port > 65535)
				{
					stderr.WriteLine("ошибка: параметр --dap требует TCP-порт 1..65535");
					return false;
				}

				options = options with { DapPort = port };
				index++;
				continue;
			}

			if (argument == "--debug")
			{
				options = options with { Debug = true };
				continue;
			}

			if (argument == "--debug-wait" && command == "run")
			{
				options = options with { Debug = true, DebugWait = true };
				continue;
			}

			if (argument == "--debug-port")
			{
				if (index + 1 >= args.Length ||
					!int.TryParse(args[index + 1], out int debugPort) ||
					debugPort <= 0 ||
					debugPort > 65535)
				{
					stderr.WriteLine("ошибка: параметр --debug-port требует TCP-порт 1..65535");
					return false;
				}

				options = options with { Debug = true, DebugPort = debugPort };
				index++;
				continue;
			}

			if (argument == "--verbose" && (first is null || !allowProgramArguments))
			{
				options = options with { Verbose = true };
				continue;
			}

			if (argument is "--tiny" or "--full" && command is "build" or "dist" or "exe")
			{
				bool tiny = argument == "--tiny";
				if (tiny && options.Full || !tiny && options.Tiny)
				{
					stderr.WriteLine("ошибка: --tiny и --full нельзя указывать вместе");
					return false;
				}
				options = options with
				{
					Native = options.Native || command == "build" || tiny && command == "dist",
					Tiny = tiny,
					Full = !tiny,
				};
				continue;
			}

			if (argument == "--native")
			{
				options = options with { Native = true };
				continue;
			}

			if (argument == "--target")
			{
				if (index + 1 >= args.Length)
				{
					stderr.WriteLine(command == "wasm" ? "ошибка: укажите wasi или browser" : "ошибка: параметр --target требует RID (например linux-x64)");
					return false;
				}

				options = options with { TargetRid = args[++index] };
				continue;
			}

			if (argument == "--allow")
			{
				stderr.WriteLine("ошибка: --allow удалён; по умолчанию разрешено всё, ограничивайте через --deny");
				return false;
			}

			if (argument == "--deny")
			{
				if (index + 1 >= args.Length)
				{
					stderr.WriteLine("ошибка: параметр --deny требует список capabilities через запятую");
					return false;
				}

				string[] names = args[++index].Split(
					',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
				options = options with
				{
					DenyCapabilities = options.DenyCapabilities is null
						? names
						: [.. options.DenyCapabilities, .. names],
				};
				continue;
			}

			if (argument == "-p")
			{
				if (index + 1 >= args.Length)
				{
					stderr.WriteLine("ошибка: параметр -p требует имя профиля");
					return false;
				}

				options = options with { Profile = args[++index] };
				continue;
			}

			// Всё после исходника — аргументы программы, включая строки с '-'.
			if (first is not null && allowProgramArguments)
			{
				program.Add(argument);
				continue;
			}

			if (argument.StartsWith('-'))
			{
				stderr.WriteLine($"ошибка: неизвестный параметр '{argument}'");
				return false;
			}

			if (first is null)
				first = argument;
			else
				rest.Add(argument);
		}

		string input = command switch
		{
			"run" or "expand" => "файл .kern, .kbc или папку проекта",
			"exe" => "файл .kbc или папку проекта",
			_ => "файл .kern или папку проекта",
		};
		if (first is null)
		{
			stderr.WriteLine($"ошибка: укажите {input}: {Usage(command, allowOutput, allowProgramArguments)}");
			return false;
		}

		if (rest.Count > 0)
		{
			stderr.WriteLine(
				$"ошибка: команда {command} принимает {input}, получено аргументов: {rest.Count + 1}");
			return false;
		}

		source = first;
		if (Directory.Exists(source))
		{
			kind = SourceKind.Project;
		}
		else
		{
			kind = SourceKind.File;
			if (command is "run" or "exe" or "expand" && source.EndsWith(".kbc", StringComparison.OrdinalIgnoreCase))
				kind = SourceKind.Bytecode;
			else if (!source.EndsWith(".kern", StringComparison.OrdinalIgnoreCase))
			{
				stderr.WriteLine($"ошибка: kernc {command} принимает {input}: {source}");
				return false;
			}

			if (!File.Exists(source))
			{
				stderr.WriteLine($"ошибка: файл не найден: {source}");
				return false;
			}
		}

		string extension = command == "wasm" ? ".wasm" : ".kbc";
		bool native = command == "build" && options.Native;
		if (native && output is not null && (string.IsNullOrWhiteSpace(output) || File.Exists(output)))
		{
			stderr.WriteLine($"ошибка: для {(options.Tiny ? "--tiny" : "--native")} укажите после -o каталог: {output}");
			return false;
		}
		if (output is not null && !native && !(command == "wasm" && options.TargetRid == "browser") &&
			!output.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
		{
			stderr.WriteLine($"ошибка: параметр -o принимает файл {extension}: {output}");
			return false;
		}

		programArguments = program;
		return true;
	}

	private static string Usage(string command, bool allowOutput, bool allowProgramArguments)
	{
		if (command == "exe")
			return "kernc exe <файл.kbc|папка>";
		if (command is "run" or "expand")
			return $"kernc {command} <файл.kern|файл.kbc|папка>" + (allowProgramArguments ? " [аргумент ...]" : "");
		if (command == "wasm")
			return "kernc wasm <файл.kern|папка> [-o путь] [--target wasi|browser]";
		string file = allowOutput
			? $"kernc {command} <файл.kern> [-o <файл.kbc>]"
			: allowProgramArguments
				? $"kernc {command} <файл.kern> [аргумент ...]"
				: $"kernc {command} <файл.kern>";
		string project = allowOutput
			? $"kernc {command} <папка> [-o <файл.kbc>]"
			: allowProgramArguments
				? $"kernc {command} <папка> [аргумент ...]"
				: $"kernc {command} <папка>";
		return $"{file} | {project}";
	}
}
