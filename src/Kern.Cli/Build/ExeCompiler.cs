using Kern.Cli.Infrastructure;

namespace Kern.Cli.Build;

/// <summary>
/// <c>kernc exe</c> и встроенная задача <c>&lt;цель&gt;:exe</c> (docs/BUILDER.md §2):
/// <c>dist/&lt;имя&gt;[.exe]</c> содержит однофайловый хост и байткод.
/// </summary>
internal static class ExeCompiler
{
	public static string Build(BuildSession session, TargetModel? target, CliOptions options, TextWriter stderr, string? output = null)
	{
		ArgumentNullException.ThrowIfNull(session);
		TargetModel selected = target ?? session.Workspace.DefaultAppTarget()
			?? throw new BuildException("в build.kern нет app-цели для exe");
		if (selected.IsLibrary)
			throw new BuildException($"цель '{selected.Name}' — библиотека; exe требует app-цель");
		string directory = output ?? Path.Combine(session.Root, "dist");
		// В дереве разработки есть исходники автономного хоста даже для проектов с CLR.
		if (NativeCompiler.PreferStandalone(options))
			return NativeCompiler.BuildProjectInto(session, selected, directory, options, stderr);
		DirectoryInfo temporary = Directory.CreateTempSubdirectory("kern-exe-");
		try
		{
			string path = Path.Combine(temporary.FullName, "program.kbc");
			BuildTargetResult compiled = BuildTargetCompiler.Compile(session, selected, path, write: true);
			if (!compiled.Compile.Success)
				throw new BuildException(Describe(compiled.Compile, selected));
			return ProgramBundle.Write(path, directory, selected.Name, options, stderr, LibraryResolver.Resolve(session, selected));
		}
		finally
		{
			temporary.Delete(recursive: true);
		}
	}

	/// <summary>
	/// Собрать приложение в указанный каталог: <c>&lt;dir&gt;/program.kbc</c>, хост
	/// <c>&lt;dir&gt;/&lt;имя&gt;[.exe]</c> и внешние библиотеки в <c>&lt;dir&gt;/libs</c>.
	/// Используется командой и задачей <c>dist</c>.
	/// </summary>
	public static string BuildInto(BuildSession session, TargetModel selected, string directory)
	{
		ArgumentNullException.ThrowIfNull(session);
		ArgumentNullException.ThrowIfNull(selected);
		if (selected.IsLibrary)
			throw new BuildException($"цель '{selected.Name}' — библиотека; exe/dist требует app-цель");

		try
		{
			Directory.CreateDirectory(directory);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			throw new BuildException($"не удалось создать {directory}: {exception.Message}");
		}

		string program = Path.Combine(directory, "program.kbc");
		BuildTargetResult compiled = BuildTargetCompiler.Compile(session, selected, program, write: true);
		if (!compiled.Compile.Success)
			throw new BuildException(Describe(compiled.Compile, selected));
		CopyHost(directory, HostName(selected.Name));
		CopyLibraries(LibraryResolver.Resolve(session, selected), directory);
		return Path.Combine(directory, HostName(selected.Name));
	}

	private static string HostName(string project) =>
		OperatingSystem.IsWindows() ? project + ".exe" : project;

	private static void CopyHost(string dist, string hostName)
	{
		string source = AppContext.BaseDirectory;
		string[] files = Directory.GetFiles(source, "*", SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			string name = Path.GetFileName(file);
			if (!name.StartsWith("kernc.", StringComparison.OrdinalIgnoreCase) &&
				!name.StartsWith("Kern.", StringComparison.OrdinalIgnoreCase) &&
				!string.Equals(name, "kernc.exe", StringComparison.OrdinalIgnoreCase))
				continue;
			File.Copy(file, Path.Combine(dist, name), overwrite: true);
		}

		string host = Path.Combine(source, OperatingSystem.IsWindows() ? "kernc.exe" : "kernc");
		if (!File.Exists(host))
			throw new BuildException($"не найден хост kernc рядом с CLI: {host}");
		File.Copy(host, Path.Combine(dist, hostName), overwrite: true);
	}

	internal static void CopyLibraries(IReadOnlyList<System.Reflection.Assembly> libraries, string directory, bool bundled = false)
	{
		if (libraries.Count == 0)
			return;
		var included = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (bundled)
		{
			using var reader = new StreamReader(typeof(ExeCompiler).Assembly.GetManifestResourceStream("kern-host-files.txt")!);
			while (reader.ReadLine() is { } line)
				included.Add(line);
		}
		foreach (System.Reflection.Assembly assembly in libraries)
		{
			string source = Path.GetDirectoryName(LibraryResolver.RequireExternalPath(assembly))!;
			string target = Path.Combine(directory, "libs", Path.GetFileName(source));
			if (!Path.GetFullPath(target).Equals(source, StringComparison.OrdinalIgnoreCase))
				CopyDirectory(source, target, bundled ? included : null);
		}
	}

	private static void CopyDirectory(string source, string target, HashSet<string>? included)
	{
		foreach (string file in Directory.EnumerateFiles(source))
		{
			string name = Path.GetFileName(file);
			if (included is not null && (included.Contains(name) ||
				Path.GetExtension(file) is ".pdb" or ".xml" or ".cs" or ".kern" or ".kbc" ||
				name.EndsWith(".deps.json", StringComparison.OrdinalIgnoreCase) ||
				name.StartsWith("kernc.", StringComparison.OrdinalIgnoreCase)))
				continue;
			Directory.CreateDirectory(target);
			File.Copy(file, Path.Combine(target, name), overwrite: true);
		}
		foreach (string child in Directory.EnumerateDirectories(source))
		{
			string name = Path.GetFileName(child);
			if (included is not null && name is not ("runtimes" or "native" or "lib") &&
				name != System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier)
				continue;
			CopyDirectory(child, Path.Combine(target, name), included);
		}
	}

	private static string Describe(CompileResult result, TargetModel target)
	{
		var lines = new List<string>();
		if (result.FailureMessage is { } failure)
			lines.Add(failure);
		lines.AddRange(result.ProjectMessages);
		lines.AddRange(result.NativeProblems);
		return lines.Count > 0
			? string.Join(Environment.NewLine, lines)
			: $"цель '{target.Name}' не скомпилировалась";
	}
}
