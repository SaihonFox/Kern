using Kern.Compiler.Lexing;

namespace Kern.Lsp.Features;

internal static class AttributeHints
{
	/// <summary>Имя в начале #[…] или после запятой верхнего уровня внутри атрибутов.</summary>
	public static bool AtName(string prefix)
	{
		if (!prefix.Contains("#[", StringComparison.Ordinal))
			return false;
		var (tokens, _) = Lexer.Lex(prefix);
		int index = tokens.Count - 1;
		if (index > 0 && tokens[index - 1].Kind is TokenKind.Identifier or TokenKind.Unit &&
			tokens[index - 1].Span.End == prefix.Length)
			index--;
		return AtName(tokens, index);
	}

	public static bool AtName(IReadOnlyList<Token> tokens, int index)
	{
		if (index == 0 || tokens[index - 1].Kind is not (TokenKind.LeftBracket or TokenKind.Comma))
			return false;
		int depth = 0;
		for (int i = index - 1; i > 0; i--)
		{
			switch (tokens[i].Kind)
			{
				case TokenKind.RightParen or TokenKind.RightBracket or TokenKind.RightBrace:
					depth++;
					break;
				case TokenKind.LeftBracket when depth == 0:
					return tokens[i - 1].Kind == TokenKind.Hash;
				case TokenKind.LeftParen or TokenKind.LeftBracket or TokenKind.LeftBrace:
					if (--depth < 0)
						return false;
					break;
			}
		}
		return false;
	}

	public static string Detail(string name) => name switch
	{
		"unit" => "#[unit(\"m/s\")] — размерность числового параметра или результата функции.",
		"conditional" => "#[conditional(\"debug\")] — вызов функции без результата и вычисление аргументов зависят от KERN_CONDITIONS.",
		"requires" => "#[requires(x > 0)] — предусловие функции.",
		"ensures" => "#[ensures(result >= 0)] — постусловие функции. result обозначает возвращаемое значение.",
		"named" => "#[named] — аргумент или все аргументы функции передаются по имени.",
		"caller_file" => "#[caller_file] — путь к файлу вызова (str).",
		"caller_line" => "#[caller_line] — номер строки вызова (i32).",
		"caller_name" => "#[caller_name] — имя вызывающей функции (str).",
		"caller_expr" => "#[caller_expr(\"condition\")] — исходный текст указанного аргумента (str).",
		"observable" => "#[observable] — событие изменения свойства со старым и новым значениями.",
		"memo" => "#[memo] — кеширование результата функции. У свойства #[memo(width, height)] задаёт зависимости кеша.",
		"json_name" => "#[json_name(\"key\")] — имя поля в JSON. Импортируется из kern.json.",
		"json_ignore" => "#[json_ignore] — исключает поле из JSON. Импортируется из kern.json.",
		"json_skip_nil" => "#[json_skip_nil] — пропускает поле со значением nil при записи JSON. Импортируется из kern.json.",
		_ => $"#[{name}] — атрибут Kern.",
	};
}
