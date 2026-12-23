using Kern.Compiler.Lexing;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;
using Kern.Lsp.Analysis;

namespace Kern.Lsp.Features;

internal static class SignatureHints
{
	public static object? At(string text, int offset, LspIndex? index, ExpressionSemantics semantics, string path)
	{
		if (index is null)
			return null;
		var tokens = Lexer.Lex(text[..offset]).Tokens;
		int open = FindOpenCall(tokens);
		if (open < 1)
			return null;
		int nameIndex = Callee(tokens, open);
		var name = tokens[nameIndex];
		var selected = semantics.CallEndingAt(path, name.Span.End);
		var arguments = Arguments(tokens, open);
		var candidates = FindCandidates(tokens, nameIndex, index, semantics, path, selected)
			.Where(function => !function.IsAccessor).Distinct()
			.OrderByDescending(function => ReferenceEquals(function, selected))
			.ThenByDescending(function => arguments.Where(name => name is not null)
				.All(argument => function.Parameters.Any(parameter => parameter.Name == argument)))
			.ThenByDescending(function => function.Parameters.Count >= arguments.Count ||
				function.Parameters.LastOrDefault()?.IsVararg == true)
			.Take(20).ToArray();
		if (candidates.Length == 0)
			return null;

		var signatures = candidates.Select(function => Format(function, name.Text, arguments)).ToArray();
		return new { signatures, activeSignature = 0, activeParameter = signatures[0].ActiveParameter };
	}

	private static IEnumerable<FunctionSymbol> FindCandidates(IReadOnlyList<Token> tokens, int nameIndex,
		LspIndex index, ExpressionSemantics semantics, string path, FunctionSymbol? selected)
	{
		string name = tokens[nameIndex].Text;
		var scope = semantics.Scope(path);
		if (selected is not null)
		{
			var overloads = selected.IsConstructor ? selected.Owner?.Members.Constructors ?? []
				: index.FindCallables(name).Where(function => function.Owner == selected.Owner &&
					function.IsStatic == selected.IsStatic &&
					Equals(function.ReceiverType, selected.ReceiverType) &&
					Equals(function.NativeSelfType, selected.NativeSelfType) &&
					Equals(function.NativeOwnerType, selected.NativeOwnerType) &&
					function.NativeModuleName == selected.NativeModuleName);
			return overloads.Prepend(selected);
		}

		if (nameIndex < 2 || tokens[nameIndex - 1].Text is not ("." or "?."))
		{
			var constructors = (scope?.FindType(name) ?? index.FindType(name))?.Members.Constructors ?? [];
			var functions = scope is null ? index.FindCallables(name).Where(function => function.Owner is null)
				: scope.GetFunctions(name);
			return constructors.Concat(functions);
		}

		Token receiverToken = tokens[nameIndex - 2];
		var receiver = semantics.TypeEndingAt(path, receiverToken.Span.End);
		if (receiver is NullableType nullable)
			receiver = nullable.Underlying;
		if (receiver is not null)
		{
			var owner = receiver switch { ClassType type => type.Symbol, UnitType type => type.Symbol, _ => null };
			var methods = owner?.Members.GetFunctions(name).Where(function => !function.IsStatic) ?? [];
			var native = index.FindCallables(name).Where(function => function.NativeSelfType is { } self &&
				TypePatternMatcher.TryMatch(self, receiver, out _));
			var extensions = scope?.FindExtensionsFor(receiver)
				.SelectMany(group => group.Functions).Where(function => function.Name == name) ?? [];
			return methods.Concat(native).Concat(extensions);
		}

		string receiverName = receiverToken.Text;
		var statics = (scope?.FindType(receiverName) ?? index.FindType(receiverName))
			?.Members.GetFunctions(name).Where(function => function.IsStatic) ?? [];
		var module = scope?.FindModule(receiverName)?.GetFunctions(name) ?? [];
		return statics.Concat(module).Concat(index.ModuleFunctions(receiverName).Where(function => function.Name == name))
			.Concat(index.FindCallables(name).Where(function => function.NativeOwnerType?.ToString() == receiverName));
	}

	private static int FindOpenCall(IReadOnlyList<Token> tokens)
	{
		var stack = new Stack<int>();
		for (int position = 0; position < tokens.Count; position++)
		{
			if (IsOpen(tokens[position].Kind))
			{
				stack.Push(position);
				continue;
			}
			if (!IsClose(tokens[position].Kind))
				continue;
			int match = stack.FirstOrDefault(candidate => Matches(tokens[candidate].Kind, tokens[position].Kind), -1);
			if (match < 0)
				continue;
			while (stack.Count > 0 && stack.Pop() != match)
			{
			}
		}
		foreach (int position in stack)
			if (tokens[position].Kind == TokenKind.LeftParen && Callee(tokens, position) >= 0)
				return position;
		return -1;
	}

	internal static string Repair(string text, int offset)
	{
		if (offset <= 0 || offset > text.Length)
			return "";
		var (tokens, diagnostics) = Lexer.Lex(text);
		if (InsideToken(tokens, offset))
			return "";
		var prefix = new List<Token>();
		foreach (Token token in tokens)
		{
			if (token.Kind == TokenKind.EndOfFile || token.Span.End > offset)
				break;
			prefix.Add(token);
		}
		if (FindOpenCall(prefix) < 0)
			return "";
		var prefixStack = Unmatched(prefix);
		if (prefixStack.Count == 0 || prefixStack[^1].Kind == TokenKind.LeftBrace)
			return "";
		bool closeString = diagnostics.Any(item => item.Code == "LEX003" && item.Span.End == offset &&
			prefix.Count > 0 && prefix[^1].Kind == TokenKind.StringLiteral);
		string value = Value(prefix, tokens, text, offset) + (closeString ? "\"" : "");
		return value + Closers(tokens, offset);
	}

	internal static string RepairCompletion(string text, int offset, string member)
	{
		string marked = text.Insert(offset, member);
		var (tokens, _) = Lexer.Lex(marked);
		return member + Closers(tokens, offset);
	}

	private static bool InsideToken(IReadOnlyList<Token> tokens, int offset)
	{
		foreach (Token token in tokens)
		{
			if (token.Kind == TokenKind.EndOfFile)
				break;
			if (token.Span.Start < offset && offset < token.Span.End)
				return true;
		}
		return false;
	}

	private static string Value(IReadOnlyList<Token> prefix, IReadOnlyList<Token> tokens, string text, int offset)
	{
		Token last = prefix[^1];
		bool expects = last.Kind switch
		{
			TokenKind.Comma or TokenKind.Colon or TokenKind.Dot or TokenKind.LeadingDot or TokenKind.Equals => true,
			TokenKind.Operator => last.Text is not ("?" or "!"),
			TokenKind.Await or TokenKind.Yield => true,
			TokenKind.LeftParen => !IsCallParen(prefix),
			_ => false,
		};
		if (!expects)
			return "";
		foreach (Token next in tokens)
		{
			if (next.Kind == TokenKind.EndOfFile || next.Span.Start < offset)
				continue;
			if (CanStartExpression(next) && NoLineBreak(text, offset, next.Span.Start))
				return "";
			break;
		}
		return last.Kind == TokenKind.Comma && PreviousArgumentNamed(prefix) ? "arg: nil" : "nil";
	}

	private static bool PreviousArgumentNamed(IReadOnlyList<Token> prefix)
	{
		int depth = 0;
		int boundary = -1;
		for (int index = prefix.Count - 2; index >= 0; index--)
		{
			Token token = prefix[index];
			if (IsClose(token.Kind))
				depth++;
			else if (IsOpen(token.Kind))
			{
				if (depth > 0)
					depth--;
				else
				{
					boundary = index;
					break;
				}
			}
			else if (depth == 0 && token.Kind == TokenKind.Comma)
			{
				boundary = index;
				break;
			}
		}
		int start = boundary + 1;
		return start + 1 < prefix.Count - 1 && prefix[start].Kind == TokenKind.Identifier &&
			prefix[start + 1].Kind == TokenKind.Colon;
	}

	private static bool IsCallParen(IReadOnlyList<Token> prefix)
	{
		if (prefix.Count < 2)
			return false;
		Token previous = prefix[^2];
		return previous.Kind is TokenKind.Identifier or TokenKind.RightParen or TokenKind.RightBracket or
			TokenKind.StringLiteral or TokenKind.IntegerLiteral or TokenKind.NumberLiteral or TokenKind.CharLiteral ||
			previous.Kind == TokenKind.Operator && previous.Text is ">" or ">>";
	}

	private static bool CanStartExpression(Token token) => token.Kind is TokenKind.Identifier or
		TokenKind.IntegerLiteral or TokenKind.NumberLiteral or TokenKind.StringLiteral or TokenKind.CharLiteral or
		TokenKind.LeftParen or TokenKind.LeftBracket or TokenKind.LeftBrace or TokenKind.Fun or TokenKind.Match or
		TokenKind.Loop or TokenKind.Await or TokenKind.Async or TokenKind.Dollar ||
		token.Kind == TokenKind.Operator && token.Text is "+" or "-" or "!" or "~" or "&" or "*";

	private static bool NoLineBreak(string text, int start, int end)
	{
		for (int index = start; index < end && index < text.Length; index++)
			if (text[index] is '\n' or '\r')
				return false;
		return true;
	}

	private static List<Token> Unmatched(IReadOnlyList<Token> tokens)
	{
		var stack = new List<Token>();
		foreach (Token token in tokens)
		{
			if (IsOpen(token.Kind))
			{
				stack.Add(token);
				continue;
			}
			if (!IsClose(token.Kind))
				continue;
			int match = MatchFromEnd(stack, token.Kind);
			if (match >= 0)
				stack.RemoveRange(match, stack.Count - match);
		}
		return stack;
	}

	private static string Closers(IReadOnlyList<Token> tokens, int offset)
	{
		var stack = new List<Token>();
		var needed = new List<Token>();
		foreach (Token token in tokens)
		{
			if (token.Kind == TokenKind.EndOfFile)
				break;
			if (IsOpen(token.Kind))
			{
				stack.Add(token);
				continue;
			}
			if (!IsClose(token.Kind))
				continue;
			int match = MatchFromEnd(stack, token.Kind);
			if (match < 0)
				continue;
			for (int index = stack.Count - 1; index > match; index--)
				if (stack[index].Span.Start < offset)
					needed.Add(stack[index]);
			stack.RemoveRange(match, stack.Count - match);
		}
		for (int index = stack.Count - 1; index >= 0; index--)
			if (stack[index].Span.Start < offset)
				needed.Add(stack[index]);
		var builder = new System.Text.StringBuilder();
		foreach (Token open in needed.DistinctBy(token => token.Span.Start).OrderByDescending(token => token.Span.Start))
			builder.Append(open.Kind switch
			{
				TokenKind.LeftParen => ')',
				TokenKind.LeftBracket => ']',
				_ => '}',
			});
		return builder.ToString();
	}

	private static int MatchFromEnd(IReadOnlyList<Token> stack, TokenKind close)
	{
		for (int index = stack.Count - 1; index >= 0; index--)
			if (Matches(stack[index].Kind, close))
				return index;
		return -1;
	}

	private static bool IsOpen(TokenKind kind) => kind is TokenKind.LeftParen or TokenKind.LeftBracket or TokenKind.LeftBrace;

	private static bool IsClose(TokenKind kind) => kind is TokenKind.RightParen or TokenKind.RightBracket or TokenKind.RightBrace;

	private static bool Matches(TokenKind open, TokenKind close) => (open, close) is
		(TokenKind.LeftParen, TokenKind.RightParen) or (TokenKind.LeftBracket, TokenKind.RightBracket) or
		(TokenKind.LeftBrace, TokenKind.RightBrace);

	private static int Callee(IReadOnlyList<Token> tokens, int open)
	{
		int name = open - 1;
		if (name >= 0 && tokens[name].Text is ">" or ">>")
		{
			int depth = 0;
			for (; name >= 0; name--)
			{
				if (tokens[name].Text is ">") depth++;
				else if (tokens[name].Text is ">>") depth += 2;
				else if (tokens[name].Text is "<" && --depth == 0)
				{
					name--;
					break;
				}
			}
		}
		return name >= 0 && tokens[name].Kind == TokenKind.Identifier &&
			(name == 0 || tokens[name - 1].Kind != TokenKind.Fun) ? name : -1;
	}

	private static IReadOnlyList<string?> Arguments(IReadOnlyList<Token> tokens, int open)
	{
		var arguments = new List<string?>();
		int depth = 0;
		int start = open + 1;
		for (int i = start; i < tokens.Count; i++)
		{
			if (tokens[i].Text == "<" && i > 0 && tokens[i - 1].Kind == TokenKind.Identifier &&
				GenericCallEnd(tokens, i) is int end && end >= 0)
			{
				i = end;
				continue;
			}
			switch (tokens[i].Kind)
			{
				case TokenKind.LeftParen or TokenKind.LeftBracket or TokenKind.LeftBrace: depth++; break;
				case TokenKind.RightParen or TokenKind.RightBracket or TokenKind.RightBrace: depth--; break;
				case TokenKind.Comma when depth == 0:
					arguments.Add(ArgumentName(start, i));
					start = i + 1;
					break;
			}
		}
		arguments.Add(ArgumentName(start, tokens.Count - 1));
		return arguments;

		string? ArgumentName(int from, int to) =>
			from + 1 < to && tokens[from].Kind == TokenKind.Identifier && tokens[from + 1].Kind == TokenKind.Colon
				? tokens[from].Text : null;
	}

	private static int GenericCallEnd(IReadOnlyList<Token> tokens, int start)
	{
		int depth = 1;
		for (int i = start + 1; i < tokens.Count - 1; i++)
		{
			if (tokens[i].Text == "<") depth++;
			else if (tokens[i].Text == ">") depth--;
			else if (tokens[i].Text == ">>") depth -= 2;
			if (depth <= 0)
				return depth == 0 && tokens[i + 1].Kind == TokenKind.LeftParen ? i : -1;
			if (tokens[i].Kind is TokenKind.Semicolon or TokenKind.LeftBrace or TokenKind.RightBrace)
				break;
		}
		return -1;
	}

	private static string[] ParameterNames(FunctionSymbol function) => [.. function.Parameters.Select(parameter => parameter.Name)];

	private static Signature Format(FunctionSymbol function, string name, IReadOnlyList<string?> arguments)
	{
		string[] labels = [.. function.Parameters.Select(CallableDisplay.Parameter)];
		int positional = arguments.Count - 1;
		int named = Array.IndexOf(ParameterNames(function), arguments[^1] ?? "");
		int? active = labels.Length == 0 ? null : named >= 0 ? named : System.Math.Min(positional, labels.Length - 1);
		return new Signature(CallableDisplay.Signature(function, name, parameters: labels),
			[.. labels.Select(label => new Parameter(label))], active);
	}

	private sealed record Signature(
		[property: System.Text.Json.Serialization.JsonPropertyName("label")] string Label,
		[property: System.Text.Json.Serialization.JsonPropertyName("parameters")] Parameter[] Parameters,
		[property: System.Text.Json.Serialization.JsonPropertyName("activeParameter")] int? ActiveParameter);

	private sealed record Parameter([property: System.Text.Json.Serialization.JsonPropertyName("label")] string Label);
}
