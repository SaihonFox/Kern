using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli.Build;
using Kern.Cli.Debug;
using Kern.Cli.Infrastructure;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Cli.Commands;

/// <summary>
/// <c>kernc run &lt;файл.kern | папка&gt; [аргумент ...]</c>: компилирует один файл или проект
/// по соглашению и выполняет его top-level <c>fun main</c>. Аргументы после исходника
/// передаются в <c>main(list&lt;str&gt; args)</c> (spec §13); <c>main</c> без параметров их
/// игнорирует. Асинхронный <c>main</c> (возвращает <c>task&lt;T&gt;</c>) доводится до конца
/// планировщиком VM. Вывод программы идёт через <see cref="Console"/>.
/// </summary>
internal static class RunCommand
{
	private const int AsyncWaitTimeoutMs = 30_000;

	public static int Run(
		string[] args,
		TextWriter stdout,
		TextWriter stderr,
		IDebugHook? debugger = null,
		string commandName = "run")
	{
		if (commandName == "run" && args.TakeWhile(arg => arg != "--").Contains("--watch"))
		{
			if (args.Contains("--debug") || args.Contains("--debug-port") || args.Contains("--debug-wait"))
			{
				stderr.WriteLine("ошибка: --debug несовместим с --watch");
				return 2;
			}

			return WatchCommand.Run(args, stdout, stderr);
		}

		if (!SourceArguments.TryParse(
			args, commandName, allowOutput: false, allowProgramArguments: true, stderr,
			out string path, out SourceKind kind, out _, out IReadOnlyList<string> programArguments,
			out CliOptions options))
			return 2;

		RemoteDebugHost? remote = null;
		int exitCode = 1;
		try
		{
			if (options.Debug)
			{
				if (debugger is not null)
				{
					stderr.WriteLine("ошибка: --debug нельзя сочетать с другим режимом отладки");
					return 2;
				}

				remote = new RemoteDebugHost(options.DebugPort, Path.GetFullPath(path), options.DebugWait);
				debugger = remote;
				stderr.WriteLine(
					$"отладка: процесс {Environment.ProcessId}, порт {remote.Port}; " +
					$"подключение: kernc debug --attach {Environment.ProcessId}");
			}

			// При пошаговой отладке и профилировании сохраняем вызовы, если уровень не задан явно.
			if ((debugger is not null || options.RunProfile) && options.Optimize is null)
				options = options with { Optimize = 0 };

			if (kind == SourceKind.Bytecode)
			{
				try
				{
					KbcModule module = ProgramBundle.Load(path).Module;
					remote?.SetSourcePaths(EmbeddedProgram.ReadSourcePaths(module));
					var program = new CompiledProgram(module, EmbeddedProgram.RuntimeCatalog(module, LibraryResolver.ResolveBytecode(path, module)));
					return exitCode = Execute(program, kind, programArguments, stdout, stderr,
						workingDirectory: Path.GetDirectoryName(Path.GetFullPath(path)),
						profile: options.RunProfile, debugger: debugger, capabilities: Policy(options));
				}
				catch (BuildException exception)
				{
					stderr.WriteLine($"ошибка: {exception.Message}");
					return 1;
				}
			}

			if (kind == SourceKind.Project && File.Exists(Path.Combine(path, BuildSession.ScriptName)))
				return exitCode = RunProject(path, programArguments, options, stdout, stderr, debugger, Policy(options));

			if (kind == SourceKind.File && debugger is DapDebugger or RemoteDebugHost)
				path = Path.GetFullPath(path);
			CompileResult result = SourceCompiler.Compile(path, kind, options.Apply(CompileOptions.Default));
			SourceCompiler.Report(result, stderr);
			if (!result.Success)
				return 1;

			string workingDirectory = kind == SourceKind.Project
				? Path.GetFullPath(path)
				: Path.GetDirectoryName(Path.GetFullPath(path)) ?? Environment.CurrentDirectory;
			return exitCode = Execute(result.Program!, kind, programArguments, stdout, stderr, workingDirectory: workingDirectory, profile: options.RunProfile, debugger: debugger, capabilities: Policy(options));
		}
		finally
		{
			remote?.Complete(exitCode);
			remote?.Dispose();
		}
	}

	private static CapabilityPolicy? Policy(CliOptions options) =>
		options.DenyCapabilities is { Count: > 0 } denied
			? new CapabilityPolicy(denied)
			: null;

	/// <summary><c>run</c> проекта с <c>build.kern</c>: компилирует app-цель без записи .kbc.</summary>
	private static int RunProject(
		string path,
		IReadOnlyList<string> programArguments,
		CliOptions options,
		TextWriter stdout,
		TextWriter stderr,
		IDebugHook? debugger,
		CapabilityPolicy? capabilities)
	{
		BuildTargetResult built;
		IReadOnlyDictionary<string, string> environment;
		string projectRoot;
		try
		{
			int prebuild = PrebuildRunner.Run(Path.GetFullPath(path), stderr);
			if (prebuild != 0)
				return prebuild;
			BuildSession session = BuildSession.Open(path);
			session.OptimizeOverride = options.Optimize;
			session.ProfileName = options.Profile;
			session.Verbose = options.Verbose;
			session.WarningsAsErrorsOverride = options.DenyWarnings ? true : null;
			built = BuildTargetCompiler.CompileApp(session);
			environment = session.EnvironmentFor(built.Target);
			projectRoot = session.Root;
		}
		catch (BuildException exception)
		{
			stderr.WriteLine($"ошибка: {exception.Message}");
			return 1;
		}

		SourceCompiler.Report(built.Compile, stderr);
		if (!built.Compile.Success)
			return 1;
		if (debugger is DapDebugger dap && built.DebugSourcePaths is { } sources)
			dap.SourcePaths = sources;
		if (debugger is RemoteDebugHost remote && built.DebugSourcePaths is { } remoteSources)
			remote.SetSourcePaths(remoteSources);

		IReadOnlyList<string> arguments = programArguments.Count > 0 ? programArguments : built.Target.Args;
		return Execute(
			built.Compile.Program!,
			SourceKind.Project,
			arguments,
			stdout,
			stderr,
			environment,
			workingDirectory: projectRoot,
			profile: options.RunProfile,
			debugger: debugger,
			capabilities: capabilities);
	}

	/// <summary>Выполнить уже скомпилированный проект (встроенная задача <c>:run</c>).</summary>
	internal static int RunCompiled(
		CompiledProgram program,
		IReadOnlyList<string> arguments,
		IReadOnlyDictionary<string, string>? environment,
		TextWriter stderr,
		string? workingDirectory = null) =>
		Execute(program, SourceKind.Project, arguments, null, stderr, environment, workingDirectory);

	private static int Execute(
		CompiledProgram program,
		SourceKind kind,
		IReadOnlyList<string> programArguments,
		TextWriter? stdout,
		TextWriter stderr,
		IReadOnlyDictionary<string, string>? environment = null,
		string? workingDirectory = null,
		bool profile = false,
		IDebugHook? debugger = null,
		CapabilityPolicy? capabilities = null)
	{
		int entry = program.Module.EntryPoint;
		if (entry < 0)
		{
			stderr.WriteLine(kind == SourceKind.Project
				? "ошибка: в проекте нет функции main"
				: "ошибка: в файле нет функции main");
			return 1;
		}

		if (debugger is RemoteDebugHost { WaitOnStart: true } remote && !WaitForDebugger(remote, stderr))
			return 130;

		FunctionDef entryPoint = program.Module.FunctionPool[entry];
		var applied = new List<(string Name, string? Old)>();
		string? previousDirectory = null;
		try
		{
			if (workingDirectory is not null)
			{
				previousDirectory = Environment.CurrentDirectory;
				Directory.SetCurrentDirectory(workingDirectory);
			}

			if (environment is not null)
				foreach (var (name, value) in environment)
				{
					applied.Add((name, Environment.GetEnvironmentVariable(name)));
					Environment.SetEnvironmentVariable(name, value);
				}

			var interpreter = new Interpreter(program.Module, new ProgramNatives(() => new NativeResolver(program.Catalog)));
			if (profile)
				interpreter.Profiler = new Profiler();
			if (debugger is not null)
				interpreter.Debugger = debugger;
			if (capabilities is not null)
				interpreter.Capabilities = capabilities;
			KValue[] mainArguments = entryPoint.ParamCount == 1
				? [KValue.Obj(new KList(interpreter.Types.Prim(PrimKind.Str), programArguments.Select(KValue.Str)))]
				: [];
			KValue mainResult = WaitForTask(interpreter, interpreter.Run(entry, mainArguments));
			if (profile)
				interpreter.Profiler!.WriteReport(stdout ?? Console.Out);
			// `main() -> i32` задаёт код выхода; void-main и прочие значения — 0.
			return mainResult.Kind == ValueKind.I32 ? mainResult.AsI32 : 0;
		}
		catch (KernPanic panic)
		{
			stderr.WriteLine($"ошибка выполнения: {panic.Message}");
			return 1;
		}
		catch (DebugAbortedException)
		{
			stderr.WriteLine("отладка прервана");
			return 130;
		}
		finally
		{
			if (previousDirectory is not null)
				Directory.SetCurrentDirectory(previousDirectory);
			for (var index = applied.Count - 1; index >= 0; index--)
				Environment.SetEnvironmentVariable(applied[index].Name, applied[index].Old);
		}
	}

	internal static bool WaitForDebugger(RemoteDebugHost remote, TextWriter stderr)
	{
		using var cancellation = new CancellationTokenSource();
		ConsoleCancelEventHandler handler = (_, args) =>
		{
			args.Cancel = true;
			cancellation.Cancel();
		};
		Console.CancelKeyPress += handler;
		try
		{
			if (!remote.IsDapLaunch)
				stderr.WriteLine("отладка: ожидание подключения перед запуском программы; Ctrl+C — отмена");
			return remote.WaitForDebugger(cancellation.Token);
		}
		catch (OperationCanceledException)
		{
			return false;
		}
		finally
		{
			Console.CancelKeyPress -= handler;
		}
	}

	/// <summary>
	/// Если <c>main</c> асинхронный, <see cref="Interpreter.Run"/> вернул <c>task&lt;T&gt;</c>:
	/// крутим планировщик в текущем потоке, как это делает сам интерпретатор на <c>await</c>.
	/// </summary>
	internal static KValue WaitForTask(Interpreter interpreter, KValue value)
	{
		if (value.Kind != ValueKind.Ref || value.Ref is not KTask task)
			return value;

		long startTicks = Environment.TickCount64;
		while (!task.IsCompleted)
		{
			if (interpreter.Scheduler.HasWork)
			{
				interpreter.Scheduler.RunUntilIdle();
				continue;
			}

			if (Environment.TickCount64 - startTicks > AsyncWaitTimeoutMs)
				throw new KernPanic("асинхронная операция не завершилась: нет внешних событий");

			interpreter.Scheduler.WaitForWork(TimeSpan.FromMilliseconds(50));
		}

		if (task.Status == KTaskStatus.Failed && task.Error is { } error)
			throw error;
		if (task.Status == KTaskStatus.Canceled)
			throw new KernPanic("задача main отменена");

		return task.Result;
	}
}
