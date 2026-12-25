using Kern.Core.Diagnostics;
using Kern.Lsp.Protocol;

namespace Kern.Lsp.Features;

internal static class LintQuickFix
{
	public static object? Create(string uri, string source, TextMap map, Diagnostic diagnostic)
	{
		if (diagnostic.SuggestedEdits is not { Count: > 0 } edits ||
			edits.Any(e => e.Span.End > source.Length || !source.AsSpan(e.Span.Start, e.Span.Length).SequenceEqual(e.Before)))
			return null;

		return new
		{
			title = diagnostic.Code == "KRN2603" ? "Добавить префикс f" : "Расставить аргументы по именам параметров",
			kind = "quickfix",
			edit = new
			{
				changes = new Dictionary<string, object>
				{
					[uri] = edits.Select(e => new { range = map.Range(e.Span.Start, e.Span.Length), newText = e.After }).ToArray()
				}
			}
		};
	}
}
