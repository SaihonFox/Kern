using System.Globalization;
using System.Text;
using Kern.Bytecode;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Yaml;

public static partial class YamlApi
{
	private static List<Document> SplitDocuments(string source)
	{
		var documents = new List<Document>();
		Document? current = null;
		string[] raw = source.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
		for (var index = 0; index < raw.Length; index++)
		{
			string line = StripComment(raw[index]).TrimEnd();
			if (line.Length == 0)
				continue;
			string trimmed = line.TrimStart();
			if (trimmed.StartsWith('%'))
				continue;
			if (line == "---" || line.StartsWith("--- ", StringComparison.Ordinal))
			{
				if (current is not null)
					documents.Add(current);
				current = new Document();
				string rest = trimmed.Length > 3 ? trimmed[4..].Trim() : "";
				if (rest.Length > 0)
					current.Lines.Add(new Line(index + 1, 0, rest));
				continue;
			}

			if (line == "...")
			{
				if (current is not null)
				{
					documents.Add(current);
					current = null;
				}

				continue;
			}

			current ??= new Document();
			current.Lines.Add(new Line(index + 1, line.Length - trimmed.Length, trimmed));
		}

		if (current is not null)
			documents.Add(current);
		return documents;
	}

	private static string StripComment(string line)
	{
		char quote = '\0';
		for (var index = 0; index < line.Length; index++)
		{
			char symbol = line[index];
			if (quote != '\0')
			{
				if (symbol == quote && (index == 0 || line[index - 1] != '\\'))
					quote = '\0';
				continue;
			}

			if (symbol is '\'' or '"')
				quote = symbol;
			else if (symbol == '#' && (index == 0 || char.IsWhiteSpace(line[index - 1])))
				return line[..index];
		}

		return line;
	}

	private sealed record Document
	{
		public List<Line> Lines { get; } = [];
	}

	private sealed record Line(int Number, int Indent, string Text);

	private sealed class Parser(Document document, TypeFactory factory)
	{
		private readonly Dictionary<string, KValue> _anchors = new(StringComparer.Ordinal);
		private readonly List<Line> _lines = document.Lines;
		private int _position;
		private int _depth;

		public KValue Parse()
		{
			if (_lines.Count == 0)
				return KValue.Nil;

			KValue value = ParseBlock(_lines[0].Indent);
			if (_position < _lines.Count)
				throw new FormatException($"строка {_lines[_position].Number}: лишний отступ");
			return value;
		}

		private KValue ParseBlock(int indent)
		{
			if (_position >= _lines.Count)
				return KValue.Nil;
			CheckDepth();
			KValue value = ParseBlockValue(indent);
			_depth--;
			return value;
		}

		private void CheckDepth()
		{
			if (++_depth > 256)
				throw new FormatException("Слишком глубокая вложенность YAML");
		}

		private KValue ParseBlockValue(int indent)
		{
			Line line = _lines[_position];
			if (IsSequenceItem(line.Text))
				return ParseSequence(indent);
			if (line.Text[0] is '[' or '{' or '!' or '&' or '*' or '\'' or '"' && FindColon(line.Text) < 0)
			{
				_position++;
				return ParseInline(line.Text, line.Number);
			}

			return ParseMapping(indent);
		}

		private KValue ParseSequence(int indent)
		{
			var list = new KList(factory.Prim(PrimKind.Object));
			while (_position < _lines.Count)
			{
				Line line = _lines[_position];
				if (line.Indent < indent)
					break;
				if (line.Indent != indent)
					throw new FormatException($"строка {line.Number}: неверный отступ");
				if (!IsSequenceItem(line.Text))
					break;

				string rest = line.Text.Length == 1 ? "" : line.Text[2..].TrimStart();
				_position++;
				var (anchor, tag, valueText) = TakeProperties(rest);
				if (valueText.Length == 0)
				{
					KValue nested = _position < _lines.Count && _lines[_position].Indent > indent
						? ParseBlock(_lines[_position].Indent)
						: KValue.Nil;
					Register(anchor, nested);
					list.Add(nested);
					continue;
				}

				int colon = FindColon(valueText);
				if (colon > 0 && !valueText.StartsWith('[') && !valueText.StartsWith('{') &&
					(colon + 1 == valueText.Length || valueText[colon + 1] == ' '))
				{
					// "- key: value" — элемент-словарь; остальные ключи идут с отступом.
					var item = new KDict(factory.Prim(PrimKind.Str), factory.Prim(PrimKind.Object));
					AddMappingEntry(item, valueText, indent + 2, line.Number, advance: false);
					while (_position < _lines.Count && _lines[_position].Indent > indent)
					{
						Line nested = _lines[_position];
						if (nested.Indent != indent + 2)
							throw new FormatException($"строка {nested.Number}: неверный отступ");
						AddMappingEntry(item, nested.Text, indent + 2, nested.Number, advance: true);
					}

					KValue value = KValue.Obj(item);
					Register(anchor, value);
					list.Add(value);
					continue;
				}

				KValue scalar = ParseValue(valueText, tag, line.Number);
				Register(anchor, scalar);
				list.Add(scalar);
			}

			return KValue.Obj(list);
		}

		private KValue ParseMapping(int indent)
		{
			var dict = new KDict(factory.Prim(PrimKind.Str), factory.Prim(PrimKind.Object));
			while (_position < _lines.Count)
			{
				Line line = _lines[_position];
				if (line.Indent < indent)
					break;
				if (line.Indent != indent)
					throw new FormatException($"строка {line.Number}: неверный отступ");
				if (IsSequenceItem(line.Text))
					break;
				AddMappingEntry(dict, line.Text, indent, line.Number, advance: true);
			}

			return KValue.Obj(dict);
		}

		private void AddMappingEntry(
			KDict dict,
			string text,
			int indent,
			int number,
			bool advance)
		{
			int colon = FindColon(text);
			if (colon <= 0)
				throw new FormatException($"строка {number}: ожидалось 'ключ: значение'");
			string key = Unquote(text[..colon].Trim());
			string rest = text[(colon + 1)..].Trim();
			if (advance)
				_position++;
			var (anchor, tag, valueText) = TakeProperties(rest);
			KValue value;
			if (valueText.Length == 0)
			{
				value = _position < _lines.Count && _lines[_position].Indent > indent
					? ParseBlock(_lines[_position].Indent)
					: KValue.Nil;
			}
			else
			{
				value = ParseValue(valueText, tag, number);
			}

			Register(anchor, value);
			dict.Set(KValue.Str(key), value);
		}

		private KValue ParseInline(string text, int number)
		{
			var (anchor, tag, body) = TakeProperties(text);
			KValue value = ParseValue(body, tag, number);
			Register(anchor, value);
			return value;
		}

		private KValue ParseValue(string text, string? tag, int number)
		{
			if (text.StartsWith('*'))
			{
				string name = text[1..].Trim();
				if (!_anchors.TryGetValue(name, out KValue anchored))
					throw new FormatException($"строка {number}: неизвестный анкор '*{name}'");
				return anchored;
			}

			CheckDepth();
			KValue value = ParseScalar(text, number);
			_depth--;
			return ApplyTag(value, text, tag, number);
		}

		private KValue ParseScalar(string text, int number)
		{
			if ((text.StartsWith('[') && !text.EndsWith(']')) ||
				(text.StartsWith('{') && !text.EndsWith('}')))
				throw new FormatException($"строка {number}: незакрытая коллекция");
			if (text.Length >= 2 && text[0] == '[' && text[^1] == ']')
			{
				var list = new KList(factory.Prim(PrimKind.Object));
				string inner = text[1..^1].Trim();
				if (inner.Length > 0)
					foreach (string part in SplitFlow(inner))
					{
						string item = part.Trim();
						if (item.Length > 0)
							list.Add(ParseInline(item, number));
					}

				return KValue.Obj(list);
			}

			if (text.Length >= 2 && text[0] == '{' && text[^1] == '}')
			{
				var dict = new KDict(factory.Prim(PrimKind.Str), factory.Prim(PrimKind.Object));
				string inner = text[1..^1].Trim();
				if (inner.Length > 0)
					foreach (string part in SplitFlow(inner))
					{
						string item = part.Trim();
						if (item.Length == 0)
							continue;
						int colon = FindColon(item);
						if (colon <= 0)
							throw new FormatException($"строка {number}: ожидалось 'ключ: значение' в flow-словаре");
						dict.Set(
							KValue.Str(Unquote(item[..colon].Trim())),
							ParseInline(item[(colon + 1)..].Trim(), number));
					}

				return KValue.Obj(dict);
			}

			if (text.Length >= 2 && text[0] == '\'' && text[^1] == '\'')
				return KValue.Str(text[1..^1].Replace("''", "'"));
			if (text.Length >= 2 && text[0] == '"' && text[^1] == '"')
				return KValue.Str(Unescape(text[1..^1]));

			return text switch
			{
				"null" or "Null" or "NULL" or "~" => KValue.Nil,
				"true" or "True" or "TRUE" => KValue.Bool(true),
				"false" or "False" or "FALSE" => KValue.Bool(false),
				_ => Number(text) ?? KValue.Str(text),
			};
		}

		private static KValue ApplyTag(KValue value, string text, string? tag, int number)
		{
			if (tag is null || !tag.StartsWith("!!", StringComparison.Ordinal))
				return value;

			string raw = text.Length >= 2 && text[0] == text[^1] && text[0] is '\'' or '"'
				? value.Kind == ValueKind.Str ? value.AsStr : text[1..^1]
				: text;
			switch (tag)
			{
				case "!!str":
					return KValue.Str(value.Kind == ValueKind.Str ? value.AsStr : raw);
				case "!!int":
					return Number(raw, integralOnly: true)
						?? throw new FormatException($"строка {number}: '{raw}' не является целым для тега !!int");
				case "!!float":
					return Number(raw) is { } numeric ? KValue.F64(numeric.AsF64)
						: throw new FormatException($"строка {number}: '{raw}' не является числом для тега !!float");
				case "!!bool":
					return raw.ToLowerInvariant() switch
					{
						"true" => KValue.Bool(true),
						"false" => KValue.Bool(false),
						_ => throw new FormatException($"строка {number}: '{raw}' не является bool для тега !!bool"),
					};
				case "!!null":
					return KValue.Nil;
				default:
					return value;
			}
		}

		private static KValue? Number(string text, bool integralOnly = false)
		{
			string value = text.Replace("_", "", StringComparison.Ordinal);
			if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
				long.TryParse(value[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out long hex))
				return KValue.I64(hex);
			if (value.StartsWith("0o", StringComparison.OrdinalIgnoreCase) &&
				TryParseBase(value[2..], 8, out long octal))
				return KValue.I64(octal);
			if (value.StartsWith("0b", StringComparison.OrdinalIgnoreCase) &&
				TryParseBase(value[2..], 2, out long binary))
				return KValue.I64(binary);
			if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long integer))
				return KValue.I64(integer);
			if (integralOnly)
				return null;
			return value switch
			{
				".inf" or "+.inf" => KValue.F64(double.PositiveInfinity),
				"-.inf" => KValue.F64(double.NegativeInfinity),
				".nan" or ".NaN" => KValue.F64(double.NaN),
				_ => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double real)
					? KValue.F64(real)
					: null,
			};
		}

		private void Register(string? anchor, KValue value)
		{
			if (anchor is not null)
				_anchors[anchor] = value;
		}

		private static (string? Anchor, string? Tag, string Text) TakeProperties(string text)
		{
			string? anchor = null;
			string? tag = null;
			string rest = text.TrimStart();
			while (rest.Length > 0)
			{
				if (rest[0] == '&')
				{
					int end = IndexOfWhitespace(rest);
					anchor = rest[1..end];
					rest = end < rest.Length ? rest[end..].TrimStart() : "";
					continue;
				}

				if (rest[0] == '!')
				{
					int end = IndexOfWhitespace(rest);
					tag = rest[..end];
					rest = end < rest.Length ? rest[end..].TrimStart() : "";
					continue;
				}

				break;
			}

			return (anchor, tag, rest);
		}

		private static int IndexOfWhitespace(string text)
		{
			for (var index = 0; index < text.Length; index++)
				if (char.IsWhiteSpace(text[index]))
					return index;
			return text.Length;
		}

		private static bool IsSequenceItem(string text) =>
			text == "-" || text.StartsWith("- ", StringComparison.Ordinal);

		private static int FindColon(string text)
		{
			char quote = '\0';
			var depth = 0;
			for (var index = 0; index < text.Length; index++)
			{
				char symbol = text[index];
				if (quote != '\0')
				{
					if (symbol == quote && (index == 0 || text[index - 1] != '\\'))
						quote = '\0';
					continue;
				}

				if (symbol is '\'' or '"')
					quote = symbol;
				else if (symbol is '[' or '{')
					depth++;
				else if (symbol is ']' or '}')
					depth--;
				else if (symbol == ':' && depth == 0)
					return index;
			}

			return -1;
		}

		private static List<string> SplitFlow(string text)
		{
			var parts = new List<string>();
			var current = new StringBuilder();
			char quote = '\0';
			var depth = 0;
			foreach (char symbol in text)
			{
				if (quote != '\0')
				{
					current.Append(symbol);
					if (symbol == quote && (current.Length < 2 || current[^2] != '\\'))
						quote = '\0';
					continue;
				}

				if (symbol is '\'' or '"')
					quote = symbol;
				else if (symbol is '[' or '{')
					depth++;
				else if (symbol is ']' or '}')
					depth--;
				else if (symbol == ',' && depth == 0)
				{
					parts.Add(current.ToString().Trim());
					current.Clear();
					continue;
				}

				current.Append(symbol);
			}

			if (depth != 0 || quote != '\0')
				throw new FormatException("Незакрытая коллекция или строка");
			parts.Add(current.ToString().Trim());
			return parts;
		}

		private static string Unquote(string text) =>
			text.Length >= 2 && text[0] == text[^1] && text[0] is '\'' or '"'
				? text[1..^1]
				: text;

		private static string Unescape(string text)
		{
			var builder = new StringBuilder(text.Length);
			for (var index = 0; index < text.Length; index++)
			{
				char symbol = text[index];
				if (symbol != '\\' || index + 1 >= text.Length)
				{
					builder.Append(symbol);
					continue;
				}

				switch (text[++index])
				{
					case 'n': builder.Append('\n'); break;
					case 't': builder.Append('\t'); break;
					case 'r': builder.Append('\r'); break;
					case '"': builder.Append('"'); break;
					case '\\': builder.Append('\\'); break;
					case '0': builder.Append('\0'); break;
					case 'a': builder.Append('\a'); break;
					case 'b': builder.Append('\b'); break;
					case 'f': builder.Append('\f'); break;
					case 'v': builder.Append('\v'); break;
					case 'e': builder.Append('\u001b'); break;
					case 'u' when index + 4 < text.Length &&
						int.TryParse(text[(index + 1)..(index + 5)], NumberStyles.HexNumber,
							CultureInfo.InvariantCulture, out int code):
						builder.Append((char)code);
						index += 4;
						break;
					case 'U' when index + 8 < text.Length &&
						int.TryParse(text[(index + 1)..(index + 9)], NumberStyles.HexNumber,
							CultureInfo.InvariantCulture, out int wide):
						if (!Rune.IsValid(wide))
							throw new FormatException("Недопустимый код Unicode");
						builder.Append(char.ConvertFromUtf32(wide));
						index += 8;
						break;
					default: builder.Append(text[index]); break;
				}
			}

			return builder.ToString();
		}

		private static bool TryParseBase(string text, int radix, out long value)
		{
			value = 0;
			if (text.Length == 0)
				return false;
			foreach (char symbol in text)
			{
				int digit = symbol switch
				{
					>= '0' and <= '9' => symbol - '0',
					>= 'a' and <= 'f' => symbol - 'a' + 10,
					>= 'A' and <= 'F' => symbol - 'A' + 10,
					_ => -1,
				};
				if (digit < 0 || digit >= radix)
					return false;
				value = value * radix + digit;
			}

			return true;
		}
	}
}
