using Kern.Compiler.Lexing;

namespace Kern.Cli.Macros;

internal sealed record MacroSourceEdit(int Start, int Length, string Replacement,
	IReadOnlyList<(int Output, int Input, int Length)> Copies);

internal static partial class MacroEngine
{
	private static IReadOnlyList<(int Output, int Input, int Length)> FindArgumentCopies(MacroCall call, string replacement)
	{
		// Это кандидаты на исходные позиции. LSP заново раскрывает макрос после правки
		// и сверяет привязки, прежде чем вернуть изменения исходного файла.
		var arguments = SplitArguments(call.Arguments);
		var output = Lexer.Lex(replacement).Tokens;
		var copies = new Dictionary<int, (int Input, int Length)?>();
		int argumentStart = call.ArgumentsStart;
		foreach (string argument in arguments)
		{
			ReadOnlySpan<char> fragment = argument.AsSpan().Trim();
			int start = argumentStart + argument.Length - argument.AsSpan().TrimStart().Length;
			argumentStart += argument.Length + 1;
			if (fragment.IsEmpty)
				continue;

			var tokens = Lexer.Lex(fragment.ToString()).Tokens;
			int count = tokens.Count - 1;
			for (int index = 0; count > 0 && index + count < output.Count; index++)
			{
				int offset = output[index].Span.Start - tokens[0].Span.Start;
				if (offset < 0 || !replacement.AsSpan(offset).StartsWith(fragment, StringComparison.Ordinal) ||
					output[index + count - 1].Span.End != offset + tokens[count - 1].Span.End)
					continue;

				for (int tokenIndex = 0; tokenIndex < count; tokenIndex++)
				{
					Token token = tokens[tokenIndex];
					if (token.Kind != TokenKind.Identifier)
						continue;
					int at = offset + token.Span.Start;
					var candidate = (Input: start + token.Span.Start, Length: token.Span.Length);
					if (copies.TryGetValue(at, out var previous) && previous != candidate)
						copies[at] = null;
					else
						copies[at] = candidate;
				}
			}
		}

		return [.. copies.Where(item => item.Value.HasValue)
			.Select(item => (item.Key, item.Value!.Value.Input, item.Value.Value.Length))];
	}
}
