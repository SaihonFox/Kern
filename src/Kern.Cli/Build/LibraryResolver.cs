using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace Kern.Cli.Build;

/// <summary>
/// Поиск внешних библиотек <c>Kern.Lib.*.dll</c> (docs/BUILDER.md §6): переменная
/// окружения <c>KERN_LIBS</c>, <c>libs</c> рядом с kernc, <c>~/.kern/libs</c>, <c>libs</c>
/// проекта и явные <c>lib_path</c>. Библиотека подключается по имени модуля
/// (<c>t.lib("kern.db")</c>).
/// </summary>
internal static class LibraryResolver
{
	private static readonly Dictionary<string, Assembly> Cache = new(StringComparer.OrdinalIgnoreCase);
	private static readonly Lock Gate = new();
	private static readonly HashSet<string> SearchDirectories = new(StringComparer.OrdinalIgnoreCase);
	private static bool _nativeResolverInstalled;
	private static bool _managedResolverInstalled;

	public static IReadOnlyList<Assembly> Resolve(BuildSession session, TargetModel target) =>
		Resolve(session.Root, target, session.Workspace.LibPaths);

	internal const string LibraryAttribute = "kern.runtime.library";

	public static IReadOnlyList<Assembly> ResolveBytecode(string path, Kern.Bytecode.KbcModule module)
	{
		string[] names = [.. module.Attributes
			.Where(a => a.Name == LibraryAttribute && a.Args.Count == 1 && a.Args[0].Kind == Kern.Bytecode.KConstKind.Str)
			.Select(a => a.Args[0].AsStr).Distinct(StringComparer.Ordinal)];
		foreach (string name in names)
			if (name.Length == 0 || name.EndsWith('.') || name.Any(c => !char.IsLetterOrDigit(c) && c is not ('.' or '_' or '-')))
				throw new BuildException($"некорректное имя библиотеки в .kbc: {name}");
		return Resolve(Path.GetDirectoryName(Path.GetFullPath(path))!, new TargetModel { Name = Path.GetFileNameWithoutExtension(path), Libs = names }, []);
	}

	private static IReadOnlyList<Assembly> Resolve(string directory, TargetModel target, IReadOnlyList<string> paths)
	{
		if (target.Libs.Count == 0)
			return [];

		InstallNativeResolver();
		var roots = SearchRoots(directory, target, paths);
		lock (Gate)
		{
			foreach (string root in roots)
				SearchDirectories.Add(root);
		}

		var assemblies = new List<Assembly>(target.Libs.Count);
		foreach (string library in target.Libs)
		{
			string path = Find(library, roots)
				?? throw new BuildException(
					$"библиотека '{library}' не найдена; искали в: {string.Join(", ", roots)}");
			lock (Gate)
			{
				SearchDirectories.Add(Path.GetDirectoryName(path) ?? "");
				if (!Cache.TryGetValue(path, out Assembly? assembly))
				{
					try
					{
						assembly = Assembly.LoadFrom(path);
					}
					catch (Exception exception) when (exception is IOException or BadImageFormatException)
					{
						throw new BuildException($"не удалось загрузить библиотеку {path}: {exception.Message}");
					}

					Cache[path] = assembly;
				}

				assemblies.Add(assembly);
			}
		}

		return assemblies;
	}

	private static void InstallNativeResolver()
	{
		lock (Gate)
		{
			if (!_nativeResolverInstalled)
			{
				_nativeResolverInstalled = true;
				NativeLibrary.SetDllImportResolver(typeof(LibraryResolver).Assembly, ResolveDll);
				AssemblyLoadContext.Default.ResolvingUnmanagedDll += (assembly, name) => ResolveNative(assembly, name);
			}

			if (!_managedResolverInstalled)
			{
				_managedResolverInstalled = true;
				AssemblyLoadContext.Default.Resolving += ResolveManaged;
			}
		}
	}

	/// <summary>
	/// Разрешает зависимости внешних библиотек (<c>Kern.Lib.Backend</c> → <c>Kern.Lib.Di</c>):
	/// ищет DLL в известных каталогах и на уровень ниже (<c>libs/_out/&lt;имя&gt;/</c>).
	/// </summary>
	private static Assembly? ResolveManaged(AssemblyLoadContext context, AssemblyName name)
	{
		if (name.Name is null)
			return null;
		List<string> directories;
		lock (Gate)
			directories = [.. SearchDirectories];

		foreach (string directory in directories)
		{
			if (directory.Length == 0)
				continue;
			string direct = Path.Combine(directory, name.Name + ".dll");
			if (File.Exists(direct))
				return context.LoadFromAssemblyPath(Path.GetFullPath(direct));
			if (!Directory.Exists(directory))
				continue;
			try
			{
				foreach (string nested in Directory.EnumerateDirectories(directory))
				{
					string candidate = Path.Combine(nested, name.Name + ".dll");
					if (File.Exists(candidate))
						return context.LoadFromAssemblyPath(Path.GetFullPath(candidate));
				}
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
				// Каталог недоступен — пробуем следующий корень.
			}
		}

		return null;
	}

	private static IntPtr ResolveDll(string name, Assembly assembly, DllImportSearchPath? searchPath)
	{
		_ = searchPath;
		return ResolveNative(assembly, name);
	}

	// Только внешние DLL имеют путь. Для встроенной сборки поиск продолжает загрузчик .NET.
	[UnconditionalSuppressMessage("SingleFile", "IL3000", Justification = "Путь нужен только для внешней DLL. Пустой Location обработан явно.")]
	private static string? ExternalPath(Assembly? assembly) =>
		assembly is { IsDynamic: false } && assembly.Location is { Length: > 0 } path ? path : null;

	internal static string RequireExternalPath(Assembly assembly) =>
		ExternalPath(assembly) ?? throw new BuildException($"Нет файла внешней библиотеки '{assembly.GetName().Name}'");

	private static IntPtr ResolveNative(Assembly? assembly, string name)
	{
		if (ExternalPath(assembly) is { } location)
		{
			string? directory = Path.GetDirectoryName(location);
			if (directory is not null)
			{
				string rid = RuntimeInformation.RuntimeIdentifier;
				string[] candidates =
				[
					Path.Combine(directory, "runtimes", rid, "native", name + ".dll"),
					Path.Combine(directory, "runtimes", rid, "native", name),
					Path.Combine(directory, name + ".dll"),
					Path.Combine(directory, name),
				];
				foreach (string candidate in candidates)
					if (NativeLibrary.TryLoad(candidate, out IntPtr handle))
						return handle;
			}
		}

		return IntPtr.Zero;
	}

	private static IReadOnlyList<string> SearchRoots(string project, TargetModel target, IReadOnlyList<string> paths)
	{
		var roots = new List<string>();
		string? environment = Environment.GetEnvironmentVariable("KERN_LIBS");
		if (!string.IsNullOrWhiteSpace(environment))
			roots.AddRange(environment.Split(
				OperatingSystem.IsWindows() ? ';' : ':',
				StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

		string baseDirectory = AppContext.BaseDirectory;
		roots.Add(Path.Combine(baseDirectory, "libs"));
		for (DirectoryInfo? directory = new(baseDirectory); directory is not null; directory = directory.Parent)
		{
			roots.Add(Path.Combine(directory.FullName, "libs"));
			roots.Add(Path.Combine(directory.FullName, "libs", "_out"));
		}

		roots.Add(Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".kern", "libs"));
		roots.Add(Path.Combine(project, "libs"));
		roots.Add(Path.Combine(project, "libs", "_out"));
		foreach (string path in paths.Concat(target.LibPaths))
			roots.Add(Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(project, path)));
		for (DirectoryInfo? directory = Directory.GetParent(project); directory is not null; directory = directory.Parent)
		{
			roots.Add(Path.Combine(directory.FullName, "libs"));
			roots.Add(Path.Combine(directory.FullName, "libs", "_out"));
		}
		return [.. roots.Distinct(StringComparer.OrdinalIgnoreCase)];
	}

	private static string? Find(string library, IReadOnlyList<string> roots)
	{
		string shortName = library.Split('.').Last();
		string decorated = char.ToUpperInvariant(shortName[0]) + shortName[1..];
		string[] candidates =
		[
			$"Kern.Lib.{decorated}.dll",
			$"Kern.Lib.{shortName}.dll",
			$"{shortName}.dll",
		];
		foreach (string root in roots)
		{
			if (File.Exists(root))
			{
				if (candidates.Contains(Path.GetFileName(root), StringComparer.OrdinalIgnoreCase))
					return root;
				continue;
			}

			if (!Directory.Exists(root))
				continue;
			foreach (string candidate in candidates)
			{
				string direct = Path.Combine(root, candidate);
				if (File.Exists(direct))
					return direct;
			}

			try
			{
				foreach (string directory in Directory.EnumerateDirectories(root))
					foreach (string candidate in candidates)
					{
						string nested = Path.Combine(directory, candidate);
						if (File.Exists(nested))
							return nested;
					}
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
				// Нечитаемый корень поиска просто пропускаем; ошибка будет ниже, если DLL нет.
			}
		}

		return null;
	}
}
