using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Cli.Debug;

/// <summary>
/// Паттерны и <c>match</c> для отладочных выражений: литералы (включая диапазоны), <c>_</c>,
/// связывание имени, типовые паттерны (в том числе по короткому имени типа), варианты
/// union/unit и структурные паттерны, списки с <c>..rest</c>, guards и or-паттерны.
/// Ветви и их тела вычисляются в дочернем вычислителе с областью привязок.
/// </summary>
internal static partial class DebugExpression
{
	private sealed partial class Evaluator
	{
		private delegate bool PatternMatch(KValue value, Dictionary<string, KValue> bindings);

		private KValue ParseMatch()
		{
			SkipSpaces();
			bool targetless = !AtEnd && text[_position] == '{';
			KValue subject = targetless ? KValue.None : ParseExpression();
			Expect("{");
			KValue result = KValue.Nil;
			var matched = false;
			while (true)
			{
				SkipBranchSeparator();
				if (TryTake("}"))
					break;

				if (targetless)
				{
					string condition = CaptureUntilArrow();
					CapturedBody body = CaptureBody("ветку match");
					if (!matched && (condition.Trim() == "_" || EvaluateGuard(condition, null)))
					{
						result = EvaluateText(body.Text, pause, _scope, body.IsBlock);
						matched = true;
					}
					continue;
				}

				PatternMatch pattern = ParsePattern();
				string? guard = null;
				int saved = _position;
				if (TryTake("if") && GuardBoundary())
				{
					guard = CaptureUntilArrow();
				}
				else
				{
					_position = saved;
					if (TryTake(":"))
						guard = CaptureUntilArrow();
					else
						Expect("=>");
				}
				CapturedBody branch = CaptureBody("ветку match");
				if (matched)
					continue;

				var bindings = new Dictionary<string, KValue>(StringComparer.Ordinal);
				if (!pattern(subject, bindings) || (guard is not null && !EvaluateGuard(guard, bindings)))
					continue;
				result = EvaluateText(branch.Text, pause, new Scope(bindings, _scope), branch.IsBlock);
				matched = true;
			}

			if (!matched)
				throw new FormatException("match: ни одна ветвь не совпала");
			return result;
		}

		private bool GuardBoundary() => AtEnd || char.IsWhiteSpace(text[_position]) || text[_position] == '(';

		private bool EvaluateGuard(string guard, Dictionary<string, KValue>? bindings) =>
			Truthy(EvaluateText(
				guard,
				pause,
				bindings is null ? _scope : new Scope(bindings, _scope),
				block: false));

		private PatternMatch ParsePattern()
		{
			var alternatives = new List<PatternMatch> { ParsePrimaryPattern() };
			while (TryTake("|"))
				alternatives.Add(ParsePrimaryPattern());
			if (alternatives.Count == 1)
				return alternatives[0];
			return (value, bindings) =>
			{
				foreach (PatternMatch alternative in alternatives)
				{
					var local = new Dictionary<string, KValue>(bindings, StringComparer.Ordinal);
					if (!alternative(value, local))
						continue;
					foreach (KeyValuePair<string, KValue> pair in local)
						bindings[pair.Key] = pair.Value;
					return true;
				}
				return false;
			};
		}

		private PatternMatch ParsePrimaryPattern()
		{
			SkipSpaces();
			if (AtEnd)
				throw new FormatException("ожидался паттерн match");

			char symbol = text[_position];
			if (symbol == '[')
				return ParseListPattern();
			if (symbol == '(')
				return ParseTuplePattern();
			if (symbol == '"')
				return Literal(KValue.Str(ParseString()));
			if (symbol == '\'')
				return ParseCharPattern();
			if (symbol == '_')
			{
				ParseIdentifier();
				return static (_, _) => true;
			}
			if (symbol == '-' || char.IsDigit(symbol))
				return ParseNumberPattern();

			string name = ParseIdentifier();
			if (name.Length == 0)
				throw new FormatException("ожидался паттерн match");
			switch (name)
			{
				case "nil":
					return static (value, _) => value.IsNil;
				case "true":
					return Literal(KValue.Bool(true));
				case "false":
					return Literal(KValue.Bool(false));
				case "var":
				{
					string binding = ParseIdentifier();
					if (binding.Length == 0)
						throw new FormatException("ожидалось имя после 'var'");
					return binding == "_" ? static (_, _) => true : Bind(binding);
				}
			}

			if (IsKnownTypeName(name) || PeekSymbol('(') || PeekSymbol('{'))
				return ParseTypePattern(name);
			return Bind(name);
		}

		private PatternMatch ParseTypePattern(string name)
		{
			SkipSpaces();
			if (!AtEnd && text[_position] == '(')
				return ParseConstructorPattern(name);
			if (!AtEnd && text[_position] == '{')
				return ParseStructuralPattern(name);
			string? binding = TryBinding();
			return (value, bindings) =>
			{
				if (!MatchesTypeName(value, name))
					return false;
				if (binding is not null)
					bindings[binding] = value;
				return true;
			};
		}

		/// <summary>
		/// Паттерн кортежа <c>(p1, p2, …)</c>: та же арность, элементы проверяются по порядку.
		/// Одиночный паттерн в скобках — это обычная группировка, а не кортеж из одного элемента.
		/// </summary>
		private PatternMatch ParseTuplePattern()
		{
			Expect("(");
			SkipSpaces();
			if (TryTake(")"))
				throw new FormatException("кортежный паттерн не может быть пустым");
			var elements = new List<PatternMatch> { ParsePattern() };
			if (TryTake(")"))
				return elements[0];
			Expect(",");
			while (true)
			{
				if (TryTake(")"))
					break;
				elements.Add(ParsePattern());
				if (TryTake(")"))
					break;
				Expect(",");
			}

			return (value, bindings) =>
			{
				if (value.Ref is not KTuple tuple || tuple.Count != elements.Count)
					return false;
				for (var index = 0; index < elements.Count; index++)
					if (!elements[index](tuple[index], bindings))
						return false;
				return true;
			};
		}

		private PatternMatch ParseConstructorPattern(string name)
		{
			Expect("(");
			var positional = new List<PatternMatch>();
			var named = new List<(string Name, PatternMatch Pattern)>();
			bool namedMode = IsNamedField();
			var hasRest = false;
			SkipSpaces();
			if (!TryTake(")"))
			{
				while (true)
				{
					SkipSpaces();
					if (TryTake(".."))
					{
						hasRest = true;
						Expect(")");
						break;
					}
					if (namedMode)
					{
						string field = ParseIdentifier();
						if (field.Length == 0)
							throw new FormatException("ожидалось имя поля в паттерне");
						Expect(":");
						named.Add((field, ParsePattern()));
					}
					else
					{
						positional.Add(ParsePattern());
					}
					if (TryTake(")"))
						break;
					Expect(",");
				}
			}

			return (value, bindings) =>
			{
				if (value.Ref is not KObject instance || !MatchesObjectType(instance, name))
					return false;
				if (namedMode)
				{
					foreach ((string field, PatternMatch pattern) in named)
					{
						int slot = FieldSlot(instance, field);
						if (slot < 0 || !pattern(instance.GetField(slot), bindings))
							return false;
					}
					return true;
				}
				if (hasRest ? instance.FieldCount < positional.Count : instance.FieldCount != positional.Count)
					return false;
				for (var index = 0; index < positional.Count; index++)
					if (!positional[index](instance.GetField(index), bindings))
						return false;
				return true;
			};
		}

		private PatternMatch ParseStructuralPattern(string name)
		{
			Expect("{");
			var named = new List<(string Name, PatternMatch Pattern)>();
			SkipSpaces();
			if (!TryTake("}"))
			{
				while (true)
				{
					SkipSpaces();
					if (TryTake(".."))
					{
						Expect("}");
						break;
					}
					string field = ParseIdentifier();
					if (field.Length == 0)
						throw new FormatException("ожидалось имя поля в структурном паттерне");
					Expect(":");
					named.Add((field, ParsePattern()));
					if (TryTake("}"))
						break;
					Expect(",");
				}
			}

			return (value, bindings) =>
			{
				if (value.Ref is not KObject instance || !MatchesObjectType(instance, name))
					return false;
				foreach ((string field, PatternMatch pattern) in named)
				{
					int slot = FieldSlot(instance, field);
					if (slot < 0 || !pattern(instance.GetField(slot), bindings))
						return false;
				}
				return true;
			};
		}

		private PatternMatch ParseListPattern()
		{
			Expect("[");
			var before = new List<PatternMatch>();
			var after = new List<PatternMatch>();
			var hasRest = false;
			string? restName = null;
			SkipSpaces();
			if (!TryTake("]"))
			{
				while (true)
				{
					SkipSpaces();
					if (TryTake(".."))
					{
						hasRest = true;
						restName = TryBinding();
						if (TryTake("]"))
							break;
						Expect(",");
						continue;
					}
					(hasRest ? after : before).Add(ParsePattern());
					if (TryTake("]"))
						break;
					Expect(",");
				}
			}

			return (value, bindings) =>
			{
				IReadOnlyList<KValue> items;
				switch (value.Ref)
				{
					case KList list:
						items = list.Items;
						break;
					case KArray array:
						items = array.Items.ToArray();
						break;
					default:
						return false;
				}
				int required = before.Count + after.Count;
				if (hasRest ? items.Count < required : items.Count != required)
					return false;
				for (var index = 0; index < before.Count; index++)
					if (!before[index](items[index], bindings))
						return false;
				for (var index = 0; index < after.Count; index++)
					if (!after[index](items[items.Count - after.Count + index], bindings))
						return false;
				if (restName is not null)
				{
					var middle = new List<KValue>();
					for (int index = before.Count; index < items.Count - after.Count; index++)
						middle.Add(items[index]);
					bindings[restName] = value.Ref switch
					{
						KList list => KValue.Obj(new KList(list.ElementType, middle)),
						KArray array => KValue.Obj(new KList(array.ElementType, middle)),
						_ => KValue.Nil,
					};
				}
				return true;
			};
		}

		private PatternMatch ParseNumberPattern()
		{
			bool negative = TryTake("-");
			KValue low = ParseNumber();
			if (negative)
				low = Negate(low);
			if (TryTake("..="))
				return Range(low, ParseNumberBound(), inclusive: true);
			if (TryTake(".."))
				return Range(low, ParseNumberBound(), inclusive: false);
			return Literal(low);
		}

		private KValue ParseNumberBound()
		{
			bool negative = TryTake("-");
			KValue value = ParseNumber();
			return negative ? Negate(value) : value;
		}

		private static KValue Negate(KValue value) =>
			IsInteger(value) ? KValue.I64(-Integer(value)) : KValue.F64(-Real(value));

		private PatternMatch ParseCharPattern()
		{
			KValue low = ParseChar();
			if (TryTake("..="))
				return Range(low, ParseChar(), inclusive: true);
			if (TryTake(".."))
				return Range(low, ParseChar(), inclusive: false);
			return Literal(low);
		}

		private static PatternMatch Range(KValue low, KValue high, bool inclusive)
		{
			bool characters = low.Kind == ValueKind.Char && high.Kind == ValueKind.Char;
			if (!characters && !(IsNumeric(low) && IsNumeric(high)))
				throw new FormatException("границы диапазона должны быть числами или char");
			return (value, _) =>
			{
				if (characters ? value.Kind != ValueKind.Char : !IsNumeric(value))
					return false;
				return Compare(value, low) >= 0 &&
					(inclusive ? Compare(value, high) <= 0 : Compare(value, high) < 0);
			};
		}

		private static PatternMatch Literal(KValue expected) => (value, _) => Equal(value, expected);

		private static PatternMatch Bind(string name) => (value, bindings) =>
		{
			bindings[name] = value;
			return true;
		};

		private bool PeekSymbol(char expected)
		{
			SkipSpaces();
			return !AtEnd && text[_position] == expected;
		}

		private bool IsNamedField()
		{
			int saved = _position;
			SkipSpaces();
			if (AtEnd || !(char.IsLetter(text[_position]) || text[_position] is '_' or '$'))
				return false;
			ParseIdentifier();
			SkipSpaces();
			bool named = !AtEnd && text[_position] == ':';
			_position = saved;
			return named;
		}

		private string? TryBinding()
		{
			int saved = _position;
			SkipSpaces();
			if (AtEnd || !(char.IsLetter(text[_position]) || text[_position] is '_' or '$'))
				return null;
			string name = ParseIdentifier();
			if (name is "if" or "var")
			{
				_position = saved;
				return null;
			}
			return name == "_" ? null : name;
		}

		private bool IsKnownTypeName(string name)
		{
			if (PrimitiveKind(name) is not null)
				return true;
			if (pause.Interpreter is not { } interpreter)
				return false;
			return interpreter.Module.TypePool.Any(definition =>
				string.Equals(definition.Name, name, StringComparison.Ordinal) ||
				string.Equals(definition.FullName, name, StringComparison.Ordinal));
		}

		private bool MatchesTypeName(KValue value, string name)
		{
			if (name == "object")
				return true;
			if (PrimitiveKind(name) is { } kind)
				return value.Kind == kind;
			return value.Ref is KObject instance && MatchesObjectType(instance, name);
		}

		private bool MatchesObjectType(KObject instance, string name)
		{
			if (pause.Interpreter is not { } interpreter)
				return false;
			foreach (TypeDef definition in Chain(interpreter, instance.Type.Definition))
				if (string.Equals(definition.Name, name, StringComparison.Ordinal) ||
					string.Equals(definition.FullName, name, StringComparison.Ordinal))
					return true;
			return false;
		}

		private int FieldSlot(KObject instance, string name)
		{
			Interpreter interpreter = Interpreter();
			foreach (TypeDef definition in Chain(interpreter, instance.Type.Definition))
				foreach (FieldDef field in definition.Fields)
					if (string.Equals(field.Name, name, StringComparison.Ordinal))
						return field.Slot;
			return -1;
		}

		private static ValueKind? PrimitiveKind(string name) => name switch
		{
			"bool" => ValueKind.Bool,
			"char" => ValueKind.Char,
			"str" => ValueKind.Str,
			"i8" => ValueKind.I8,
			"i16" => ValueKind.I16,
			"i32" => ValueKind.I32,
			"i64" => ValueKind.I64,
			"u8" => ValueKind.U8,
			"u16" => ValueKind.U16,
			"u32" => ValueKind.U32,
			"u64" => ValueKind.U64,
			"f16" => ValueKind.F16,
			"f32" => ValueKind.F32,
			"f64" => ValueKind.F64,
			_ => null,
		};

		private string CaptureUntilArrow()
		{
			SkipSpaces();
			int start = _position;
			var depth = 0;
			while (!AtEnd)
			{
				char symbol = text[_position];
				if (symbol is '"' or '\'')
				{
					SkipQuoted(symbol);
					continue;
				}
				if (symbol is '(' or '[' or '{')
				{
					depth++;
					_position++;
					continue;
				}
				if (symbol is ')' or ']' or '}')
				{
					if (depth == 0)
						break;
					depth--;
					_position++;
					continue;
				}
				if (depth == 0 && symbol == '=' && _position + 1 < text.Length && text[_position + 1] == '>')
				{
					string captured = text[start.._position].Trim();
					_position += 2;
					if (captured.Length == 0)
						throw new FormatException("ожидалось условие перед '=>'");
					return captured;
				}
				_position++;
			}
			throw new FormatException("ожидался '=>'");
		}

		private void SkipBranchSeparator()
		{
			while (!AtEnd && (char.IsWhiteSpace(text[_position]) || text[_position] == ';'))
				_position++;
		}

		private CapturedBody CaptureBody(string what)
		{
			SkipSpaces();
			if (AtEnd)
				throw new FormatException($"ожидалось {what}");
			if (text[_position] == '{')
				return CaptureBlock();

			int start = _position;
			var nesting = 0;
			while (!AtEnd)
			{
				char symbol = text[_position];
				if (symbol is '"' or '\'')
				{
					SkipQuoted(symbol);
					continue;
				}
				if (symbol is '(' or '[' or '{')
				{
					nesting++;
					_position++;
					continue;
				}
				if (symbol is ')' or ']' or '}')
				{
					if (nesting == 0)
						break;
					nesting--;
					_position++;
					continue;
				}
				if (nesting == 0 && symbol is (',' or ';' or '\n'))
					break;
				_position++;
			}

			string captured = text[start.._position].Trim();
			if (captured.Length == 0)
				throw new FormatException($"ожидалось {what}");
			return new CapturedBody(captured, false);
		}

		private CapturedBody CaptureBlock()
		{
			int start = _position + 1;
			var depth = 0;
			while (!AtEnd)
			{
				char symbol = text[_position];
				if (symbol is '"' or '\'')
				{
					SkipQuoted(symbol);
					continue;
				}
				if (symbol == '{')
					depth++;
				else if (symbol == '}')
				{
					depth--;
					if (depth == 0)
					{
						string inner = text[start.._position];
						_position++;
						return new CapturedBody(inner, true);
					}
				}
				_position++;
			}
			throw new FormatException("не закрыт блок");
		}

		private void SkipQuoted(char quote)
		{
			_position++;
			while (!AtEnd)
			{
				char symbol = text[_position++];
				if (symbol == '\\')
				{
					if (!AtEnd)
						_position++;
					continue;
				}
				if (symbol == quote)
					return;
			}
			throw new FormatException("не закрыта строка");
		}
	}

	private sealed record CapturedBody(string Text, bool IsBlock);
}
