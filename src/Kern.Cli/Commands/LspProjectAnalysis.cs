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
	public static AnalysisService Create() => new()
	{
		LoadTarget = LoadTarget,
		ExpandSources = ExpandSources,
	};

	private static AnalysisProject? LoadTarget(string root, string focus, IReadOnlyList<ProjectSourceFile> open)
	{
		string? script = open.FirstOrDefault(file => file.RelativePath == BuildSession.ScriptName)?.Text;
		if (Path.GetFileName(focus) == BuildSession.ScriptName ||
			script is null && !File.Exists(Path.Combine(root, BuildSession.ScriptName)))
			return null;
		var session = WithoutConsoleOutput(() => BuildSession.OpenEditorSnapshot(root, script));
		string active = Path.GetFullPath(focus, root);
		var pending = open.ToDictionary(file => Path.GetFullPath(file.RelativePath, root),
			file => file.Text, OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
		foreach (var target in session.Workspace.Targets.Where(target => !target.IsConvention)
			.OrderBy(target => target.IsLibrary))
		{
			var sources = BuildTargetSources.Collect(session, target, pending);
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
				return new ProjectSourceFile(path, file.Text, file.ModulePath);
			}).ToArray();
			return new AnalysisProject(files, session.CatalogFor(target));
		}
		return null;
	}

	private static ExpandedSources ExpandSources(IReadOnlyList<ProjectSourceFile> files, NativeCatalog catalog)
	{
		var originals = files.ToDictionary(file => file.RelativePath);
		var origins = new Dictionary<string, SourceOrigins>();
		var expansion = WithoutConsoleOutput(() => MacroEngine.Expand(
			[.. files.Select(file => (file.RelativePath, file.Text))], "lsp",
			input => SourceCompiler.CompileFiles(
				[.. input.Select(file => (originals[file.Path].ModulePath ?? file.Path, file.Text))],
				"lsp_macros", catalog, CompileOptions.Default, expandMacros: false),
			(path, edits) =>
			{
				if (!origins.TryGetValue(path, out var map))
					origins.Add(path, map = new SourceOrigins(originals[path].Text.Length));
				map.Apply(edits);
			}));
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
