using System.Reflection;
using System.Text.RegularExpressions;
using Kern.Binding.Catalog;
using Kern.Compiler.Compilation;
using Kern.Lsp.Features;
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
	private string? _focus;
	private IReadOnlyList<ProjectDiagnostic> _diagnostics = [];
	private readonly ParameterHintCache _parameterHints = new();

	public Func<string, string, IReadOnlyList<ProjectSourceFile>, AnalysisProject?>? LoadTarget { get; init; }
	public Func<IReadOnlyList<ProjectSourceFile>, NativeCatalog, ExpandedSources>? ExpandSources { get; init; }
	public bool HasExpandedSources { get; private set; }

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

	public IReadOnlyList<ProjectDiagnostic> Snapshot(DocumentStore documents, string path) =>
		_root is null || _focus == path ? _diagnostics : Analyze(documents, path);

	public IReadOnlyList<ProjectDiagnostic> Analyze(DocumentStore documents, string? focus = null)
	{
		focus ??= documents.Uris.FirstOrDefault() is { } uri ? documents.RelativePath(uri) : null;
		_focus = focus;
		_diagnostics = AnalyzeCore(documents, focus);
		var paths = Last?.Bundle.Paths.ToHashSet(StringComparer.Ordinal) ?? [];
		_parameterHints.Update(documents, Semantics, paths, Last?.Success == true && !_diagnostics.Any(item => item.Diagnostic.IsError));
		return _diagnostics;
	}

	internal IEnumerable<ParameterHint> ParameterHints(string uri, int start, int end) =>
		_parameterHints.InRange(uri, start, end);

	private IReadOnlyList<ProjectDiagnostic> AnalyzeCore(DocumentStore documents, string? focus)
	{
		ArgumentNullException.ThrowIfNull(documents);
		var files = new List<ProjectSourceFile>(documents.ToProject());
		Semantics = new ExpressionSemantics();
		References = null;
		HasExpandedSources = false;
		try
		{
			var catalog = PrepareProject(files, documents, focus);
			if (files.Count == 0)
			{
				Last = null;
				Index = null;
				return [];
			}
			ExpandedSources? expanded = ExpandSources?.Invoke(files, catalog);
			var openPaths = documents.Uris.Select(documents.RelativePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
			var sourceFiles = (expanded?.Files ?? files)
				.Select(file => file with { Lint = openPaths.Contains(file.RelativePath) })
				.ToArray();
			HasExpandedSources = expanded is { Origins.Count: > 0 };
			Semantics = new ExpressionSemantics(expanded?.Origins);
			var references = new SourceReferences(sourceFiles, catalog, expanded?.Origins,
				HasExpandedSources ? files : null, ExpandSources);
			Last = ProjectCompiler.Compile(sourceFiles, "lsp", catalog, Semantics.Add, references.AddModule, Semantics.AddScope);
			References = references;
			Index = Last.Module is { } module
				? new LspIndex(module.Symbol, ModuleNames(files, catalog))
				: null;
			if (expanded is null)
				return Last.Diagnostics;
			return [.. expanded.Diagnostics, .. Last.Diagnostics.Select(item =>
				expanded.Origins.GetValueOrDefault(item.Path) is { } map
					? item with { Diagnostic = item.Diagnostic with
					{
						Span = map.Map(item.Diagnostic.Span),
						Notes = item.Diagnostic.Notes?.Select(note => note with { Span = map.Map(note.Span) }).ToArray(),
					} }
					: item)];
		}
		catch (Exception exception)
		{
			// LSP не должен падать из-за одного битого документа: отдаём ошибку как строку.
			Last = null;
			Index = null;
			return files.Count == 0 ? [] :
			[
				new ProjectDiagnostic(
					focus ?? files[0].RelativePath,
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
		string insertion = SignatureHints.RepairCompletion(text, offset, "__lsp_member");
		return AnalyzeProbe(documents, path, text.Insert(offset, insertion));
	}

	internal (LspIndex? Index, ExpressionSemantics Semantics) ForSignature(
		DocumentStore documents, string path, string text, int offset)
	{
		if (Index is not null)
			return (Index, Semantics);
		string repair = SignatureHints.Repair(text, offset);
		return repair.Length == 0 ? (Index, Semantics) : AnalyzeProbe(documents, path, text.Insert(offset, repair));
	}

	private (LspIndex? Index, ExpressionSemantics Semantics) AnalyzeProbe(DocumentStore documents, string path, string text)
	{
		var files = new List<ProjectSourceFile>(documents.ToProject());
		int current = files.FindIndex(file => file.RelativePath == path);
		if (current < 0)
			return (Index, Semantics);
		files[current] = new ProjectSourceFile(path, text);
		var catalog = PrepareProject(files, documents, path);
		var expanded = ExpandSources?.Invoke(files, catalog);
		var semantics = new ExpressionSemantics(expanded?.Origins);
		var result = ProjectCompiler.Compile(expanded?.Files ?? files, "lsp", catalog, semantics.Add, scopeResolved: semantics.AddScope);
		return result.Module is { } module
			? (new LspIndex(module.Symbol, ModuleNames(files, catalog)), semantics)
			: (Index, Semantics);
	}

	private NativeCatalog PrepareProject(List<ProjectSourceFile> files, DocumentStore documents, string? focus)
	{
		var catalog = _catalog;
		if (_root is not null && focus is not null && Path.GetFileName(focus) == "build.kern")
			files.RemoveAll(file => file.RelativePath != focus);
		else if (_root is not null && focus is not null && LoadTarget?.Invoke(_root, focus, files) is { } target)
		{
			files.Clear();
			files.AddRange(target.Files);
			catalog = target.Catalog;
		}
		else
			AddProjectFiles(files, documents, focus);
		ConfigureBuildScripts(files);
		var sources = files.Select(file => (file.RelativePath, file.Text)).ToArray();
		files.AddRange(StdSources.Include(sources).Skip(sources.Length)
			.Select(file => new ProjectSourceFile(file.Path, file.Text)));
		return DotnetImport.Apply(catalog, sources.Select(file => file.Text));
	}

	/// <summary>Добавить неоткрытые `.kern`-файлы проекта, чтобы `use` между файлами работал.</summary>
	private void AddProjectFiles(List<ProjectSourceFile> files, DocumentStore documents, string? focus)
	{
		if (string.IsNullOrEmpty(_root) || !Directory.Exists(_root))
			return;

		string projectRoot = focus is null ? _root : ProjectFolders.Find(_root, focus);
		files.RemoveAll(file => ProjectFolders.Find(_root, file.RelativePath) != projectRoot);
		for (int index = 0; index < files.Count; index++)
			files[index] = files[index] with
			{
				ModulePath = Path.GetRelativePath(projectRoot, Path.GetFullPath(files[index].RelativePath, _root)),
			};
		string sourceRoot = Path.Combine(projectRoot, "src");
		IEnumerable<string> paths = Directory.Exists(sourceRoot)
			? Directory.EnumerateFiles(sourceRoot, "*.kern", SearchOption.AllDirectories)
			: Directory.EnumerateFiles(projectRoot, "*.kern", SearchOption.TopDirectoryOnly);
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
				files.Add(new ProjectSourceFile(relative, File.ReadAllText(path), Path.GetRelativePath(projectRoot, path)));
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
			string module = Path.ChangeExtension(file.ModulePath ?? file.RelativePath, null)?.Replace('\\', '/').Replace('/', '.')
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
