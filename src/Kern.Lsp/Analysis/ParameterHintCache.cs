using Kern.Core.Diagnostics;
using Kern.Lsp.Protocol;

namespace Kern.Lsp.Analysis;

internal readonly record struct ParameterHint(int Offset, string Name, TextSpan Call);

/// <summary>Сохраняет подписи неизменённых вызовов, пока компилятор разбирает правку.</summary>
internal sealed class ParameterHintCache
{
	private sealed record DocumentHints(string Text, IReadOnlyList<ParameterHint> Hints);
	private readonly Dictionary<string, DocumentHints> _documents = new(StringComparer.Ordinal);

	public void Update(DocumentStore documents, ExpressionSemantics semantics, IReadOnlySet<string> analyzedPaths,
		bool complete)
	{
		foreach (string uri in _documents.Keys.Where(uri => documents.Text(uri) is null).ToArray())
			_documents.Remove(uri);

		foreach (string uri in documents.Uris)
		{
			string text = documents.Text(uri)!;
			string path = documents.RelativePath(uri);
			var previous = _documents.GetValueOrDefault(uri);
			bool analyzed = analyzedPaths.Contains(path);
			var current = analyzed ? semantics.ParameterHints(path) : [];
			IReadOnlyList<ParameterHint> hints;
			if (analyzed && complete)
				hints = [.. current];
			else
			{
				var retained = previous is null ? [] : Retain(previous, text);
				hints = [.. current.Concat(retained).DistinctBy(hint => hint.Offset).OrderBy(hint => hint.Offset)];
			}
			_documents[uri] = new DocumentHints(text, hints);
		}
	}

	public IEnumerable<ParameterHint> InRange(string uri, int start, int end) =>
		_documents.TryGetValue(uri, out var document)
			? document.Hints.SkipWhile(hint => hint.Offset < start).TakeWhile(hint => hint.Offset < end)
			: [];

	private static IEnumerable<ParameterHint> Retain(DocumentHints previous, string text)
	{
		if (previous.Text == text)
			return previous.Hints;

		// LSP передаёт весь текст документа. Выделяем изменённый участок по общим краям.
		string old = previous.Text;
		int common = System.Math.Min(old.Length, text.Length);
		int start = 0;
		while (start < common && old[start] == text[start])
			start++;
		int suffix = 0;
		while (suffix < common - start && old[old.Length - 1 - suffix] == text[text.Length - 1 - suffix])
			suffix++;
		int oldEnd = old.Length - suffix;
		int shift = text.Length - old.Length;

		return previous.Hints.Where(hint => hint.Call.End <= start || hint.Call.Start >= oldEnd)
			.Select(hint => hint.Call.Start < oldEnd ? hint : hint with
			{
				Offset = hint.Offset + shift,
				Call = new TextSpan(hint.Call.Start + shift, hint.Call.Length),
			});
	}
}
