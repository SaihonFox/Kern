using Kern.Compiler.Lexing;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Syntax;

public sealed partial class Parser
{
	private bool IsMemberAccess => Current.Kind is TokenKind.Dot or TokenKind.LeadingDot ||
		Current is { Kind: TokenKind.Operator, Text: "?." };

	private ExpressionNode ParseExpression(int minimumPrecedence = 0)
	{
		var left = ParsePrimary();
		int? chain = null;
		while (true)
		{
			if (HasNewlineBeforeCurrent() && !IsMemberAccess)
				break;
			if (_formatContinuations is not null && chain is null && IsMemberAccess && HasNewlineBeforeCurrent())
				chain = Current.Span.Start;
			if (TryParsePostfix(ref left))
				continue;
			if (minimumPrecedence <= 8 && Current.Kind == TokenKind.Operator && (Current.Text == ".." || Current.Text == "..="))
			{
				var rangeToken = Advance();
				// Открытый конец `xs[1..]`: за `..` сразу идёт закрывающая скобка/запятая.
				ExpressionNode? end = IsRangeEndMissing() ? null : ParseExpression(8);
				ExpressionNode? step = null;
				if (Current.Kind == TokenKind.Colon)
				{
					Advance();
					step = ParseExpression(8);
				}
				var rangeEnd = step?.Span.End ?? end?.Span.End ?? rangeToken.Span.End;
				left = new RangeExpression(left, end, rangeToken.Text == "..=", step,
					new TextSpan(left.Span.Start, rangeEnd - left.Span.Start));
				continue;
			}
			// `x:{ a = 1 }` (spec round 27): `:` и `{` идут сразу после выражения.
			if (!_suppressWith &&
				Current.Kind == TokenKind.Colon &&
				_position + 1 < _tokens.Count &&
				_tokens[_position + 1].Kind == TokenKind.LeftBrace)
			{
				left = ParseWith(left);
				continue;
			}
			if (!TryGetPrecedence(Current, out var precedence) || precedence < minimumPrecedence)
				break;
			var operatorToken = Advance();
			if (operatorToken.Text is "is" or "!is")
			{
				// `is` принимает те же паттерны, что и ветвь match, включая or-паттерны.
				var pattern = ParseOrPattern();
				left = new IsPatternExpression(
					left,
					pattern,
					operatorToken.Text == "!is",
					new TextSpan(left.Span.Start, pattern.Span.End - left.Span.Start));
				continue;
			}
			var right = operatorToken.Text == "?:" && Current.Kind == TokenKind.Ret
				? ParseReturnExpression()
				: ParseContinuedExpression(precedence + (operatorToken.Text == "**" ? 0 : 1));
			if (IsComparisonOperator(operatorToken.Text))
				left = MakeComparison(operatorToken.Text, left, right);
			else
				left = new BinaryExpression(left, operatorToken.Text, right,
					new TextSpan(left.Span.Start, right.Span.End - left.Span.Start));
		}
		if (chain is int position && left.Span.End > position)
			_formatContinuations!.Add(new TextSpan(position, left.Span.End - position));
		return left;
	}

	/// <summary>
	/// Постфиксные операции без бинарных операторов: generic-вызов, не-nil `!`, вызов,
	/// индекс и доступ к члену. Нужны и основному циклу, и операнду унарного оператора:
	/// <c>!is_letter(c)</c> — это <c>!(is_letter(c))</c>, а не вызов результата `!`.
	/// </summary>
	private bool TryParsePostfix(ref ExpressionNode left)
	{
		if (HasNewlineBeforeCurrent() && !IsMemberAccess)
			return false;

		if (Current.Kind == TokenKind.Operator && Current.Text == "<" && TryParseGenericCall(left, out var genericCall))
		{
			left = genericCall;
			return true;
		}
		if (Current.Kind == TokenKind.Operator && Current.Text == "!")
		{
			if (_position + 1 < _tokens.Count && _tokens[_position + 1].Kind == TokenKind.LeftParen)
			{
				Token macroBang = Advance();
				int argumentsStart = Current.Span.Start;
				bool adjacent = left.Span.End == macroBang.Span.Start && macroBang.Span.End == argumentsStart;
				var macroCall = ParseCall(left);
				if (adjacent && _formatMacroArguments is not null && macroCall.Span.End > argumentsStart)
					_formatMacroArguments.Add(new TextSpan(argumentsStart, macroCall.Span.End - argumentsStart));
				left = macroCall is CallExpression call ? call with { IsMacroInvocation = true } : macroCall;
				return true;
			}

			// Постфиксный `!`: утверждение «не nil» (spec §3/§4).
			var bang = Advance();
			left = new NonNullExpression(left, new TextSpan(left.Span.Start, bang.Span.End - left.Span.Start));
			return true;
		}
		if (Current.Kind == TokenKind.LeftParen)
		{
			left = ParseCall(left);
			return true;
		}
		if (Current.Text == "?" && _position + 1 < _tokens.Count &&
			_tokens[_position + 1].Kind == TokenKind.LeftBracket &&
			Current.Span.End == _tokens[_position + 1].Span.Start)
		{
			Advance();
			left = ParseIndex(left) with { Safe = true };
			return true;
		}
		if (Current.Kind == TokenKind.LeftBracket)
		{
			left = ParseIndex(left);
			return true;
		}
		if (IsMemberAccess)
		{
			var conditional = Current.Text == "?.";
			Advance();
			var member = ConsumeMemberName("Ожидалось имя члена после точки");
			left = new MemberAccessExpression(left, member.Text, conditional,
				new TextSpan(left.Span.Start, member.Span.End - left.Span.Start));
			return true;
		}
		if (Current.Kind == TokenKind.Operator && Current.Text is ":>" or ":?>")
		{
			bool safe = Advance().Text == ":?>";
			var target = ParseTypeSyntax();
			left = new CastExpression(left, target,
				new TextSpan(left.Span.Start, target.Span.End - left.Span.Start)) { Safe = safe };
			return true;
		}
		return false;
	}

	private static bool IsComparisonOperator(string symbol) => symbol is "<" or ">" or "<=" or ">=";

	/// <summary>
	/// Собрать сравнение или продолжить цепочку (spec §3): <c>a &lt; b &lt; c</c>
	/// хранится одним узлом, чтобы binder и codegen вычислили <c>b</c> один раз.
	/// Скобки разрывают цепочку: <c>(a &lt; b) &lt; c</c> остаётся обычным сравнением.
	/// </summary>
	private ExpressionNode MakeComparison(string symbol, ExpressionNode left, ExpressionNode right)
	{
		var span = new TextSpan(left.Span.Start, right.Span.End - left.Span.Start);
		if (left is ComparisonChainExpression chain)
			return new ComparisonChainExpression(
				[.. chain.Operands, right],
				[.. chain.Operators, symbol],
				span);
		if (left is BinaryExpression { Operator: "<" or ">" or "<=" or ">=" } binary)
			return new ComparisonChainExpression(
				[binary.Left, binary.Right, right],
				[binary.Operator, symbol],
				span);
		return new BinaryExpression(left, symbol, right, span);
	}

	private UnaryExpression ParseReturnExpression()
	{
		var start = Advance().Span.Start;
		var value = ParseExpression();
		return new UnaryExpression("ret", value, new TextSpan(start, value.Span.End - start));
	}

	private LambdaExpression ParseLambdaExpression(bool isAsync = false)
	{
		var start = Consume(TokenKind.Fun, "Ожидалось ключевое слово fun").Span.Start;
		var parameters = ParseParameters();
		TypeSyntax? returnType = null;
		if (Current.Kind == TokenKind.Operator && Current.Text == "->")
		{
			Advance();
			returnType = ParseTypeSyntax();
		}
		bool expressionBody = Current.Kind != TokenKind.LeftBrace;
		BlockStatement body;
		// yield внутри лямбды не делает генератором объемлющую функцию: у лямбды
		// собственный счётчик, а binder сообщит, что yield вне генератора запрещён.
		_yieldScopes.Push(0);
		try
		{
			body = ParseFunctionBody();
		}
		finally
		{
			_yieldScopes.Pop();
		}

		return new LambdaExpression(parameters, returnType, body, new TextSpan(start, body.Span.End - start))
		{
			HasExpressionBody = expressionBody,
			IsAsync = isAsync
		};
	}

	/// <summary>
	/// Скобки: группировка, кортеж или именованный кортеж. Внутри скобок <c>:</c> уже не
	/// может быть элементом словаря, поэтому with-выражение разрешено снова:
	/// <c>[(p:{ x = 1 })]</c>. Подавление действует только на верхнем уровне элемента коллекции.
	/// </summary>
	private ExpressionNode ParseParenthesizedOrTuple(Token token)
	{
		bool suppressed = _suppressWith;
		_suppressWith = false;
		try
		{
			Advance();
			if (Current.Kind == TokenKind.Identifier && _position + 1 < _tokens.Count &&
				_tokens[_position + 1].Kind == TokenKind.Equals)
				return ParseNamedTupleLiteral(token);
			var tupleItems = new List<ExpressionNode>();
			var firstItem = ParseExpression();
			tupleItems.Add(firstItem);
			if (Match(TokenKind.Comma))
			{
				while (!AtEnd && Current.Kind != TokenKind.RightParen)
				{
					tupleItems.Add(ParseExpression());
					if (!Match(TokenKind.Comma)) break;
				}
				var tupleClose = Consume(TokenKind.RightParen, "Ожидалась закрывающая скобка кортежа");
				return new TupleExpression(tupleItems, new TextSpan(token.Span.Start, tupleClose.Span.End - token.Span.Start));
			}
			var close = Consume(TokenKind.RightParen, "Ожидалась закрывающая скобка");
			return new ParenthesizedExpression(firstItem,
				new TextSpan(token.Span.Start, close.Span.End - token.Span.Start));
		}
		finally
		{
			_suppressWith = suppressed;
		}
	}

	private ExpressionNode ParseCollectionElement()
	{
		bool previous = _suppressWith;
		_suppressWith = true;
		try
		{
			return ParseExpression();
		}
		finally
		{
			_suppressWith = previous;
		}
	}

	private IndexExpression ParseIndex(ExpressionNode target)
	{
		Advance();
		var arguments = new List<ExpressionNode>();
		while (!AtEnd && Current.Kind != TokenKind.RightBracket)
		{
			if (Current.Kind == TokenKind.Colon && _position + 1 < _tokens.Count && _tokens[_position + 1].Kind == TokenKind.Colon)
			{
				int start = Advance().Span.Start;
				Advance();
				var step = ParseExpression();
				arguments.Add(new RangeExpression(null, null, false, step, new TextSpan(start, step.Span.End - start)));
			}
			else
				arguments.Add(ParseExpression());
			if (!Match(TokenKind.Comma))
				break;
		}
		var close = Consume(TokenKind.RightBracket, "Ожидалась закрывающая квадратная скобка");
		return new IndexExpression(target, arguments, new TextSpan(target.Span.Start, close.Span.End - target.Span.Start));
	}

	/// <summary>
	/// Срез с открытым началом <c>xs[..b]</c>/<c>xs[..=b]</c>/<c>xs[..]</c> (spec §3):
	/// диапазон начинается прямо с <c>..</c>.
	/// </summary>
	private RangeExpression ParseOpenStartRange()
	{
		var rangeToken = Advance();
		ExpressionNode? end = IsRangeEndMissing() ? null : ParseExpression(8);
		ExpressionNode? step = null;
		if (Current.Kind == TokenKind.Colon)
		{
			Advance();
			step = ParseExpression(8);
		}

		var rangeEnd = step?.Span.End ?? end?.Span.End ?? rangeToken.Span.End;
		return new RangeExpression(null, end, rangeToken.Text == "..=", step,
			new TextSpan(rangeToken.Span.Start, rangeEnd - rangeToken.Span.Start));
	}

	/// <summary>Стоит ли после <c>..</c> закрывающая скобка/запятая/двоеточие (открытый конец).</summary>
	private bool IsRangeEndMissing() => AtEnd || HasNewlineBeforeCurrent() || Current.Text is "=>" or "&&" or "||" or "if" ||
		Current.Kind is TokenKind.LeftBrace or TokenKind.RightBracket or TokenKind.RightParen
		or TokenKind.RightBrace or TokenKind.Comma or TokenKind.Colon or TokenKind.Semicolon;

	private WithExpression ParseWith(ExpressionNode target)
	{
		Advance(); // ':'
		Advance(); // '{'
		var assignments = new List<WithAssignmentNode>();
		while (!AtEnd && Current.Kind != TokenKind.RightBrace)
		{
			var name = Consume(TokenKind.Identifier, "Ожидалось имя поля в with-выражении");
			Consume(TokenKind.Equals, "Ожидался '=' после имени поля");
			var value = ParseExpression();
			assignments.Add(new WithAssignmentNode(
				name.Text,
				value,
				new TextSpan(name.Span.Start, value.Span.End - name.Span.Start)));
			if (!Match(TokenKind.Comma))
				break;
		}
		var close = Consume(TokenKind.RightBrace, "Ожидалась закрывающая фигурная скобка");
		return new WithExpression(
			target,
			assignments,
			new TextSpan(target.Span.Start, close.Span.End - target.Span.Start));
	}

	private bool TryParseGenericCall(ExpressionNode target, out ExpressionNode genericCall)
	{
		genericCall = null!;
		var startPosition = _position;
		var diagnosticCount = _diagnostics.Count;
		var typeArguments = new List<TypeSyntax>();
		Advance();
		while (!AtEnd && !IsOperator(">"))
		{
			typeArguments.Add(ParseTypeSyntax());
			if (!Match(TokenKind.Comma))
				break;
			if (IsOperator(">"))
			{
				Report("PAR003", "Ожидался аргумент типа после запятой");
				break;
			}
		}
		if (typeArguments.Count == 0 || !IsOperator(">"))
		{
			// Это не вызов с generic-аргументами (например, сравнение `a < b`): откатываем разбор.
			_position = startPosition;
			DiscardDiagnosticsSince(diagnosticCount);
			return false;
		}
		Advance();
		if (Current.Kind != TokenKind.LeftParen || HasNewlineBeforeCurrent())
		{
			_position = startPosition;
			DiscardDiagnosticsSince(diagnosticCount);
			return false;
		}
		var call = ParseCall(target);
		genericCall = call is StructuredCallExpression structured
			? structured with { TypeArguments = typeArguments }
			: new GenericCallExpression(target, typeArguments,
				((CallExpression)call).Arguments,
				new TextSpan(target.Span.Start, call.Span.End - target.Span.Start));
		return true;
	}

	private ExpressionNode ParseCall(ExpressionNode target)
	{
		Advance();
		var arguments = new List<CallArgumentNode>();
		var hasNamedArguments = false;
		while (!AtEnd && Current.Kind != TokenKind.RightParen)
		{
			var before = _position;
			string? name = null;
			Token? nameToken = null;
			var argumentStart = Current.Span.Start;
			if (Current.Kind == TokenKind.Identifier && _position + 1 < _tokens.Count && _tokens[_position + 1].Kind == TokenKind.Colon)
			{
				nameToken = Advance();
				name = nameToken.Value.Text;
				Advance();
				hasNamedArguments = true;
			}
			if (hasNamedArguments && name is null)
				Report("PAR009", "Позиционный аргумент не может следовать за именованным");
			// `&x` / `*x` — маркеры in/ref-аргумента (spec §6). Разбираются только здесь,
			// чтобы не путать с битовым `&` и умножением `*`.
			var markerStart = Current.Span.Start;
			bool? mutableMarker = null;
			ExpressionNode value;
			// `f(host:, port:)` — сокращение `host: host` (spec §6). Значение — обычное
			// неквалифицированное имя в точке вызова, поэтому диагностика неразрешённого
			// имени указывает на сам шорткат `host:`.
			if (nameToken is { } shorthand && Current.Kind is TokenKind.Comma or TokenKind.RightParen)
			{
				value = new IdentifierExpression(
					shorthand.Text,
					new TextSpan(argumentStart, Previous.Span.End - argumentStart));
			}
			else
			{
				if (Current.Kind == TokenKind.Operator && Current.Text is "&" or "*")
					mutableMarker = Advance().Text == "*";
				value = Current.Kind == TokenKind.Fun
					? ParseLambdaExpression()
					: ParseExpression();
				if (mutableMarker is { } mutable)
					value = new ReferenceArgumentExpression(
						value,
						mutable,
						new TextSpan(markerStart, value.Span.End - markerStart));
			}
			arguments.Add(new CallArgumentNode(name, value,
				new TextSpan(argumentStart, value.Span.End - argumentStart)));
			if (!Match(TokenKind.Comma))
				break;
			if (_position == before)
				Advance();
		}
		var close = Consume(TokenKind.RightParen, "Ожидалась закрывающая скобка вызова");
		var generic = target as GenericCallExpression;
		var typeArguments = generic?.TypeArguments ?? [];
		var callTarget = generic?.Target ?? target;
		if (hasNamedArguments || typeArguments.Count > 0)
			return new StructuredCallExpression(callTarget, typeArguments, arguments,
				new TextSpan(target.Span.Start, close.Span.End - target.Span.Start));
		return new CallExpression(callTarget, [.. arguments.Select(argument => argument.Value)],
			new TextSpan(target.Span.Start, close.Span.End - target.Span.Start));
	}

	private TypedCollectionExpression ParseTypedCollection()
	{
		var start = Advance().Span.Start;
		var firstType = ParseTypeSyntax();
		TypeSyntax? keyType = null;
		TypeSyntax? valueType = null;
		if (Match(TokenKind.Colon))
		{
			keyType = firstType;
			valueType = ParseTypeSyntax();
		}
		if (Current.Kind == TokenKind.Operator && Current.Text == ">")
			Advance();
		else
			Report("PAR003", "Ожидалась закрывающая угловая скобка");
		Consume(TokenKind.LeftBracket, "Ожидалась открывающая квадратная скобка коллекции");
		var items = new List<ExpressionNode>();
		var entries = new List<CollectionEntryNode>();
		while (!AtEnd && Current.Kind != TokenKind.RightBracket)
		{
			if (Current.Kind == TokenKind.Operator && Current.Text == "..")
			{
				// B3b1: spread допустим и в литерале с явным типом элемента.
				var spread = Advance();
				var spreadExpression = ParseExpression();
				items.Add(new ListSpreadExpression(spreadExpression,
					new TextSpan(spread.Span.Start, spreadExpression.Span.End - spread.Span.Start)));
			}
			else
			{
				var key = ParseCollectionElement();
				if (Match(TokenKind.Colon))
				{
					var value = ParseExpression();
					entries.Add(new CollectionEntryNode(key, value,
						new TextSpan(key.Span.Start, value.Span.End - key.Span.Start)));
				}
				else
					items.Add(key);
			}
			if (!Match(TokenKind.Comma))
				break;
		}
		var close = Consume(TokenKind.RightBracket, "Ожидалась закрывающая квадратная скобка коллекции");
		return new TypedCollectionExpression(keyType is null ? firstType : null, keyType, valueType,
			items, entries, new TextSpan(start, close.Span.End - start));
	}

	private ExpressionNode ParsePrimary()
	{
		if (Current.Kind == TokenKind.Operator && Current.Text is ".." or "..=")
			return ParseOpenStartRange();
		// `await` — унарный оператор с постфиксными операциями в операнде:
		// `await f(x)`, `await obj.method()`, `await xs[0]` (spec §M5).
		if (Current.Kind == TokenKind.Await)
		{
			var awaitToken = Advance();
			var awaited = ParseExpression(12);
			return new UnaryExpression("await", awaited,
				new TextSpan(awaitToken.Span.Start, awaited.Span.End - awaitToken.Span.Start));
		}
		if (Current.Kind == TokenKind.Operator && Current.Text is "!" or "-" or "+" or "~")
		{
			var operatorToken = Advance();
			var operand = ParsePrimary();
			while (TryParsePostfix(ref operand))
				;
			return new UnaryExpression(operatorToken.Text, operand,
				new TextSpan(operatorToken.Span.Start, operand.Span.End - operatorToken.Span.Start));
		}
		if (Current.Kind == TokenKind.Operator && Current.Text == "<")
			return ParseTypedCollection();
		if (Current.Kind == TokenKind.Dollar)
		{
			var dollar = Advance();
			// Только $[A]member однозначно выбирает родителя. В $[i] имя
			// разрешается при связывании. Все остальные индексы разбираются как у xs[i].
			if (Current.Kind == TokenKind.LeftBracket && _position + 2 < _tokens.Count &&
				_tokens[_position + 1].Kind == TokenKind.Identifier &&
				_tokens[_position + 2].Kind == TokenKind.RightBracket)
			{
				Advance();
				var name = Advance();
				var close = Advance();
				var span = new TextSpan(dollar.Span.Start, close.Span.End - dollar.Span.Start);
				if (Current.Kind == TokenKind.Identifier && !HasNewlineBetween(close.Span.End, Current.Span.Start))
				{
					var member = Advance();
					return new MemberAccessExpression(new SuperExpression(name.Text, span), member.Text, false,
						new TextSpan(dollar.Span.Start, member.Span.End - dollar.Span.Start));
				}
				return new IndexExpression(new SelfExpression(dollar.Span), [new IdentifierExpression(name.Text, name.Span)], span)
				{
					ReceiverNameFollower = Current
				};
			}
			// Q19: у приёмника только короткая форма `$field`; `$.field` — ошибка.
			if (Current.Kind == TokenKind.Dot)
			{
				var dot = Advance();
				var member = ConsumeMemberName("Ожидалось имя члена после '$.'");
				Report(
					"PAR003",
					"Точка после '$' запрещена: используйте короткую форму '$field'",
					new TextSpan(dollar.Span.Start, member.Span.End - dollar.Span.Start));
				return new MemberAccessExpression(new SelfExpression(dollar.Span), member.Text, false,
					new TextSpan(dollar.Span.Start, member.Span.End - dollar.Span.Start));
			}
			if (Current.Kind == TokenKind.Identifier &&
				!HasNewlineBetween(dollar.Span.End, Current.Span.Start))
			{
				var member = Advance();
				return new MemberAccessExpression(new SelfExpression(dollar.Span), member.Text, false,
					new TextSpan(dollar.Span.Start, member.Span.End - dollar.Span.Start));
			}
			return new SelfExpression(dollar.Span);
		}
		if (Current.Kind == TokenKind.Identifier && Current.Text == "if")
			return ParseIfExpression(requireElse: true);
		if (Current.Kind == TokenKind.Fun)
			return ParseLambdaExpression();
		if (Current.Kind == TokenKind.Match)
			return ParseMatchExpression();
		if (Current.Kind == TokenKind.Loop || Current.Kind == TokenKind.Async &&
			_position + 1 < _tokens.Count && _tokens[_position + 1].Kind == TokenKind.Loop)
			return ParseLoopExpression();
		if (Current.Kind == TokenKind.Async && _position + 1 < _tokens.Count &&
			_tokens[_position + 1].Kind == TokenKind.Fun)
		{
			Advance();
			return ParseLambdaExpression(isAsync: true);
		}
		var token = Current;
		switch (token.Kind)
		{
			case TokenKind.Dollar:
				Advance();
				var self = new SelfExpression(token.Span);
				var member = Consume(TokenKind.Identifier, "После $ ожидалось имя члена");
				return new MemberAccessExpression(self, member.Text, false,
					new TextSpan(token.Span.Start, member.Span.End - token.Span.Start));
			case TokenKind.Identifier:
				Advance();
				return new IdentifierExpression(token.Text, token.Span);
			case TokenKind.IntegerLiteral:
				Advance();
				return new IntegerLiteralExpression(token.Text, token.Span);
			case TokenKind.NumberLiteral:
				Advance();
				return new NumberLiteralExpression(token.Text, token.Span);
			case TokenKind.StringLiteral:
				Advance();
				if (StringLiteralText.TryReadHeader(token.Text, out var header, out _) &&
					header.Interpolated)
					return ParseInterpolatedString(token, header);
				return new StringLiteralExpression(token.Text, token.Span);
			case TokenKind.CharLiteral:
				Advance();
				return new CharLiteralExpression(token.Text, token.Span);
			case TokenKind.LeftParen:
				return ParseParenthesizedOrTuple(token);
			case TokenKind.LeftBracket:
				Advance();
				var items = new List<ExpressionNode>();
				var entries = new List<CollectionEntryNode>();
				var isDictionary = false;
				while (!AtEnd && Current.Kind != TokenKind.RightBracket)
				{
					if (Current.Kind == TokenKind.Operator && Current.Text == "..")
					{
						var spread = Advance();
						var spreadExpression = ParseExpression();
						items.Add(new ListSpreadExpression(spreadExpression,
							new TextSpan(spread.Span.Start, spreadExpression.Span.End - spread.Span.Start)));
					}
					else
					{
						var keyOrItem = ParseCollectionElement();
						if (keyOrItem is LoopExpression { Body: CollectionEntryNode } generator && items.Count == 0 && entries.Count == 0)
						{
							var end = Consume(TokenKind.RightBracket, "Ожидалась ] после генератора словаря");
							return generator with { Span = new TextSpan(token.Span.Start, end.Span.End - token.Span.Start) };
						}
						if (Match(TokenKind.Colon))
						{
							isDictionary = true;
							var value = ParseExpression();
							entries.Add(new CollectionEntryNode(keyOrItem, value,
								new TextSpan(keyOrItem.Span.Start, value.Span.End - keyOrItem.Span.Start)));
						}
						else
							items.Add(keyOrItem);
					}
					if (!Match(TokenKind.Comma))
						break;
				}
				var bracket = Consume(TokenKind.RightBracket, "Ожидалась закрывающая квадратная скобка");
				return isDictionary
					? new DictionaryExpression(entries, new TextSpan(token.Span.Start, bracket.Span.End - token.Span.Start)) { Items = items }
					: new CollectionExpression(items, new TextSpan(token.Span.Start, bracket.Span.End - token.Span.Start));
			default:
				Report("PAR002", "Ожидалось выражение");
				if (!AtEnd) Advance();
				return new IdentifierExpression("<ошибка>", token.Span);
		}
	}

	/// <summary>
	/// Именованный литерал кортежа <c>(lo = 1, hi = 10)</c> (spec §3): имена берутся из
	/// литерала и доступны как <c>t.hi</c>. Запятая отличает литерал от присваивания в
	/// скобках, поэтому кортеж из одного элемента пишется <c>(x = 1,)</c>.
	/// </summary>
	private ExpressionNode ParseNamedTupleLiteral(Token open)
	{
		var items = new List<ExpressionNode>();
		var names = new List<string?>();
		var missingComma = false;
		while (!AtEnd && Current.Kind != TokenKind.RightParen)
		{
			if (Current.Kind != TokenKind.Identifier || _position + 1 >= _tokens.Count ||
				_tokens[_position + 1].Kind != TokenKind.Equals)
			{
				Report("PAR021", "Все элементы именованного кортежа должны иметь вид 'имя = значение'", Current.Span);
				break;
			}
			var name = Advance();
			Advance(); // '='
			var value = ParseExpression();
			items.Add(value);
			names.Add(name.Text);
			if (!Match(TokenKind.Comma))
			{
				missingComma = items.Count == 1;
				break;
			}
		}
		var close = Consume(TokenKind.RightParen, "Ожидалась закрывающая скобка кортежа");
		var span = new TextSpan(open.Span.Start, close.Span.End - open.Span.Start);
		if (missingComma)
			Report("PAR021", "Кортеж из одного именованного элемента требует запятую: (x = 1,)", span);
		return new TupleExpression(items, span, names);
	}

	private bool HasNewlineBeforeCurrent()
	{
		var end = Current.Span.Start;
		var start = Previous.Span.End;
		for (var index = Math.Max(0, start); index < end && index < _source.Length; index++)
			if (_source[index] is '\r' or '\n')
				return true;
		return false;
	}

	private bool TryGetPrecedence(Token token, out int precedence)
	{
		precedence = 0;
		if (token.Kind == TokenKind.In || token.Kind == TokenKind.Is)
			return Precedence.TryGetValue(token.Text, out precedence) || (precedence = 7) == 7;
		return token.Kind == TokenKind.Operator && Precedence.TryGetValue(token.Text, out precedence);
	}

	private Token Consume(TokenKind kind, string message)
	{
		if (Current.Kind == kind)
			return Advance();
		Report("PAR003", message);
		return new Token(kind, string.Empty, new(Current.Span.Start, 0));
	}

	private bool Match(TokenKind kind)
	{
		if (Current.Kind != kind)
			return false;
		Advance();
		return true;
	}

	private Token Advance()
	{
		var token = Current;
		if (!AtEnd)
			_position++;
		return token;
	}

	private void Report(string code, string message) =>
		_diagnostics.Add(new Diagnostic(code, message, Current.Span));

	private void Report(string code, string message, TextSpan span) =>
		_diagnostics.Add(new Diagnostic(code, message, span));

	private void RecoverDeclaration()
	{
		while (!AtEnd && Current.Kind != TokenKind.Fun)
		{
			if (Current.Kind == TokenKind.Semicolon || Current.Kind == TokenKind.RightBrace)
			{
				Advance();
				break;
			}
			Advance();
		}
	}
}
