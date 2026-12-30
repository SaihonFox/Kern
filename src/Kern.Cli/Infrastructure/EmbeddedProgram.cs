using System.Reflection;
using System.Text;
using Kern.Binding.Catalog;
using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli.Debug;
using Kern.Runtime.Core;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Cli.Infrastructure;

/// <summary>
/// Запуск <c>program.kbc</c>, лежащего рядом с хостом <c>kernc</c>: так работает
/// <c>kernc exe</c> (docs/BUILDER.md §2 — хост + байткод). Перед аргументами программы
/// понимает <c>--debug</c>, <c>--debug-wait</c>, <c>--debug-port &lt;порт&gt;</c> и <c>--</c>.
/// </summary>
internal static partial class EmbeddedProgram
{
	public const string FileName = "program.kbc";

	private readonly record struct DebugOptions(bool Debug, bool Wait, int? Port);

	public static bool Exists =>
		File.Exists(Path.Combine(AppContext.BaseDirectory, FileName)) || ResourceExists();

	private static bool ResourceExists() =>
		typeof(EmbeddedProgram).Assembly.GetManifestResourceInfo(FileName) is not null;

	public static int Run(IReadOnlyList<string> arguments, TextWriter stderr)
	{
		ArgumentNullException.ThrowIfNull(arguments);
		ArgumentNullException.ThrowIfNull(stderr);

		if (!TryParseArguments(arguments, stderr, out DebugOptions debug, out int programStart))
			return 2;
		IReadOnlyList<string> programArguments = programStart == 0
			? arguments
			: [.. arguments.Skip(programStart)];

		string path = Path.Combine(AppContext.BaseDirectory, FileName);
		KbcModule module;
		try
		{
			byte[] bytes = ProgramBundle.ReadPayload() ?? ReadResource() ?? File.ReadAllBytes(path);
			module = KbcReader.Read(bytes);
			KbcModuleValidator.Validate(module);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			stderr.WriteLine($"ошибка: не удалось прочитать {path}: {exception.Message}");
			return 1;
		}
		catch (KbcFormatException exception)
		{
			stderr.WriteLine($"ошибка: {path}: {exception.Message}");
			return 1;
		}

		if (module.EntryPoint < 0)
		{
			stderr.WriteLine($"ошибка: в {path} нет точки входа");
			return 1;
		}

		FunctionDef entry = module.FunctionPool[module.EntryPoint];
		RemoteDebugHost? remote = null;
		int exitCode = 1;
		try
		{
			if (debug.Debug)
			{
				string programPath = File.Exists(path)
					? Path.GetFullPath(path)
					: Environment.ProcessPath ?? FileName;
				remote = new RemoteDebugHost(debug.Port, programPath, debug.Wait, ReadSourcePaths(module));
				stderr.WriteLine(
					$"отладка: процесс {Environment.ProcessId}, порт {remote.Port}; " +
					$"подключение: kernc debug --attach {Environment.ProcessId}");
			}

			if (remote is { WaitOnStart: true } && !remote.WaitForDebugger(stderr))
				return exitCode = 130;

#if KERN_STATIC_HOST
			var interpreter = new Interpreter(module, new StaticNativeResolver(KernDirectBindings.Create()));
#else
			var interpreter = new Interpreter(module, new ProgramNatives(
				() => new NativeResolver(RuntimeCatalog(module))));
#endif
			if (remote is not null)
				interpreter.Debugger = remote;
			KValue[] values = entry.ParamCount == 1
				? [KValue.Obj(new KList(interpreter.Types.Prim(PrimKind.Str), programArguments.Select(KValue.Str)))]
				: [];
			KValue result = Wait(interpreter, interpreter.Run(module.EntryPoint, values));
			return exitCode = result.Kind == ValueKind.I32 ? result.AsI32 : 0;
		}
		catch (KernPanic panic)
		{
			stderr.WriteLine($"ошибка выполнения: {panic.Message}");
			return exitCode = 1;
		}
		catch (DebugAbortedException)
		{
			stderr.WriteLine("отладка прервана");
			return exitCode = 130;
		}
		finally
		{
			remote?.Complete(exitCode);
			remote?.Dispose();
		}
	}

	internal static NativeCatalog RuntimeCatalog(KbcModule module, IReadOnlyList<Assembly>? libraries = null)
	{
		var catalog = NativeCatalog.Scan(libraries is null
			? RuntimeAssemblies()
			: [typeof(CoreModule).Assembly, .. libraries]);
		if (!System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
			return catalog;

		// У встроенного хоста нет этапа компиляции исходника. Восстанавливаем
		// импорт единым набором, чтобы List<T> оставался CLR-объектом, а не IEnumerable.
		var names = module.FunctionPool.Select(f => f.NativeKey)
			.Where(key => key?.StartsWith("dotnet:", StringComparison.Ordinal) == true)
			.Select(key => key!["dotnet:".Length..].Split('|', 2)[0]).Distinct(StringComparer.Ordinal);
		var types = names.Select(DotnetCatalog.FindType).OfType<Type>().ToArray();
		return types.Length == 0 ? catalog : DotnetCatalog.Import(catalog, types);
	}

	/// <summary>
	/// Разобрать начальные флаги отладки. Первый незнакомый аргумент (или <c>--</c>)
	/// заканчивает разбор: остальное получает программа.
	/// </summary>
	private static bool TryParseArguments(
		IReadOnlyList<string> arguments,
		TextWriter stderr,
		out DebugOptions options,
		out int start)
	{
		options = new DebugOptions(false, false, null);
		start = 0;
		while (start < arguments.Count)
		{
			string argument = arguments[start];
			if (argument == "--")
			{
				start++;
				break;
			}
			if (argument == "--debug")
			{
				options = options with { Debug = true };
				start++;
				continue;
			}
			if (argument == "--debug-wait")
			{
				options = options with { Debug = true, Wait = true };
				start++;
				continue;
			}
			if (argument == "--debug-port")
			{
				if (start + 1 >= arguments.Count ||
					!int.TryParse(arguments[start + 1], out int port) ||
					port <= 0 ||
					port > 65535)
				{
					stderr.WriteLine("ошибка: параметр --debug-port требует TCP-порт 1..65535");
					return false;
				}
				options = options with { Debug = true, Port = port };
				start += 2;
				continue;
			}
			break;
		}
		return true;
	}

	/// <summary>Карта исходников из модуля (<c>kern.debug.source</c>) для точек останова DAP/CLI.</summary>
	internal static Dictionary<string, string> ReadSourcePaths(KbcModule module)
	{
		var paths = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (AttributeUse attribute in module.Attributes)
			if (attribute.Name == AttributeUse.DebugSource &&
				attribute.Args.Count == 2 &&
				attribute.Args[0].Kind == KConstKind.Str &&
				attribute.Args[1].Kind == KConstKind.Str)
				paths[attribute.Args[0].AsStr] = attribute.Args[1].AsStr;
		return paths;
	}

	private static byte[]? ReadResource()
	{
		using Stream? stream = typeof(EmbeddedProgram).Assembly.GetManifestResourceStream(FileName);
		if (stream is null)
			return null;
		using MemoryStream buffer = new();
		stream.CopyTo(buffer);
		return buffer.ToArray();
	}

	/// <summary>
	/// Ядро + внешние <c>Kern.Lib.*.dll</c> из <c>libs/</c> рядом с хостом. Без этого
	/// программа, собранная <c>exe</c>/<c>dist</c>, не видела библиотеки (kern.db и др.).
	/// </summary>
	static partial void AddLinkedLibraries(List<Assembly> assemblies);

	private static Assembly[] RuntimeAssemblies()
	{
		var assemblies = new List<Assembly> { typeof(CoreModule).Assembly };
		AddLinkedLibraries(assemblies);
		if (assemblies.Count > 1) return [.. assemblies];
		string libraries = Path.Combine(AppContext.BaseDirectory, "libs");
		if (!Directory.Exists(libraries))
			return [.. assemblies];
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string file in Directory.EnumerateFiles(libraries, "Kern.Lib.*.dll", SearchOption.AllDirectories))
		{
			if (!seen.Add(Path.GetFileName(file)))
				continue;
			try
			{
				assemblies.Add(Assembly.LoadFrom(file));
			}
			catch (Exception exception) when (exception is IOException or BadImageFormatException)
			{
			}
		}
		return [.. assemblies];
	}

	private static KValue Wait(Interpreter interpreter, KValue value)
	{
		if (value.Ref is not KTask task)
			return value;

		long start = Environment.TickCount64;
		while (!task.IsCompleted)
		{
			if (interpreter.Scheduler.HasWork)
			{
				interpreter.Scheduler.RunUntilIdle();
				continue;
			}

			if (Environment.TickCount64 - start > 30_000)
				throw new KernPanic("асинхронная операция не завершилась: нет внешних событий");
			interpreter.Scheduler.WaitForWork(TimeSpan.FromMilliseconds(50));
		}

		return task.Unwrap();
	}
}
