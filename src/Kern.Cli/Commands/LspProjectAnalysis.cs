using Kern.Binding.Catalog;
using Kern.Cli.Build;
using Kern.Cli.Infrastructure;
using Kern.Cli.Kbc;
using Kern.Cli.Macros;
using Kern.Compiler.Compilation;
using Kern.Core.Diagnostics;
using Kern.Lsp.Analysis;
using Kern.Lsp.Protocol;

namespace Kern.Cli.Commands;

internal static class LspProjectAnalysis
{
	public static AnalysisService Create() => Create(executeProjectCode: true);

	public static AnalysisService Create(bool executeProjectCode) => new()
	{
		LoadTarget = (root, focus, open) => LoadTarget(root, focus, open, executeProjectCode),
		ExpandSources = (files, catalog) => ExpandSources(files, catalog, executeProjectCode),
	};

	private static AnalysisProject? LoadTarget(string root, string focus, IReadOnlyList<ProjectSourceFile> open, bool executeProjectCode)
	{
		var pending = open.ToDictionary(file => Path.GetFullPath(file.RelativePath, root),
			file => file.Text, OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
		string? project = ProjectFolders.FindBuild(root, focus, pending.ContainsKey);
		if (project is null || Path.GetFileName(focus) == BuildSession.ScriptName)
			return null;
		string scriptPath = Path.Combine(project, BuildSession.ScriptName);
		string? script = pending.GetValueOrDefault(scriptPath);
		var session = executeProjectCode
			? WithoutConsoleOutput(() => BuildSession.OpenEditorSnapshot(project, script))
			: EditorBuildDeclarations.Read(project, script ?? File.ReadAllText(scriptPath));
		if (session is null)
			return null;
		string active = Path.GetFullPath(focus, root);
		BuildException? invalidTarget = null;
		foreach (var target in session.Workspace.Targets.Where(target => !target.IsConvention)
			.OrderBy(target => target.IsLibrary))
		{
			IReadOnlyList<BuildSourceFile> sources;
			try
			{
				sources = BuildTargetSources.Collect(session, target, pending);
			}
			catch (BuildException exception)
			{
				invalidTarget ??= exception;
				continue;
			}
			if (!sources.Any(file => string.Equals(file.FullPath, active,
				OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)))
				continue;
			var linked = BuildTargetCompiler.WithStubs(sources, KbcDependency.Load(session.Root, target.KbcPaths));
			var physical = sources.Select(file => file.FullPath).ToHashSet(StringComparer.Ordinal);
			var files = linked.Select(file =>
			{
				if (!physical.Contains(file.FullPath))
					return new ProjectSourceFile(".kern-lsp-kbc/" + file.ModulePath, file.Text, file.ModulePath);
				string path = Path.GetRelativePath(root, file.FullPath).Replace('\\', '/');
				return new ProjectSourceFile(path, file.Text, file.ModulePath) { Package = file.Package };
			}).ToArray();
			return new AnalysisProject(files, session.CatalogFor(target));
		}
		if (invalidTarget is not null && executeProjectCode)
			throw invalidTarget;
		return null;
	}

	private static ExpandedSources ExpandSources(IReadOnlyList<ProjectSourceFile> files, NativeCatalog catalog, bool executeProjectCode)
	{
		var originals = files.ToDictionary(file => file.RelativePath);
		var origins = new Dictionary<string, SourceOrigins>();
		(string Path, string Text)[] inputs = [.. files.Select(file => (file.RelativePath, file.Text))];
		Action<string, IReadOnlyList<MacroSourceEdit>> record = (path, edits) =>
		{
			if (!origins.TryGetValue(path, out var map))
				origins.Add(path, map = new SourceOrigins(originals[path].Text.Length));
			map.Apply([.. edits.Select(edit => new SourceOrigins.Edit(
				edit.Start, edit.Length, edit.Replacement.Length, edit.Copies))]);
		};
		var expansion = WithoutConsoleOutput(() => executeProjectCode ? MacroEngine.Expand(inputs, "lsp",
			input => SourceCompiler.CompileFiles(
				[.. input.Select(file => (originals[file.Path].ModulePath ?? file.Path, file.Text))],
				"lsp_macros", catalog, CompileOptions.Default, expandMacros: false),
			record) : MacroEngine.ExpandStandard(inputs, record));
		var diagnostics = expansion.Messages.Select(message =>
		{
			var file = originals.GetValueOrDefault(message.Path) ?? files[0];
			int start = new TextMap(file.Text).Offset(System.Math.Max(0, message.Line - 1), message.Column - 1);
			return new ProjectDiagnostic(file.RelativePath,
				new Diagnostic(message.IsError ? "KRN1502" : "KRN1503", message.Text, new TextSpan(start, 0),
					message.IsError ? DiagnosticSeverity.Error : DiagnosticSeverity.Warning));
		}).ToArray();
		return new ExpandedSources([.. expansion.Files.Select(file => originals[file.Path] with { Text = file.Text })],
			origins, diagnostics);
	}

	private static T WithoutConsoleOutput<T>(Func<T> action)
	{
		TextWriter previous = Console.Out;
		try
		{
			Console.SetOut(TextWriter.Null);
			return action();
		}
		finally
		{
			Console.SetOut(previous);
		}
	}
}
