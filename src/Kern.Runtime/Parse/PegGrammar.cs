namespace Kern.Runtime.Parse;

/// <summary>Правила PEG неизменяемы после разбора. Состояние поиска принадлежит одному запуску.</summary>
internal sealed class PegGrammar
{
	private delegate int Pattern(Cursor cursor, int pos);
	private readonly Dictionary<string, Pattern> _rules = new(StringComparer.Ordinal);
	private readonly string _entry;

	internal PegGrammar(string source)
	{
		var references = new HashSet<string>();
		var reader = new Reader(source, references);
		_entry = reader.Name();
		string name = _entry;
		while (true)
		{
			reader.Expect("<-");
			if (!_rules.TryAdd(name, reader.Choice(0)))
				throw new FormatException($"PEG: повторное правило '{name}'");
			reader.Take(";");
			if (reader.End) break;
			name = reader.Name();
		}
		foreach (string reference in references)
			if (!_rules.ContainsKey(reference))
				throw new FormatException($"PEG: неизвестное правило '{reference}'");
	}

	internal int Run(string text, int start)
	{
		if ((uint)start > (uint)text.Length)
			throw new FormatException($"PEG: позиция вне текста: {start}");
		var cursor = new Cursor(text, _rules);
		int end = cursor.Call(_entry, start);
		if (end < 0)
			throw new FormatException($"PEG: нет совпадения с позиции {start}, проверено до {cursor.Farthest}");
		return end;
	}

	private sealed class Cursor(string text, Dictionary<string, Pattern> rules)
	{
		private readonly Dictionary<(string, int), int> _memo = [];
		private int _depth;
		private int _steps;
		internal string Text => text;
		internal int Farthest { get; private set; }

		internal void Visit(int pos)
		{
			Farthest = System.Math.Max(Farthest, pos);
			if (++_steps > 4_000_000)
				throw new FormatException("PEG: превышен предел шагов разбора");
		}

		internal int Call(string name, int pos)
		{
			if (_memo.TryGetValue((name, pos), out int cached))
				return cached == -2 ? throw new FormatException($"PEG: левая рекурсия '{name}' в позиции {pos}") : cached;
			if (++_depth > 128 || _memo.Count >= 250_000)
				throw new FormatException("PEG: превышен предел вложенности или числа вызовов");
			_memo[(name, pos)] = -2;
			int result = rules[name](this, pos);
			_depth--;
			return _memo[(name, pos)] = result;
		}
	}

	private sealed class Reader(string source, HashSet<string> references)
	{
		private int _at;
		private char Peek => _at < source.Length ? source[_at] : '\0';
		internal bool End { get { Skip(); return _at == source.Length; } }
		private FormatException Error(string message) => new($"PEG: {message} в позиции {_at}");

		private void Skip()
		{
			while (char.IsWhiteSpace(Peek) || Peek == '#')
			{
				if (Peek == '#')
					while (_at < source.Length && Peek != '\n') _at++;
				else _at++;
			}
		}

		internal bool Take(string token)
		{
			Skip();
			if (!source.AsSpan(_at).StartsWith(token, StringComparison.Ordinal)) return false;
			_at += token.Length;
			return true;
		}

		internal void Expect(string token)
		{
			if (!Take(token)) throw Error($"ожидалось '{token}'");
		}

		internal string Name()
		{
			Skip();
			int start = _at;
			if (!char.IsLetter(Peek) && Peek != '_') throw Error("ожидалось имя");
			while (char.IsLetterOrDigit(Peek) || Peek == '_') _at++;
			return source[start.._at];
		}

		internal Pattern Choice(int depth)
		{
			if (depth > 32) throw Error("слишком много вложенных групп");
			List<Pattern> alternatives = [];
			do
			{
				List<Pattern> parts = [];
				while (!End && Peek is not ('/' or ')' or ';'))
				{
					if (char.IsLetter(Peek) || Peek == '_')
					{
						int saved = _at;
						Name();
						bool nextRule = Take("<-");
						_at = saved;
						if (nextRule) break;
					}
					parts.Add(Term(depth));
				}
				if (parts.Count == 0) throw Error("ожидалось выражение");
				alternatives.Add((cursor, pos) =>
				{
					foreach (Pattern part in parts)
					{
						cursor.Visit(pos);
						pos = part(cursor, pos);
						if (pos < 0) break;
					}
					return pos;
				});
			} while (Take("/"));
			return (cursor, pos) =>
			{
				foreach (Pattern pattern in alternatives)
				{
					int end = pattern(cursor, pos);
					if (end >= 0) return end;
				}
				return -1;
			};
		}

		private Pattern Term(int depth)
		{
			bool negative = Take("!");
			bool test = negative || Take("&");
			Pattern item = Atom(depth);
			Pattern pattern = item;
			if (Take("?"))
				pattern = (c, p) => System.Math.Max(p, item(c, p));
			else
			{
				bool plus = Take("+");
				if (plus || Take("*"))
					pattern = (c, p) =>
					{
						int start = p;
						while (true)
						{
							c.Visit(p);
							int next = item(c, p);
							if (next < 0) return plus && p == start ? -1 : p;
							if (next == p) throw new FormatException($"PEG: пустое повторение в позиции {p}");
							p = next;
						}
					};
			}
			return test ? (c, p) => (pattern(c, p) < 0) == negative ? p : -1 : pattern;
		}

		private Pattern Atom(int depth)
		{
			if (Take("("))
			{
				Pattern inner = Choice(depth + 1);
				Expect(")");
				return inner;
			}
			if (Take(".")) return (c, p) => p < c.Text.Length ? p + 1 : -1;
			if (Take("["))
			{
				List<(char Low, char High)> ranges = [];
				while (Peek != ']')
				{
					char low = Character(), high = low;
					if (Peek == '-' && _at + 1 < source.Length && source[_at + 1] != ']')
					{
						_at++;
						high = Character();
						if (low > high) throw Error("неверный диапазон");
					}
					ranges.Add((low, high));
				}
				if (ranges.Count == 0) throw Error("пустой класс символов");
				_at++;
				return (c, p) =>
				{
					if (p >= c.Text.Length) return -1;
					foreach (var (low, high) in ranges)
						if (c.Text[p] >= low && c.Text[p] <= high) return p + 1;
					return -1;
				};
			}
			if (Peek is '"' or '\'')
			{
				char quote = source[_at++];
				var value = new System.Text.StringBuilder();
				while (Peek != quote) value.Append(Character());
				_at++;
				string literal = value.ToString();
				return (c, p) => c.Text.AsSpan(p).StartsWith(literal, StringComparison.Ordinal) ? p + literal.Length : -1;
			}
			string name = Name();
			references.Add(name);
			return (c, p) => c.Call(name, p);
		}

		private char Character()
		{
			if (_at == source.Length) throw Error("ожидался символ");
			char ch = source[_at++];
			if (ch != '\\') return ch;
			if (_at == source.Length) throw Error("оборванная escape-последовательность");
			return source[_at++] switch { 'n' => '\n', 't' => '\t', 'r' => '\r', var c => c };
		}
	}
}
