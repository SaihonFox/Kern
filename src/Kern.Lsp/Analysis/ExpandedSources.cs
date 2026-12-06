using Kern.Compiler.Compilation;
using Kern.Core.Diagnostics;

namespace Kern.Lsp.Analysis;

/// <summary>Переход от смещений раскрытого файла к позициям исходного текста.</summary>
public sealed class SourceOrigins
{
	private List<int> _characters;
	private readonly int _originalLength;

	public SourceOrigins(int length)
	{
		_originalLength = length;
		_characters = [.. Enumerable.Range(0, length)];
	}

	public void Apply(IReadOnlyList<(int Start, int Length, string Replacement)> edits)
	{
		foreach (var (start, length, replacement) in edits.OrderByDescending(edit => edit.Start))
		{
			int anchor = start < _characters.Count ? Decode(_characters[start]) : _originalLength;
			_characters.RemoveRange(start, length);
			_characters.InsertRange(start, Enumerable.Repeat(~anchor, replacement.Length));
		}
	}

	private static int Decode(int value) => value < 0 ? ~value : value;

	internal int Start(int offset) => offset < _characters.Count ? Decode(_characters[offset]) : _originalLength;
	internal int End(int offset) => offset == 0 ? 0
		: offset <= _characters.Count && _characters[offset - 1] >= 0 ? _characters[offset - 1] + 1
		: Start(offset);

	internal TextSpan Map(TextSpan span)
	{
		int start = Start(span.Start);
		int end = span.Length == 0 ? start : End(span.End);
		return new TextSpan(start, System.Math.Max(0, end - start));
	}

	internal bool IsOriginal(TextSpan span) => span.Length > 0 && span.End <= _characters.Count &&
		_characters[span.Start] >= 0 && _characters[span.End - 1] - _characters[span.Start] == span.Length - 1;
}

public sealed record ExpandedSources(IReadOnlyList<ProjectSourceFile> Files,
	IReadOnlyDictionary<string, SourceOrigins> Origins, IReadOnlyList<ProjectDiagnostic> Diagnostics);
