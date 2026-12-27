using Kern.Compiler.Lexing;

namespace Kern.Lsp.Features;

/// <summary>
/// Синтаксический запасной поиск объявлений локальных переменных, параметров и полей.
/// Нужен для навигации и hover, когда документ не компилируется и семантического индекса нет.
/// </summary>
internal static class SyntacticSymbols
{
	internal readonly record struct Declaration(int Index, string Detail);

	public static Declaration? Find(IReadOnlyList<Token> tokens, string source, Token use)
	{
		Declaration? before = null;
		Declaration? after = null;
		foreach (Declaration declaration in Enumerate(tokens, source))
		{
			Token name = tokens[declaration.Index];
			if (!string.Equals(name.Text, use.Text, StringComparison.Ordinal))
				continue;
			if (name.Span.Start == use.Span.Start)
				return declaration;
			if (name.Span.Start < use.Span.Start)
			{
				if (before is null || name.Span.Start > tokens[before.Value.Index].Span.Start)
					before = declaration;
			}
			else if (after is null || name.Span.Start < tokens[after.Value.Index].Span.Start)
				after = declaration;
		}
		return before ?? after;
	}

	private static IEnumerable<Declaration> Enumerate(IReadOnlyList<Token> tokens, string source)
	{
		for (int index = 0; index < tokens.Count; index++)
		{
			Token token = tokens[index];
			if (token.Kind == TokenKind.Fun && index + 1 < tokens.Count && tokens[index + 1].Kind == TokenKind.Identifier)
			{
				int functionName = index + 1;
				if (functionName + 2 < tokens.Count && tokens[functionName + 1].Kind == TokenKind.Dot &&
					tokens[functionName + 2].Kind == TokenKind.Identifier)
					functionName += 2;
				yield return new Declaration(functionName, FunctionDetail(tokens, source, functionName));
				continue;
			}
			if (token.Kind is TokenKind.Type or TokenKind.Unit && index + 1 < tokens.Count &&
				tokens[index + 1].Kind == TokenKind.Identifier)
			{
				yield return new Declaration(index + 1, $"{token.Text} {tokens[index + 1].Text}");
				continue;
			}
			if (token.Kind == TokenKind.Var)
			{
				int name = index + 1;
				if (name < tokens.Count && tokens[name].Kind == TokenKind.Operator && tokens[name].Text == "!")
					name++;
				if (name < tokens.Count && tokens[name].Kind == TokenKind.Identifier)
				{
					string? type = InferredType(tokens, name + 1);
					yield return new Declaration(name, type is null ? $"var {tokens[name].Text}" : $"{type} {tokens[name].Text}");
				}
				continue;
			}
			if (token.Kind != TokenKind.Identifier || index > 0 && tokens[index - 1].Kind == TokenKind.Dot)
				continue;
			int next = index + 1;
			if (next < tokens.Count && IsOperator(tokens[next], "<"))
			{
				int depth = 0;
				for (; next < tokens.Count; next++)
				{
					if (IsOperator(tokens[next], "<"))
						depth++;
					else if (IsOperator(tokens[next], ">") || IsOperator(tokens[next], ">>"))
						depth -= IsOperator(tokens[next], ">>") ? 2 : 1;
					else if (tokens[next].Kind is TokenKind.Semicolon or TokenKind.LeftBrace or TokenKind.RightBrace)
						break;
					if (depth <= 0 && next > index + 1)
					{
						next++;
						break;
					}
				}
			}
			while (next < tokens.Count && tokens[next].Kind == TokenKind.Operator && tokens[next].Text is "?" or "!")
				next++;
			if (next >= tokens.Count || tokens[next].Kind != TokenKind.Identifier ||
				!FollowsDeclarationName(tokens, next, source))
				continue;
			string typeText = source[tokens[index].Span.Start..tokens[next - 1].Span.End].Trim();
			yield return new Declaration(next, $"{typeText} {tokens[next].Text}");
		}
		foreach (Declaration parameter in Parameters(tokens, source))
			yield return parameter;
	}

	private static IEnumerable<Declaration> Parameters(IReadOnlyList<Token> tokens, string source)
	{
		for (int index = 0; index < tokens.Count; index++)
		{
			if (tokens[index].Kind != TokenKind.LeftParen || !IsDeclarationParen(tokens, index))
				continue;
			int close = MatchingClose(tokens, index);
			if (close < 0)
				close = tokens.Count;
			int segment = index + 1;
			int depth = 0;
			int angle = 0;
			bool defaults = false;
			for (int position = index + 1; position <= close; position++)
			{
				bool separator = position == close || (depth == 0 && angle == 0 && !defaults &&
					tokens[position].Kind == TokenKind.Comma);
				if (!separator)
				{
					Token token = tokens[position];
					if (token.Kind is TokenKind.LeftParen or TokenKind.LeftBracket or TokenKind.LeftBrace)
						depth++;
					else if (token.Kind is TokenKind.RightParen or TokenKind.RightBracket or TokenKind.RightBrace)
						depth--;
					else if (depth == 0 && !defaults && token.Kind == TokenKind.Equals)
						defaults = true;
					else if (depth == 0 && !defaults && IsOperator(token, "<"))
						angle++;
					else if (depth == 0 && !defaults && (IsOperator(token, ">") || IsOperator(token, ">>")))
						angle -= IsOperator(token, ">>") ? 2 : 1;
					continue;
				}
				Declaration? parameter = Parameter(tokens, source, segment, position);
				if (parameter is not null)
					yield return parameter.Value;
				segment = position + 1;
				depth = 0;
				angle = 0;
				defaults = false;
			}
		}
	}

	private static Declaration? Parameter(IReadOnlyList<Token> tokens, string source, int start, int end)
	{
		int limit = end;
		int depth = 0;
		int angle = 0;
		for (int position = start; position < end; position++)
		{
			Token token = tokens[position];
			if (token.Kind is TokenKind.LeftParen or TokenKind.LeftBracket or TokenKind.LeftBrace)
				depth++;
			else if (token.Kind is TokenKind.RightParen or TokenKind.RightBracket or TokenKind.RightBrace)
				depth--;
			else if (depth == 0 && angle == 0 && token.Kind == TokenKind.Equals)
			{
				limit = position;
				break;
			}
			else if (depth == 0 && IsOperator(token, "<"))
				angle++;
			else if (depth == 0 && (IsOperator(token, ">") || IsOperator(token, ">>")))
				angle -= IsOperator(token, ">>") ? 2 : 1;
		}
		int name = -1;
		depth = 0;
		angle = 0;
		for (int position = start; position < limit; position++)
		{
			Token token = tokens[position];
			if (token.Kind is TokenKind.LeftParen or TokenKind.LeftBracket or TokenKind.LeftBrace)
				depth++;
			else if (token.Kind is TokenKind.RightParen or TokenKind.RightBracket or TokenKind.RightBrace)
				depth--;
			else if (depth == 0 && IsOperator(token, "<"))
				angle++;
			else if (depth == 0 && (IsOperator(token, ">") || IsOperator(token, ">>")))
				angle -= IsOperator(token, ">>") ? 2 : 1;
			else if (depth == 0 && angle == 0 && token.Kind == TokenKind.Identifier)
			{
				if (position > start && tokens[position - 1].Kind == TokenKind.Operator &&
					tokens[position - 1].Text is "->" or ",")
					continue;
				name = position;
			}
		}
		if (name < 0)
			return null;
		string prefix = name > start
			? source[tokens[start].Span.Start..tokens[name - 1].Span.End].Trim().TrimEnd('$').TrimEnd()
			: "";
		string detail = prefix.Length == 0 ? tokens[name].Text : $"{prefix} {tokens[name].Text}";
		return new Declaration(name, detail);
	}

	private static bool IsDeclarationParen(IReadOnlyList<Token> tokens, int index)
	{
		if (index == 0)
			return false;
		Token previous = tokens[index - 1];
		if (previous.Kind is TokenKind.Fun or TokenKind.Ctor)
			return true;
		if (previous.Kind == TokenKind.Identifier && index >= 2 &&
			tokens[index - 2].Kind is TokenKind.Fun or TokenKind.Type or TokenKind.Unit)
			return true;
		if (previous.Kind == TokenKind.Operator && previous.Text is ">" or ">>")
		{
			int depth = 0;
			int position = index - 1;
			for (; position >= 0; position--)
			{
				if (tokens[position].Kind == TokenKind.Operator && tokens[position].Text is ">" or ">>")
					depth += tokens[position].Text == ">>" ? 2 : 1;
				else if (tokens[position].Kind == TokenKind.Operator && tokens[position].Text == "<" && --depth == 0)
					break;
			}
			return position >= 2 && tokens[position - 1].Kind == TokenKind.Identifier &&
				tokens[position - 2].Kind == TokenKind.Fun;
		}
		return false;
	}

	private static int MatchingClose(IReadOnlyList<Token> tokens, int open)
	{
		int depth = 0;
		for (int index = open; index < tokens.Count; index++)
		{
			if (tokens[index].Kind == TokenKind.LeftParen)
				depth++;
			else if (tokens[index].Kind == TokenKind.RightParen && --depth == 0)
				return index;
		}
		return -1;
	}

	private static bool FollowsDeclarationName(IReadOnlyList<Token> tokens, int index, string source)
	{
		if (index + 1 >= tokens.Count)
			return true;
		Token next = tokens[index + 1];
		if (next.Kind is TokenKind.Semicolon or TokenKind.LeftParen or TokenKind.Comma or
			TokenKind.RightParen or TokenKind.RightBrace or TokenKind.In)
			return true;
		if (next.Kind == TokenKind.Equals)
			return true;
		if (next.Kind == TokenKind.Operator && next.Text == "=>")
			return true;
		int end = tokens[index].Span.End;
		for (int position = end; position < next.Span.Start && position < source.Length; position++)
			if (source[position] is '\n' or '\r')
				return true;
		return false;
	}

	private static string FunctionDetail(IReadOnlyList<Token> tokens, string source, int nameIndex)
	{
		int start = tokens[nameIndex].Span.Start;
		int end = source.Length;
		for (int index = nameIndex + 1; index < tokens.Count; index++)
		{
			Token token = tokens[index];
			if (token.Kind == TokenKind.LeftBrace || HasLineBreak(source, tokens[index - 1].Span.End, token.Span.Start))
			{
				end = token.Span.Start;
				break;
			}
		}
		return source[start..System.Math.Min(end, source.Length)].Trim();
	}

	private static bool HasLineBreak(string source, int start, int end)
	{
		for (int index = start; index < end && index < source.Length; index++)
			if (source[index] is '\n' or '\r')
				return true;
		return false;
	}

	private static string? InferredType(IReadOnlyList<Token> tokens, int index)
	{
		if (index >= tokens.Count || tokens[index].Kind != TokenKind.Equals || index + 1 >= tokens.Count)
			return null;
		Token value = tokens[index + 1];
		return value.Kind switch
		{
			TokenKind.IntegerLiteral => "i32",
			TokenKind.NumberLiteral => "f64",
			TokenKind.StringLiteral when value.Text.StartsWith("b\"", StringComparison.Ordinal) => "list<u8>",
			TokenKind.StringLiteral => "str",
			TokenKind.CharLiteral => "char",
			TokenKind.Identifier when value.Text is "true" or "false" => "bool",
			TokenKind.Identifier => value.Text,
			_ => null,
		};
	}

	private static bool IsOperator(Token token, string text) =>
		token.Kind == TokenKind.Operator && token.Text == text;
}
