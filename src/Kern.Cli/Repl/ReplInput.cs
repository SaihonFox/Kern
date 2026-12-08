using Kern.Compiler.Lexing;
using Kern.Compiler.Syntax;

namespace Kern.Cli.Repl;

internal static class ReplInput
{
	public static bool NeedsMore(string source)
	{
		var (tokens, diagnostics) = Lexer.Lex(source);
		if (diagnostics.Any(diagnostic => diagnostic.Code is "LEX002" or "LEX003"))
			return true;
		if (diagnostics.Any(diagnostic => diagnostic.IsError) || tokens.Count < 2)
			return false;

		var closes = new Stack<TokenKind>();
		foreach (Token token in tokens)
		{
			switch (token.Kind)
			{
				case TokenKind.LeftParen: closes.Push(TokenKind.RightParen); break;
				case TokenKind.LeftBracket: closes.Push(TokenKind.RightBracket); break;
				case TokenKind.LeftBrace: closes.Push(TokenKind.RightBrace); break;
				case TokenKind.RightParen or TokenKind.RightBracket or TokenKind.RightBrace:
					if (!closes.TryPop(out TokenKind expected) || expected != token.Kind)
						return false;
					break;
			}
		}
		if (closes.Count > 0)
			return true;

		var parsed = Parser.Parse(source);
		if (tokens[0].Kind == TokenKind.Hash && parsed.Tree.Declarations.Count == 0 &&
			parsed.Tree.Project is null && parsed.Diagnostics.All(diagnostic => !diagnostic.IsError))
			return true;

		var topErrors = parsed.Diagnostics.Where(diagnostic => diagnostic.IsError).ToArray();
		if (parsed.Tree.Declarations.Count > 0 && topErrors.All(error => error.Span.Start >= source.Length))
			return topErrors.Length > 0;
		if (topErrors.Length > 0 && topErrors.All(error => error.Span.Start >= source.Length))
			return true;

		const string prefix = "fun __repl() {\n";
		var statement = Parser.Parse(prefix + source + "\n}");
		var errors = statement.Diagnostics.Where(diagnostic => diagnostic.IsError).ToArray();
		return errors.Length > 0 && errors.All(error => error.Span.Start >= prefix.Length + source.Length);
	}
}
