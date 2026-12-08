using System.Text;
using Kern.Compiler.Lexing;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;
using Kern.Core.Text;

namespace Kern.Compiler.Formatting;

/// <summary>Структурные отступы с проверкой токенов, разрывов строк и смежности токенов.</summary>
public static class SourceFormatter
{
	private const string NewLine = "\r\n";

	public static string Format(string source)
	{
		ArgumentNullException.ThrowIfNull(source);
		var comments = new List<TextSpan>();
		var (tokens, diagnostics) = Lexer.Lex(source, comments);
		if (diagnostics.Any(diagnostic => diagnostic.IsError))
			return source;

		var (valid, continuations, macroArguments) = Parser.ParseForFormatting(source, tokens);
		if (!valid)
			return source;

		comments.AddRange(macroArguments);
		string formatted = FormatLines(new SourceText(source), tokens, comments, continuations);
		return TokensEqual(source, tokens, formatted) ? formatted : source;
	}

	public static bool Differs(string source) => !string.Equals(Format(source), source, StringComparison.Ordinal);

	private static string FormatLines(SourceText source, IReadOnlyList<Token> tokens,
		IReadOnlyList<TextSpan> comments, IReadOnlyList<TextSpan> continuations)
	{
		int[] offsets = new int[source.LineCount + 2];
		foreach (TextSpan span in continuations)
		{
			offsets[source.GetLine(span.Start)]++;
			offsets[source.GetLine(span.End - 1) + 1]--;
		}

		var protectedLines = new ProtectedLine[source.LineCount + 1];
		foreach (TextSpan comment in comments)
			Protect(source, protectedLines, comment);
		foreach (Token token in tokens)
			if (token.Kind is TokenKind.StringLiteral or TokenKind.CharLiteral)
				Protect(source, protectedLines, token.Span);

		var builder = new StringBuilder(source.Length);
		int depth = 0;
		int continuation = 0;
		int tokenIndex = 0;
		bool blank = false;
		for (int line = 1; line <= source.LineCount; line++)
		{
			TextSpan span = source.LineSpan(line);
			continuation += offsets[line];
			int initialDepth = depth;
			bool leading = true;
			while (tokenIndex < tokens.Count - 1 && tokens[tokenIndex].Span.Start < span.End)
			{
				int delta = DelimiterDepth(tokens[tokenIndex++].Kind);
				depth += delta;
				if (leading && delta == -1)
					initialDepth--;
				else
					leading = false;
			}

			ProtectedLine protection = protectedLines[line];
			ReadOnlySpan<char> text = source.Text.AsSpan(span.Start, span.Length);
			if (protection.End < span.End)
				text = text[..System.Math.Max(text.TrimEnd().Length, protection.End - span.Start)];
			if (!protection.KeepIndent)
				text = text.TrimStart();
			if (text.IsEmpty && !protection.KeepIndent && !protection.KeepNewLine)
			{
				blank = builder.Length > 0;
				continue;
			}

			if (blank)
				builder.Append(NewLine);
			blank = false;
			if (!protection.KeepIndent)
				builder.Append('\t', System.Math.Max(0, initialDepth + continuation));
			builder.Append(text);
			if (protection.KeepNewLine)
			{
				int nextLine = source.LineSpan(line + 1).Start;
				builder.Append(source.Text.AsSpan(span.End, nextLine - span.End));
			}
			else
				builder.Append(NewLine);
		}
		return builder.ToString();
	}

	private static void Protect(SourceText source, ProtectedLine[] lines, TextSpan span)
	{
		int first = source.GetLine(span.Start);
		int last = source.GetLine(span.End - 1);
		for (int line = first; line <= last; line++)
		{
			ref ProtectedLine protectedLine = ref lines[line];
			protectedLine.End = System.Math.Max(protectedLine.End, span.End);
			protectedLine.KeepIndent |= line > first;
			protectedLine.KeepNewLine |= line < last;
		}
	}

	private static int DelimiterDepth(TokenKind kind) => kind switch
	{
		TokenKind.LeftBrace or TokenKind.LeftBracket or TokenKind.LeftParen => 1,
		TokenKind.RightBrace or TokenKind.RightBracket or TokenKind.RightParen => -1,
		_ => 0,
	};

	private static bool TokensEqual(string before, IReadOnlyList<Token> left, string after)
	{
		var (right, diagnostics) = Lexer.Lex(after);
		if (diagnostics.Any(diagnostic => diagnostic.IsError) || left.Count != right.Count)
			return false;

		for (int index = 0; index < left.Count - 1; index++)
		{
			if (left[index].Kind != right[index].Kind || left[index].Text != right[index].Text)
				return false;
			if (index == 0)
				continue;

			ReadOnlySpan<char> beforeGap = before.AsSpan(left[index - 1].Span.End, left[index].Span.Start - left[index - 1].Span.End);
			ReadOnlySpan<char> afterGap = after.AsSpan(right[index - 1].Span.End, right[index].Span.Start - right[index - 1].Span.End);
			if (beforeGap.IsEmpty != afterGap.IsEmpty ||
				beforeGap.ContainsAny('\r', '\n') != afterGap.ContainsAny('\r', '\n'))
				return false;
		}
		return true;
	}

	private struct ProtectedLine
	{
		public int End;
		public bool KeepIndent;
		public bool KeepNewLine;
	}
}
