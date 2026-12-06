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
		foreach (int position in OpenDelimiters(tokens))
			if (tokens[position].Kind == TokenKind.LeftParen && Callee(tokens, position) >= 0)
				return position;
		return -1;
	}

	internal static string Repair(string text, int offset)
	{
		var before = text.AsSpan(0, offset).TrimEnd();
		if (before.IsEmpty)
			return "";
		var tokens = Lexer.Lex(text[..offset]).Tokens;
		if (FindOpenCall(tokens) < 0)
			return "";
		var after = text.AsSpan(offset).TrimStart();
		string value = before[^1] is ',' or ':' ? "nil" : "";
		if (!after.IsEmpty && after[0] is not ('}' or ';'))
			return after[0] == ')' ? value : "";
		var closers = OpenDelimiters(tokens).TakeWhile(position => tokens[position].Kind != TokenKind.LeftBrace)
			.Select(position => tokens[position].Kind == TokenKind.LeftParen ? ')' : ']');
		return value + string.Concat(closers);
	}

	private static Stack<int> OpenDelimiters(IReadOnlyList<Token> tokens)
	{
		var delimiters = new Stack<int>();
		for (int i = 0; i < tokens.Count; i++)
		{
			switch (tokens[i].Kind)
			{
				case TokenKind.LeftParen or TokenKind.LeftBracket or TokenKind.LeftBrace:
					delimiters.Push(i);
					break;
				case TokenKind.RightParen or TokenKind.RightBracket or TokenKind.RightBrace when delimiters.Count > 0:
					if (Matches(tokens[delimiters.Peek()].Kind, tokens[i].Kind))
						delimiters.Pop();
					break;
			}
		}
		return delimiters;
	}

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
		string[] labels = [.. function.Parameters.Select(parameter =>
			$"{(parameter.IsVararg ? "..." : "")}{parameter.Type} {parameter.Name}")];
		int positional = arguments.Count - 1;
		int named = Array.IndexOf(ParameterNames(function), arguments[^1] ?? "");
		int? active = labels.Length == 0 ? null : named >= 0 ? named : System.Math.Min(positional, labels.Length - 1);
		string generics = function.GenericArity == 0 ? "" : $"<{string.Join(", ", function.GenericParameters.Select(p => p.Name))}>";
		string result = function.ReturnType is { } type && type != PrimitiveType.Void ? $" -> {type}" : "";
		return new Signature($"{name}{generics}({string.Join(", ", labels)}){result}",
			[.. labels.Select(label => new Parameter(label))], active);
	}

	private sealed record Signature(
		[property: System.Text.Json.Serialization.JsonPropertyName("label")] string Label,
		[property: System.Text.Json.Serialization.JsonPropertyName("parameters")] Parameter[] Parameters,
		[property: System.Text.Json.Serialization.JsonPropertyName("activeParameter")] int? ActiveParameter);

	private sealed record Parameter([property: System.Text.Json.Serialization.JsonPropertyName("label")] string Label);
}
