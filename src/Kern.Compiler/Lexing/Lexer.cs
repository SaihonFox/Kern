using Kern.Core.Diagnostics;

namespace Kern.Compiler.Lexing;

public sealed class Lexer
{
	private static readonly Dictionary<string, TokenKind> Keywords = new()
	{
		["fun"] = TokenKind.Fun,
		["type"] = TokenKind.Type,
		["unit"] = TokenKind.Unit,
		["use"] = TokenKind.Use,
		["loop"] = TokenKind.Loop,
		["match"] = TokenKind.Match,
		["async"] = TokenKind.Async,
		["await"] = TokenKind.Await,
		["op"] = TokenKind.Op,
		["ctor"] = TokenKind.Ctor,
		["open"] = TokenKind.Open,
		["in"] = TokenKind.In,
		["is"] = TokenKind.Is,
		["var"] = TokenKind.Var,
		["else"] = TokenKind.Else,
		["ret"] = TokenKind.Ret,
		["stop"] = TokenKind.Stop,
		["next"] = TokenKind.Next,
		["yield"] = TokenKind.Yield,
		["project"] = TokenKind.Project
	};

	// Порядок важен: совпадение ищется по первому префиксу, поэтому многосимвольные
	// операторы стоят раньше своих префиксов (`<<=` до `<<`/`<=`, `>>=` до `>>`/`>=`).
	private static readonly string[] Operators =
	[
		"**=", "===", "!==", "<<=", ">>=", "&=", "|=", "^=", "**", "==", "!=", "<=", ">=", "?.", "?:", "..=", "..", ":>",
		"+=", "-=", "*=", "/=", "%=", "=>", "++", "--", "&&", "||", "!in", "!is",
		"<<", ">>",
		"+", "->", "-", "*", "/", "%", "<", ">", "!", "?", "=", "&", "|", "^", "~"
	];

	/// <summary>
	/// Префикс строкового литерала: `r`, `f`, `x`, `v` в любом порядке (без повторов и без
	/// одновременных `r`+`v`, которые противоречат друг другу). Например `rf"…"`, `xf"…"`,
	/// `xrf"…"` эквивалентны по смыслу перестановкам.
	/// </summary>
	private static bool IsStringPrefix(string text)
	{
		if (text.Length == 0)
			return false;
		bool interpolated = false, raw = false, verbatim = false, regex = false;
		foreach (char symbol in text)
		{
			switch (symbol)
			{
				case 'f' when !interpolated: interpolated = true; break;
				case 'r' when !raw: raw = true; break;
				case 'v' when !verbatim: verbatim = true; break;
				case 'x' when !regex: regex = true; break;
				default: return false;
			}
		}
		return !(raw && verbatim);
	}

	public static (IReadOnlyList<Token> Tokens, IReadOnlyList<Diagnostic> Diagnostics) Lex(string source) =>
		Lex(source, comments: null);

	internal static (IReadOnlyList<Token> Tokens, IReadOnlyList<Diagnostic> Diagnostics) Lex(
		string source, List<TextSpan>? comments)
	{
		ArgumentNullException.ThrowIfNull(source);
		var tokens = new List<Token>();
		var diagnostics = new List<Diagnostic>();
		var position = 0;

		// Шебанг допустим только в самой первой строке файла и не попадает в токены.
		if (source.StartsWith("#!", StringComparison.Ordinal))
		{
			while (position < source.Length && source[position] is not '\r' and not '\n')
				position++;
			comments?.Add(new TextSpan(0, position));
		}

		while (position < source.Length)
		{
			var character = source[position];
			if (char.IsWhiteSpace(character))
			{
				position++;
				continue;
			}
			if (character == '/' && position + 1 < source.Length && source[position + 1] == '/')
			{
				int commentStart = position;
				position += 2;
				while (position < source.Length && source[position] is not '\r' and not '\n') position++;
				comments?.Add(new TextSpan(commentStart, position - commentStart));
				continue;
			}
			if (character == '/' && position + 1 < source.Length && source[position + 1] == '*')
			{
				var commentStart = position;
				var depth = 1;
				position += 2;
				while (position + 1 < source.Length && depth > 0)
				{
					if (source[position] == '/' && source[position + 1] == '*')
					{
						depth++;
						position += 2;
					}
					else if (source[position] == '*' && source[position + 1] == '/')
					{
						depth--;
						position += 2;
					}
					else
						position++;
				}
				if (depth > 0)
				{
					diagnostics.Add(new("LEX002", "Незакрытый многострочный комментарий", new(commentStart, source.Length - commentStart)));
					break;
				}
				comments?.Add(new TextSpan(commentStart, position - commentStart));
				continue;
			}

			var start = position;
			if (char.IsLetter(character) || character == '_')
			{
				position++;
				while (position < source.Length && (char.IsLetterOrDigit(source[position]) || source[position] == '_')) position++;
				var text = source[start..position];
				if (position < source.Length && source[position] == '"' && IsStringPrefix(text))
				{
					ReadString(source, start, ref position, tokens, diagnostics);
					continue;
				}
				tokens.Add(new(Keywords.GetValueOrDefault(text, TokenKind.Identifier), text, new(start, position - start)));
				continue;
			}
			if (character == '\'')
			{
				ReadCharacter(source, start, ref position, tokens, diagnostics);
				continue;
			}
			if (character == '"')
			{
				ReadString(source, start, ref position, tokens, diagnostics);
				continue;
			}
			if (char.IsDigit(character) || (character == '.' && position + 1 < source.Length && char.IsDigit(source[position + 1])))
			{
				ReadNumber(source, start, ref position, tokens, diagnostics);
				continue;
			}

			var operatorText = Operators.FirstOrDefault(value =>
				source.AsSpan(position).StartsWith(value, StringComparison.Ordinal) &&
				IsOperatorBoundary(source, position + value.Length, value));
			if (operatorText is not null)
			{
				position += operatorText.Length;
				tokens.Add(new(operatorText == "=" ? TokenKind.Equals : TokenKind.Operator, operatorText, new(start, operatorText.Length)));
				continue;
			}

			var kind = character == '.' && HasNewlineBefore(source, start)
				? TokenKind.LeadingDot
				: character switch
			{
				'@' => TokenKind.At, '#' => TokenKind.Hash, '$' => TokenKind.Dollar,
				'(' => TokenKind.LeftParen, ')' => TokenKind.RightParen, '{' => TokenKind.LeftBrace,
				'}' => TokenKind.RightBrace, '[' => TokenKind.LeftBracket, ']' => TokenKind.RightBracket,
				',' => TokenKind.Comma, ':' => TokenKind.Colon, '.' => TokenKind.Dot, ';' => TokenKind.Semicolon,
				_ => TokenKind.Unknown
			};
			position++;
			if (kind == TokenKind.Unknown)
				diagnostics.Add(new("LEX001", $"Неизвестный символ: '{character}'", new(start, 1)));
			tokens.Add(new(kind, source[start..position], new(start, 1)));
		}

		tokens.Add(new(TokenKind.EndOfFile, string.Empty, new(source.Length, 0)));
		return (tokens, diagnostics);
	}

	private static bool HasNewlineBefore(string source, int position)
	{
		for (var index = position - 1; index >= 0 && char.IsWhiteSpace(source[index]); index--)
			if (source[index] is '\r' or '\n')
				return true;
		return false;
	}

	private static void ReadNumber(string source, int start, ref int position, List<Token> tokens, List<Diagnostic> diagnostics)
	{
		var radix = 10;
		var isRadix = false;
		var hasExponent = false;
		var suppressedSuffixAt = -1;
		var remaining = source.AsSpan(position);
		var isZeroByte = remaining.StartsWith("0b", StringComparison.Ordinal) &&
			(remaining.Length == 2 || !char.IsLetterOrDigit(remaining[2]) && remaining[2] != '_');
		if (!isZeroByte &&
			(remaining.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ||
			remaining.StartsWith("0b", StringComparison.OrdinalIgnoreCase) ||
			remaining.StartsWith("0h", StringComparison.OrdinalIgnoreCase)))
		{
			isRadix = true;
			radix = char.ToLowerInvariant(source[position + 1]) switch { 'x' => 16, 'b' => 2, _ => 8 };
			var prefixStart = position;
			ReadRadixNumber(source, prefixStart, ref position, radix, diagnostics);
		}
		else
		{
			suppressedSuffixAt = ReadDecimalNumber(source, ref position, ref hasExponent, diagnostics);
		}

		var numberEnd = position;
		while (position < source.Length && char.IsLetterOrDigit(source[position])) position++;
		var suffix = source[numberEnd..position];
		if (!isRadix && suffix.Length > 0 && numberEnd != suppressedSuffixAt && !IsNumericSuffix(suffix))
			ReportNumberError(
				diagnostics,
				numberEnd,
				suffix.Length,
				$"Неизвестный суффикс числового литерала '{suffix}'");

		var text = source[start..position];
		var kind = !isRadix && (suffix.Length > 0 || text.Contains('.') || hasExponent)
			? TokenKind.NumberLiteral
			: TokenKind.IntegerLiteral;
		tokens.Add(new(kind, text, new(start, position - start)));
	}

	/// <summary>
	/// Литерал с префиксом <c>0x</c>/<c>0b</c>/<c>0h</c>: цифры, разделители и необязательный
	/// суффикс. Диагностика указывает на конкретный символ и перечисляет допустимые цифры (§3).
	/// </summary>
	private static void ReadRadixNumber(
		string source,
		int prefixStart,
		ref int position,
		int radix,
		List<Diagnostic> diagnostics)
	{
		var digitsStart = position + 2;
		position = digitsStart;
		while (position < source.Length && (char.IsLetterOrDigit(source[position]) || source[position] == '_'))
			position++;
		var bodyEnd = position;

		var digitsEnd = digitsStart;
		while (digitsEnd < bodyEnd && (IsRadixDigit(source[digitsEnd], radix) || source[digitsEnd] == '_'))
			digitsEnd++;

		var digits = source.AsSpan(digitsStart, digitsEnd - digitsStart);
		var tail = source.AsSpan(digitsEnd, bodyEnd - digitsEnd);
		var prefix = source.AsSpan(prefixStart, 2);
		var hasDigit = false;
		foreach (var digit in digits)
			if (digit != '_')
			{
				hasDigit = true;
				break;
			}

		if (!hasDigit)
		{
			if (!digits.IsEmpty)
				ReportNumberError(
					diagnostics,
					digitsStart,
					1,
					$"После префикса '{prefix}' требуется хотя бы одна цифра");
			else if (tail.IsEmpty || IsNumericSuffix(tail.ToString()))
				ReportNumberError(
					diagnostics,
					prefixStart,
					2,
					$"После префикса '{prefix}' требуется хотя бы одна цифра");
			else
				ReportInvalidRadixCharacter(diagnostics, radix, tail[0], digitsEnd);
			return;
		}

		CheckDigitSeparators(diagnostics, digitsStart, digits);
		if (tail.IsEmpty || IsNumericSuffix(tail.ToString()))
			return;

		if (DigitValue(tail[0]) >= 0 || !IsSuffixStart(tail[0]))
			ReportInvalidRadixCharacter(diagnostics, radix, tail[0], digitsEnd);
		else
			ReportNumberError(
				diagnostics,
				digitsEnd,
				tail.Length,
				$"Неизвестный суффикс числового литерала '{tail}'");
	}

	/// <summary>
	/// Десятичный литерал: целая и дробная части, экспонента и разделители <c>_</c>.
	/// Возвращает позицию уже отмеченного символа после знака экспоненты (суффикс там
	/// повторно не проверяется) или <c>-1</c>.
	/// </summary>
	private static int ReadDecimalNumber(
		string source,
		ref int position,
		ref bool hasExponent,
		List<Diagnostic> diagnostics)
	{
		var suppressedSuffixAt = -1;
		if (source[position] == '.') position++;

		var integerStart = position;
		while (position < source.Length && (char.IsDigit(source[position]) || source[position] == '_')) position++;
		CheckDigitSeparators(diagnostics, integerStart, source.AsSpan(integerStart, position - integerStart));

		if (position < source.Length && source[position] == '.' &&
			(position + 1 >= source.Length || char.IsDigit(source[position + 1])))
		{
			position++;
			var fractionStart = position;
			while (position < source.Length && (char.IsDigit(source[position]) || source[position] == '_')) position++;
			CheckDigitSeparators(diagnostics, fractionStart, source.AsSpan(fractionStart, position - fractionStart));
		}

		// Экспонента (spec §3): `1e3`, `1e-6`, `2E10`; `_` разрешены в цифрах, но не по краям.
		if (position < source.Length && source[position] is 'e' or 'E')
		{
			hasExponent = true;
			var exponentMarker = position;
			position++;
			int? signIndex = null;
			if (position < source.Length && source[position] is '+' or '-')
			{
				signIndex = position;
				position++;
			}

			var exponentStart = position;
			while (position < source.Length && (char.IsDigit(source[position]) || source[position] == '_')) position++;
			var exponentPart = source.AsSpan(exponentStart, position - exponentStart);
			if (exponentPart.IsEmpty)
			{
				if (position < source.Length && char.IsLetterOrDigit(source[position]))
				{
					ReportNumberError(
						diagnostics,
						position,
						1,
						$"После {(signIndex is null ? "'e'" : "знака экспоненты")} требуется цифра, получено '{source[position]}'");
					suppressedSuffixAt = position;
				}
				else
				{
					ReportNumberError(
						diagnostics,
						signIndex ?? exponentMarker,
						1,
						signIndex is null ? "После 'e' требуется цифра экспоненты" : "После знака экспоненты требуется цифра");
				}
			}
			else
			{
				CheckDigitSeparators(diagnostics, exponentStart, exponentPart);
			}
		}

		return suppressedSuffixAt;
	}

	/// <summary>Разделители <c>_</c> в группе цифр: не по краям и не подряд.</summary>
	private static void CheckDigitSeparators(List<Diagnostic> diagnostics, int start, ReadOnlySpan<char> digits)
	{
		for (var index = 0; index < digits.Length; index++)
		{
			if (digits[index] != '_')
				continue;
			if (index == 0)
				ReportNumberError(diagnostics, start, 1, "Разделитель '_' не может начинать запись числа");
			else if (index == digits.Length - 1)
				ReportNumberError(diagnostics, start + index, 1, "Разделитель '_' не может завершать запись числа");
			else if (digits[index - 1] == '_')
				ReportNumberError(diagnostics, start + index, 1, "Два разделителя '_' не могут идти подряд");
		}
	}

	private static void ReportInvalidRadixCharacter(
		List<Diagnostic> diagnostics,
		int radix,
		char character,
		int offset)
	{
		var (name, allowed) = radix switch
		{
			2 => ("двоичного", "0 и 1"),
			8 => ("восьмеричного", "0–7"),
			_ => ("шестнадцатеричного", "0–9 и a–f"),
		};
		var message = DigitValue(character) >= 0
			? $"Недопустимая цифра '{character}' для {name} литерала; допустимы {allowed}"
			: $"Недопустимый символ '{character}' для {name} литерала; допустимы {allowed}";
		ReportNumberError(diagnostics, offset, 1, message);
	}

	private static void ReportNumberError(List<Diagnostic> diagnostics, int start, int length, string message) =>
		diagnostics.Add(new("LEX005", message, new(start, length)));

	private static bool IsRadixDigit(char value, int radix)
	{
		var digit = DigitValue(value);
		return digit >= 0 && digit < radix;
	}

	private static bool IsSuffixStart(char value) => value is 'b' or 'f' or 'i' or 'u';

	/// <summary>
	/// `!is`/`!in` — операторы только на границе слова: `!is_letter(x)` — это `!` и вызов
	/// `is_letter`, а не `!is` + `_letter`.
	/// </summary>
	private static bool IsOperatorBoundary(string source, int end, string value)
	{
		if (value is not ("!is" or "!in") || end >= source.Length)
			return true;
		char next = source[end];
		return !char.IsLetterOrDigit(next) && next != '_';
	}

	private static int DigitValue(char value) => value switch
	{
		>= '0' and <= '9' => value - '0',
		>= 'a' and <= 'f' => value - 'a' + 10,
		>= 'A' and <= 'F' => value - 'A' + 10,
		_ => -1
	};

	private static bool IsNumericSuffix(string suffix) => suffix is "b" or "f16" or "f32" or "f64" or
		"i8" or "i16" or "i32" or "i64" or "u8" or "u16" or "u32" or "u64";

	private static void ReadCharacter(string source, int start, ref int position, List<Token> tokens, List<Diagnostic> diagnostics)
	{
		position++;
		var valid = position < source.Length && source[position] == '\\' && position + 1 < source.Length
			? ReadCharacterEscape(source, ref position)
			: position < source.Length && source[position] != '\'' && source[position] is not '\r' and not '\n' &&
				!char.IsSurrogate(source[position]) && AdvanceCharacterCodeUnit(source, ref position);
		if (valid && position < source.Length && source[position] == '\'')
		{
			position++;
			tokens.Add(new(TokenKind.CharLiteral, source[start..position], new(start, position - start)));
			return;
		}
		while (position < source.Length && source[position] is not '\'' and not '\r' and not '\n') position++;
		if (position < source.Length && source[position] == '\'') position++;
		diagnostics.Add(new("LEX004", "Некорректный символьный литерал", new(start, position - start)));
		tokens.Add(new(TokenKind.CharLiteral, source[start..position], new(start, position - start)));
	}

	private static bool AdvanceCharacterCodeUnit(string source, ref int position)
	{
		position++;
		return true;
	}

	private static bool ReadCharacterEscape(string source, ref int position)
	{
		if (source[position + 1] is '0' or 'a' or 'b' or 'f' or 'n' or 'r' or 't' or 'v' or '\\' or '\'' or '"')
		{
			position += 2;
			return true;
		}
		if (source[position + 1] != 'u' || position + 5 >= source.Length)
		{
			position += 2;
			return false;
		}
		for (var index = position + 2; index < position + 6; index++)
			if (DigitValue(source[index]) is < 0 or > 15)
			{
				position += 2;
				return false;
			}
		position += 6;
		return true;
	}

	private static void ReadString(string source, int start, ref int position, List<Token> tokens, List<Diagnostic> diagnostics)
	{
		var prefixEnd = source[position] == '"' ? position : position + 1;
		var raw = source[start..prefixEnd].Contains('r');
		var verbatim = source[start..prefixEnd].Contains('v');
		var interpolated = source[start..prefixEnd].Contains('f');
		var triple = source.AsSpan(prefixEnd).StartsWith("\"\"\"", StringComparison.Ordinal);
		position = triple ? prefixEnd + 3 : prefixEnd + 1;
		while (position < source.Length)
		{
			if (interpolated && source[position] == '$' && position + 1 < source.Length && source[position + 1] == '{')
			{
				position += 2;
				if (!ScanInterpolation(source, ref position))
					break;
				continue;
			}
			if (triple ? source.AsSpan(position).StartsWith("\"\"\"", StringComparison.Ordinal) : source[position] == '"')
			{
				if (verbatim && !triple && position + 1 < source.Length && source[position + 1] == '"')
				{
					position += 2;
					continue;
				}
				position += triple ? 3 : 1;
				tokens.Add(new(TokenKind.StringLiteral, source[start..position], new(start, position - start)));
				return;
			}
			if (!raw && source[position] == '\\' && position + 1 < source.Length) position += 2;
			else position++;
		}
		diagnostics.Add(new("LEX003", "Незакрытый строковый литерал", new(start, source.Length - start)));
		tokens.Add(new(TokenKind.StringLiteral, source[start..position], new(start, position - start)));
	}

	/// <summary>
	/// Найти закрывающую <c>}</c> интерполяции, начиная сразу после <c>${</c>.
	/// Возвращает индекс <c>}</c> в <paramref name="source"/> или -1.
	/// </summary>
	public static int FindInterpolationEnd(string source, int start)
	{
		ArgumentNullException.ThrowIfNull(source);
		var position = start;
		return ScanInterpolation(source, ref position) ? position - 1 : -1;
	}

	/// <summary>Пропустить вложенный строковый литерал (нужно разбору интерполяции в парсере).</summary>
	internal static bool TrySkipString(string source, ref int position) =>
		TrySkipNestedString(source, ref position);

	private static bool ScanInterpolation(string source, ref int position)
	{
		var depth = 1;
		while (position < source.Length)
		{
			if (source[position] == '/' && position + 1 < source.Length && source[position + 1] == '/')
			{
				position += 2;
				while (position < source.Length && source[position] is not '\r' and not '\n') position++;
				continue;
			}
			if (source.AsSpan(position).StartsWith("/*", StringComparison.Ordinal))
			{
				position += 2;
				var commentDepth = 1;
				while (position + 1 < source.Length && commentDepth > 0)
				{
					if (source.AsSpan(position).StartsWith("/*", StringComparison.Ordinal))
					{
						commentDepth++;
						position += 2;
					}
					else if (source.AsSpan(position).StartsWith("*/", StringComparison.Ordinal))
					{
						commentDepth--;
						position += 2;
					}
					else
						position++;
				}
				if (commentDepth > 0) return false;
				continue;
			}
			if (TrySkipNestedString(source, ref position))
				continue;
			if (source[position] == '{') depth++;
			else if (source[position] == '}' && --depth == 0)
			{
				position++;
				return true;
			}
			position++;
		}
		return false;
	}

	private static bool TrySkipNestedString(string source, ref int position)
	{
		var quote = position;
		if (source[quote] != '"')
		{
			var prefixLength = 0;
			while (position + prefixLength < source.Length &&
				source[position + prefixLength] is 'f' or 'r' or 'x' or 'v')
				prefixLength++;
			if (prefixLength == 0 ||
				position + prefixLength >= source.Length ||
				source[position + prefixLength] != '"' ||
				!IsStringPrefix(source.Substring(position, prefixLength)))
				return false;
			quote += prefixLength;
		}
		var prefix = quote == position ? string.Empty : source[position..quote];
		var triple = source.AsSpan(quote).StartsWith("\"\"\"", StringComparison.Ordinal);
		var raw = prefix.Contains('r');
		position = quote + (triple ? 3 : 1);
		while (position < source.Length)
		{
			if (triple ? source.AsSpan(position).StartsWith("\"\"\"", StringComparison.Ordinal) : source[position] == '"')
			{
				position += triple ? 3 : 1;
				return true;
			}
			if (!raw && source[position] == '\\' && position + 1 < source.Length) position += 2;
			else position++;
		}
		return true;
	}
}
