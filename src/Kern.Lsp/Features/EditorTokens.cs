using Kern.Compiler.Lexing;
using Kern.Core.Diagnostics;

namespace Kern.Lsp.Features;

/// <summary>Токены редактора с отдельными диапазонами выражений интерполяции.</summary>
internal static class EditorTokens
{
	public static IReadOnlyList<Token> Lex(string source)
	{
		var result = new List<Token>();
		Append(source, 0, result, includeEnd: true);
		return result;
	}

	private static void Append(string source, int offset, List<Token> tokens, bool includeEnd = false)
	{
		foreach (var token in Lexer.Lex(source).Tokens)
		{
			if (token.Kind == TokenKind.EndOfFile && !includeEnd)
				break;
			var shifted = new Token(token.Kind, token.Text,
				new TextSpan(offset + token.Span.Start, token.Span.Length));
			if (token.Kind == TokenKind.StringLiteral &&
				StringLiteralText.TryReadHeader(token.Text, out var header, out _) && header.Interpolated)
				AppendString(shifted, header, tokens);
			else
				tokens.Add(shifted);
		}
	}

	private static void AppendString(Token token, StringLiteralHeader header, List<Token> tokens)
	{
		string text = token.Text;
		int literal = 0;
		for (int index = header.ContentStart; index + 1 < header.ContentEnd; index++)
		{
			if (!header.Raw && text[index] == '\\')
			{
				index++;
				continue;
			}
			if (text[index] != '$' || text[index + 1] != '{')
				continue;
			int start = index + 2;
			int end = Lexer.FindInterpolationEnd(text, start);
			if (end < 0 || end >= header.ContentEnd)
				break;

			Chunk(literal, index, TokenKind.StringLiteral);
			Chunk(index, start, TokenKind.Operator);
			string expression = text[start..end];
			int separator = StringLiteralText.FindFormatSeparator(expression);
			int expressionEnd = separator < 0 ? end : start + separator;
			Append(text[start..expressionEnd], token.Span.Start + start, tokens);
			int chunkStart = expressionEnd;
			if (separator >= 0)
			{
				foreach (var name in StringLiteralText.FormatIdentifiers(text[(expressionEnd + 1)..end]))
				{
					int nameStart = expressionEnd + 1 + name.Span.Start;
					Chunk(chunkStart, nameStart, TokenKind.StringLiteral);
					chunkStart = nameStart + name.Span.Length;
					Chunk(nameStart, chunkStart, TokenKind.Identifier);
				}
			}
			Chunk(chunkStart, end, TokenKind.StringLiteral);
			Chunk(end, end + 1, TokenKind.Operator);
			literal = end + 1;
			index = end;
		}
		Chunk(literal, token.Span.Length, TokenKind.StringLiteral);

		void Chunk(int start, int end, TokenKind kind)
		{
			if (end > start)
				tokens.Add(new Token(kind, text[start..end], new TextSpan(token.Span.Start + start, end - start)));
		}
	}
}
