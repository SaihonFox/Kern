using System.Reflection;
using System.Text.RegularExpressions;
using Kern.Binding.Catalog;
using Kern.Compiler.Compilation;
using Kern.Lsp.Protocol;
using Kern.Runtime.Build;
using Kern.Std;

namespace Kern.Lsp.Analysis;

/// <summary>
/// Компилирует открытые документы (плюс `.kern`-файлы проекта с диска) как один проект и
/// отдаёт диагностику. Каталог нативов — <c>Kern.Runtime</c> плюс найденные
/// <c>libs/**/Kern.Lib.*.dll</c>; это позволяет видеть импорты и подсказки внешних библиотек.
/// </summary>
public sealed class AnalysisService
{
	private NativeCatalog _catalog;
	private string? _root;

	public AnalysisService()
		: this(NativeCatalog.Scan(typeof(Kern.Runtime.Core.CoreModule).Assembly))
	{
	}

	public AnalysisService(NativeCatalog catalog) => _catalog = catalog;

	public ProjectCompileResult? Last { get; private set; }

	/// <summary>Семантический снимок последнего успешного/частичного анализа.</summary>
	public LspIndex? Index { get; private set; }

	public SourceReferences? References { get; private set; }

	public ExpressionSemantics Semantics { get; private set; } = new();

	/// <summary>Задать корень workspace и пересобрать каталог с внешними библиотеками.</summary>
	public void SetRoot(string? root)
	{
		_root = root;
		_catalog = BuildCatalog(root);
	}

	public IReadOnlyList<ProjectDiagnostic> Analyze(DocumentStore documents)
	{
		ArgumentNullException.ThrowIfNull(documents);
		var files = new List<ProjectSourceFile>(documents.ToProject());
		AddProjectFiles(files, documents);
		var catalog = PrepareSources(files);

		Semantics = new ExpressionSemantics();
		References = null;
		if (files.Count == 0)
		{
			Last = null;
			Index = null;
			return [];
		}

		try
		{
			var references = new SourceReferences(files, catalog);
			Last = ProjectCompiler.Compile(files, "lsp", catalog, Semantics.Add, references.AddModule, Semantics.AddScope);
			References = references;
			Index = Last.Module is { } module
				? new LspIndex(module.Symbol, ModuleNames(files, catalog))
				: null;
			return Last.Diagnostics;
		}
		catch (Exception exception)
		{
			// LSP не должен падать из-за одного битого документа: отдаём ошибку как строку.
			Last = null;
			Index = null;
			return
			[
				new ProjectDiagnostic(
					files[0].RelativePath,
					new Kern.Core.Diagnostics.Diagnostic("KRN0000", "ошибка анализа: " + exception.Message, default))
			];
		}
	}

	/// <summary>После незавершённой точки связывает копию документа с именем-заглушкой.</summary>
	public (LspIndex? Index, ExpressionSemantics Semantics) ForCompletion(
		DocumentStore documents, string path, string text, int offset)
	{
		if (Index is not null || offset <= 0 || offset > text.Length || text[offset - 1] != '.')
			return (Index, Semantics);

		var files = new List<ProjectSourceFile>(documents.ToProject());
		int current = files.FindIndex(file => file.RelativePath == path);
		if (current < 0)
			return (Index, Semantics);
		files[current] = new ProjectSourceFile(path, text.Insert(offset, "__lsp_member"));
		AddProjectFiles(files, documents);
		var catalog = PrepareSources(files);
		var semantics = new ExpressionSemantics();
		var result = ProjectCompiler.Compile(files, "lsp", catalog, semantics.Add, scopeResolved: semantics.AddScope);
		return result.Module is { } module
			? (new LspIndex(module.Symbol, ModuleNames(files, catalog)), semantics)
			: (Index, Semantics);
	}

	private NativeCatalog PrepareSources(List<ProjectSourceFile> files)
	{
		ConfigureBuildScripts(files);
		var sources = files.Select(file => (file.RelativePath, file.Text)).ToArray();
		files.AddRange(StdSources.Include(sources).Skip(sources.Length)
			.Select(file => new ProjectSourceFile(file.Path, file.Text)));
		return DotnetImport.Apply(_catalog, sources.Select(file => file.Text));
	}

	/// <summary>Добавить неоткрытые `.kern`-файлы проекта, чтобы `use` между файлами работал.</summary>
	private void AddProjectFiles(List<ProjectSourceFile> files, DocumentStore documents)
	{
		if (string.IsNullOrEmpty(_root) || !Directory.Exists(_root))
			return;

		string sourceRoot = Path.Combine(_root, "src");
		IEnumerable<string> paths = Directory.Exists(sourceRoot)
			? Directory.EnumerateFiles(sourceRoot, "*.kern", SearchOption.AllDirectories)
			: Directory.EnumerateFiles(_root, "*.kern", SearchOption.TopDirectoryOnly);
		var known = new HashSet<string>(
			files.Select(file => file.RelativePath.Replace('\\', '/')),
			StringComparer.OrdinalIgnoreCase);

		foreach (string path in paths.OrderBy(path => path, StringComparer.Ordinal))
		{
			string relative = Path.GetRelativePath(_root, path).Replace('\\', '/');
			if (!known.Add(relative))
				continue;
			try
			{
				files.Add(new ProjectSourceFile(relative, File.ReadAllText(path)));
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
			}
		}

		files.Sort((left, right) => string.CompareOrdinal(left.RelativePath, right.RelativePath));
	}

	/// <summary>
	/// <c>build.kern</c> компилируется CLI вместе с встроенным <c>build_prelude</c>; LSP
	/// подставляет тот же prelude (с заглушкой <c>__build_env</c>), чтобы <c>workspace</c>,
	/// <c>target</c>, <c>profile</c> и их члены были видны в редакторе.
	/// </summary>
	private static void ConfigureBuildScripts(List<ProjectSourceFile> files)
	{
		var builds = files
			.Select((file, index) => (File: file, Index: index))
			.Where(item => string.Equals(Path.GetFileName(item.File.RelativePath), "build.kern",
				StringComparison.OrdinalIgnoreCase))
			.ToList();
		if (builds.Count == 0 ||
			files.Any(file => string.Equals(file.RelativePath, BuildPrelude.Path, StringComparison.Ordinal)))
			return;

		foreach (var (file, index) in builds)
		{
			string text = Regex.Replace(
				file.Text,
				@"(?m)^\s*use\s+kern\.build[^\r\n]*(?:\r?\n)?",
				match => Regex.Replace(match.Value, @"[^\r\n]", " "));
			files[index] = new ProjectSourceFile(file.RelativePath, text + BuildPrelude.Import);
		}
		files.Add(new ProjectSourceFile(BuildPrelude.Path, BuildPrelude.AnalysisSource));
	}

	private static IReadOnlyList<string> ModuleNames(		IReadOnlyList<ProjectSourceFile> files,
		NativeCatalog catalog)
	{
		var names = new HashSet<string>(catalog.Modules.Select(module => module.Name), StringComparer.Ordinal);
		foreach (ProjectSourceFile file in files)
		{
			string module = Path.ChangeExtension(file.RelativePath, null)?.Replace('\\', '/').Replace('/', '.')
				?? file.RelativePath;
			if (module.StartsWith("src.", StringComparison.Ordinal))
				module = module[4..];
			names.Add(module);
		}
		return [.. names.OrderBy(name => name, StringComparer.Ordinal)];
	}

	private static NativeCatalog BuildCatalog(string? root)
	{
		var assemblies = new List<Assembly> { typeof(Kern.Runtime.Core.CoreModule).Assembly };
		var roots = new List<string>();
		if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
			roots.Add(root);
		string? environment = Environment.GetEnvironmentVariable("KERN_LIBS");
		if (!string.IsNullOrWhiteSpace(environment))
			roots.AddRange(environment.Split(
				OperatingSystem.IsWindows() ? ';' : ':',
				StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
		roots.Add(AppContext.BaseDirectory);

		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string library in roots.SelectMany(LibraryFiles))
		{
			if (!seen.Add(Path.GetFullPath(library)))
				continue;
			try
			{
				assemblies.Add(Assembly.LoadFrom(library));
			}
			catch (Exception exception) when (exception is IOException or BadImageFormatException or FileLoadException)
			{
			}
		}
		try
		{
			return NativeCatalog.Scan(assemblies);
		}
		catch (Exception)
		{
			return NativeCatalog.Scan(typeof(Kern.Runtime.Core.CoreModule).Assembly);
		}
	}

	private static IEnumerable<string> LibraryFiles(string root)
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		for (DirectoryInfo? current = new(root); current is not null; current = current.Parent)
		{
			foreach (string candidate in new[]
				{
					Path.Combine(current.FullName, "libs"),
					Path.Combine(current.FullName, "libs", "_out"),
				})
			{
				if (!seen.Add(candidate) || !Directory.Exists(candidate))
					continue;
				IEnumerable<string> files;
				try
				{
					files = Directory.EnumerateFiles(candidate, "Kern.Lib.*.dll", SearchOption.AllDirectories);
				}
				catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
				{
					continue;
				}
				foreach (string file in files)
					yield return file;
			}
		}
	}
}
