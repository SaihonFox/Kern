using Kern.Compiler.Lexing;
using Kern.Compiler.Semantics.Attributes;
using Kern.Lsp.Analysis;
using Kern.Lsp.Protocol;

namespace Kern.Lsp.Features;

/// <summary>Подсветка Kern в формате последовательности относительных UTF-16 позиций LSP.</summary>
internal static class SemanticTokens
{
	public static readonly string[] Types = ["keyword", "type", "function", "method", "property", "variable", "number", "string", "operator", "decorator"];

	public static object Full(string source, LspIndex? index)
	{
		var map = new TextMap(source);
		var data = new List<int>();
		var tokens = EditorTokens.Lex(source);
		int previousLine = 0, previousColumn = 0;
		for (int i = 0; i < tokens.Count; i++)
		{
			Token token = tokens[i];
			int kind = AttributeCatalog.IsKnown(token.Text) && AttributeHints.AtName(tokens, i)
				? 9
				: Classify(token, i > 0 ? tokens[i - 1].Kind : TokenKind.EndOfFile,
					i + 1 < tokens.Count ? tokens[i + 1].Kind : TokenKind.EndOfFile, index);
			if (kind < 0)
				continue;
			int end = token.Span.Start + token.Span.Length;
			int start = token.Span.Start;
			while (start < end)
			{
				int stop = start;
				while (stop < end && source[stop] is not ('\r' or '\n'))
					stop++;
				if (stop > start)
				{
					var (line, column) = map.Position(start);
					data.AddRange([line - previousLine, line == previousLine ? column - previousColumn : column,
						stop - start, kind, 0]);
					previousLine = line;
					previousColumn = column;
				}
				start = stop + 1;
			}
		}
		return new { data };
	}

	private static int Classify(Token token, TokenKind previous, TokenKind next, LspIndex? index) =>
		token.Kind switch
		{
			TokenKind.Identifier when previous is TokenKind.Dot or TokenKind.LeadingDot => next == TokenKind.LeftParen ? 3 : 4,
			TokenKind.Identifier when previous is TokenKind.Type or TokenKind.Unit => 1,
			TokenKind.Identifier when previous == TokenKind.Fun => 2,
			TokenKind.Identifier when token.Text is "nil" or "true" or "false" => 0,
			TokenKind.Identifier when index?.FindType(token.Text) is not null => 1,
			TokenKind.Identifier when next == TokenKind.LeftParen => 2,
			TokenKind.Identifier => 5,
			TokenKind.IntegerLiteral or TokenKind.NumberLiteral => 6,
			TokenKind.StringLiteral or TokenKind.CharLiteral => 7,
			TokenKind.Operator or TokenKind.Equals => 8,
			>= TokenKind.Fun and <= TokenKind.Project => 0,
			_ => -1,
		};
}
