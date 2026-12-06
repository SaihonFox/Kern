using System.Text;
using Kern.Compiler.Compilation;

namespace Kern.Lsp.Analysis;

public sealed partial class SourceReferences
{
	/// <summary>Проверяем предложенную правку в отдельном снимке, включая захват имён.</summary>
	private void ValidateRename(Occurrence[] occurrences, string replacement)
	{
		var byFile = occurrences.ToLookup(item => item.Path);
		var files = new List<ProjectSourceFile>();
		var expected = new HashSet<(string Path, int Start)>();
		foreach (var source in _sources)
		{
			var result = new StringBuilder();
			int copied = 0;
			foreach (var item in byFile[source.RelativePath].OrderBy(item => item.Span.Start))
			{
				result.Append(source.Text, copied, item.Span.Start - copied);
				expected.Add((source.RelativePath, result.Length));
				result.Append(replacement);
				copied = item.Span.End;
			}
			result.Append(source.Text, copied, source.Text.Length - copied);
			files.Add(source with { Text = result.ToString() });
		}

		var snapshot = new SourceReferences(files, _catalog);
		var compiled = ProjectCompiler.Compile(files, "lsp", _catalog, moduleBound: snapshot.AddModule);
		if (!compiled.Success)
			throw new LspException(-32602, "после переименования проект не проходит проверку компилятора");
		var first = expected.First();
		var target = snapshot.At(first.Path, first.Start);
		if (target is null || !expected.SetEquals(snapshot._locations.Values
			.Where(item => Same(item.Symbol, target.Symbol)).Select(item => (item.Path, item.Span.Start))))
			throw new LspException(-32602, "переименование меняет разрешение имён в проекте");
	}
}
