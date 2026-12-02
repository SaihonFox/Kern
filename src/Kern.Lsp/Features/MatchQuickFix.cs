using Kern.Compiler.Lexing;
using Kern.Core.Diagnostics;
using Kern.Lsp.Protocol;

namespace Kern.Lsp.Features;

internal static class MatchQuickFix
{
	public static object? Create(string uri, string source, TextMap map, Diagnostic diagnostic)
	{
		if (diagnostic.SuggestedPatterns is not { Count: > 0 } missing ||
			diagnostic.Span.End > source.Length)
			return null;

		int close = diagnostic.Span.End - 1;
		if (close < 0 || source[close] != '}')
			return null;

		int lineStart = source.LastIndexOf('\n', close) + 1;
		string prefix = source[lineStart..close];
		bool separateLine = prefix.All(character => character is ' ' or '\t');
		int matchStart = source.LastIndexOf('\n', diagnostic.Span.Start) + 1;
		string indentation = separateLine ? prefix : new string(
			source[matchStart..diagnostic.Span.Start].TakeWhile(character => character is ' ' or '\t').ToArray());
		string newline = source.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
		string[] patterns = [.. missing.Select(Pattern)];
		if (patterns.Contains("_", StringComparer.Ordinal))
			patterns = ["_"];

		string arms = string.Concat(patterns.Select(pattern =>
			$"{indentation}\t{pattern} => panic(\"Обработайте этот вариант\"){newline}"));
		int insertAt = separateLine ? lineStart : close;
		string newText = separateLine ? arms : newline + arms + indentation;
		return new
		{
			title = "Добавить недостающие ветви match",
			kind = "quickfix",
			edit = new
			{
				changes = new Dictionary<string, object>
				{
					[uri] = new[] { new { range = map.Range(insertAt, 0), newText } },
				},
			},
		};
	}

	private static string Pattern(string name)
	{
		if (name is "nil" or "true" or "false" or "_")
			return name;
		var (tokens, diagnostics) = Lexer.Lex(name);
		if (diagnostics.Count != 0 || tokens[0].Kind != TokenKind.Identifier)
			return "_";
		return tokens.Count == 2 ? name + " _" : name;
	}
}
