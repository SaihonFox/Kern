using Kern.Compiler.Compilation;
using Kern.Core.Diagnostics;

namespace Kern.Lsp.Analysis;

/// <summary>Переход от смещений раскрытого файла к позициям исходного текста.</summary>
public sealed class SourceOrigins
{
	private readonly List<int> _characters;
	private readonly List<int> _generated;
	private readonly int _originalLength;

	public SourceOrigins(int length)
	{
		_originalLength = length;
		_characters = [.. Enumerable.Range(0, length)];
		_generated = [.. Enumerable.Repeat(-1, length)];
	}

	public sealed record Edit(int Start, int Length, int ReplacementLength,
		IReadOnlyList<(int Output, int Input, int Length)> Copies);

	public void Apply(IReadOnlyList<(int Start, int Length, string Replacement)> edits) =>
		Apply([.. edits.Select(edit => new Edit(edit.Start, edit.Length, edit.Replacement.Length, []))]);

	public void Apply(IReadOnlyList<Edit> edits)
	{
		foreach (var (start, length, replacementLength, copies) in edits.OrderByDescending(edit => edit.Start))
		{
			int anchor = GeneratedAnchor(start) ?? Start(start);
			int[] positions = [.. Enumerable.Repeat(~anchor, replacementLength)];
			foreach (var (output, input, count) in copies)
				for (int index = 0; index < count; index++)
					positions[output + index] = _characters[input + index];

			_characters.RemoveRange(start, length);
			_characters.InsertRange(start, positions);
			_generated.RemoveRange(start, length);
			_generated.InsertRange(start, Enumerable.Repeat(anchor, replacementLength));
		}
	}

	internal int? GeneratedAnchor(int offset) =>
		offset < _generated.Count && _generated[offset] >= 0 ? _generated[offset] : null;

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

	internal bool IsOriginal(TextSpan span)
	{
		if (span.Length == 0 || span.End > _characters.Count || _characters[span.Start] < 0)
			return false;
		int start = _characters[span.Start];
		for (int index = 1; index < span.Length; index++)
			if (_characters[span.Start + index] != start + index)
				return false;
		return true;
	}
}

public sealed record ExpandedSources(IReadOnlyList<ProjectSourceFile> Files,
	IReadOnlyDictionary<string, SourceOrigins> Origins, IReadOnlyList<ProjectDiagnostic> Diagnostics);
