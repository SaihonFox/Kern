using System.Globalization;
using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Cli.Debug;

/// <summary>
/// Вычислитель отладочных выражений (docs/DEBUGGER.md): литералы (включая списки),
/// локальные имена, арифметика/сравнения/логика, поля, индексы, вызовы функций/методов,
/// создание <c>type</c>/<c>unit</c> по короткому имени, <c>match</c> и лямбды.
/// Полноценный Kern-компилятор в контексте кадра недоступен, поэтому выражения разбирает
/// этот упрощённый вычислитель: тела лямбд и ветвей <c>match</c> — выражения (или блок из
/// выражений), без инструкций, циклов и возврата.
/// </summary>
internal static partial class DebugExpression
{
	/// <summary>Имена, связанные лямбдой или ветвью <c>match</c>; поиск идёт по цепочке.</summary>
	private sealed class Scope
	{
		private readonly IReadOnlyDictionary<string, KValue> _values;
		private readonly Scope? _parent;

		public Scope(IReadOnlyDictionary<string, KValue> values, Scope? parent)
		{
			_values = values;
			_parent = parent;
		}

		public bool TryGet(string name, out KValue value)
		{
			for (Scope? scope = this; scope is not null; scope = scope._parent)
			{
				if (scope._values.TryGetValue(name, out KValue found))
				{
					value = found;
					return true;
				}
			}

			value = KValue.Nil;
			return false;
		}
	}

	public static bool TryEvaluate(
		string text,
		DebugPauseInfo pause,
		out KValue value,
		out string? error)
	{
		value = KValue.Nil;
		error = null;
		var evaluator = new Evaluator(text, pause);
		try
		{
			value = evaluator.ParseExpression();
			if (!evaluator.AtEnd)
				throw new FormatException($"лишний текст '{evaluator.Rest}'");
			return true;
		}
		catch (FormatException exception)
		{
			error = exception.Message;
			return false;
		}
		catch (KernPanic exception)
		{
			error = exception.Message;
			return false;
		}
		catch (InvalidOperationException exception)
		{
			error = exception.Message;
			return false;
		}
	}

	private sealed partial class Evaluator(string text, DebugPauseInfo pause, Scope? scope = null)
	{
		private readonly Scope? _scope = scope;

		private int _position;

		public bool AtEnd => _position >= text.Length;

		public string Rest => text[_position..].Trim();

		public KValue ParseExpression() => ParseOr();

		private KValue ParseOr()
		{
			KValue left = ParseAnd();
			while (TryTake("||"))
			{
				KValue right = ParseAnd();
				left = KValue.Bool(Truthy(left) || Truthy(right));
			}
			return left;
		}

		private KValue ParseAnd()
		{
			KValue left = ParseEquality();
			while (TryTake("&&"))
			{
				KValue right = ParseEquality();
				left = KValue.Bool(Truthy(left) && Truthy(right));
			}
			return left;
		}

		private KValue ParseEquality()
		{
			KValue left = ParseComparison();
			while (true)
			{
				if (TryTake("=="))
					left = KValue.Bool(Equal(left, ParseComparison()));
				else if (TryTake("!="))
					left = KValue.Bool(!Equal(left, ParseComparison()));
				else
					return left;
			}
		}

		private KValue ParseComparison()
		{
			KValue left = ParseAdditive();
			while (true)
			{
				if (TryTake("<="))
					left = KValue.Bool(Compare(left, ParseAdditive()) <= 0);
				else if (TryTake(">="))
					left = KValue.Bool(Compare(left, ParseAdditive()) >= 0);
				else if (TryTake("<"))
					left = KValue.Bool(Compare(left, ParseAdditive()) < 0);
				else if (TryTake(">"))
					left = KValue.Bool(Compare(left, ParseAdditive()) > 0);
				else
					return left;
			}
		}

		private KValue ParseAdditive()
		{
			KValue left = ParseMultiplicative();
			while (true)
			{
				if (TryTake("+"))
				{
					KValue right = ParseMultiplicative();
					left = left.Kind == ValueKind.Str && right.Kind == ValueKind.Str
						? KValue.Str(left.AsStr + right.AsStr)
						: Numeric(left, right, static (a, b) => a + b, static (a, b) => a + b);
				}
				else if (TryTake("-"))
					left = Numeric(left, ParseMultiplicative(), static (a, b) => a - b, static (a, b) => a - b);
				else
					return left;
			}
		}

		private KValue ParseMultiplicative()
		{
			KValue left = ParseUnary();
			while (true)
			{
				if (TryTake("*"))
					left = Numeric(left, ParseUnary(), static (a, b) => a * b, static (a, b) => a * b);
				else if (TryTake("/"))
					left = Numeric(left, ParseUnary(), Divide, static (a, b) => a / b);
				else if (TryTake("%"))
					left = Numeric(left, ParseUnary(), Modulo, static (a, b) => a % b);
				else
					return left;
			}
		}

		private KValue ParseUnary()
		{
			if (TryTake("!"))
				return KValue.Bool(!Truthy(ParseUnary()));
			if (TryTake("-"))
			{
				KValue value = ParseUnary();
				return IsInteger(value) ? KValue.I64(-Integer(value)) : KValue.F64(-Real(value));
			}
			return ParsePostfix();
		}

		private KValue ParsePostfix()
		{
			KValue value = ParsePrimary();
			while (true)
			{
				if (TryTake("."))
				{
					string name = ParseIdentifier();
					if (name.Length == 0)
						throw new FormatException("ожидалось имя поля или метода после '.'");
					if (TryTake("("))
						value = CallMethod(value, name, ParseArguments());
					else
						value = ReadMember(value, name);
					continue;
				}

				if (TryTake("["))
				{
					KValue index = ParseExpression();
					Expect("]");
					value = Index(value, index);
					continue;
				}

				return value;
			}
		}

		private KValue ParsePrimary()
		{
			SkipSpaces();
			if (TryTake("("))
			{
				KValue value = ParseExpression();
				Expect(")");
				return value;
			}

			if (TryTake("["))
				return ParseList();
			if (!AtEnd && text[_position] == '"')
				return KValue.Str(ParseString());
			if (!AtEnd && text[_position] == '\'')
				return ParseChar();
			if (!AtEnd && char.IsDigit(text[_position]))
				return ParseNumber();

			string name = ParseIdentifier();
			if (name.Length == 0)
				throw new FormatException("ожидалось значение или имя");
			if (name is "true" or "false")
				return KValue.Bool(name == "true");
			if (name == "nil")
				return KValue.Nil;
			if (name == "fun")
				return ParseLambda();
			if (name == "match")
				return ParseMatch();
			if (TryTake("("))
				return CallOrConstruct(name, ParseArguments());
			return Lookup(name);
		}

		private KValue ParseList()
		{
			var items = new List<KValue>();
			if (TryTake("]"))
				return KValue.Obj(new KList(null, items));
			while (true)
			{
				items.Add(ParseExpression());
				if (TryTake("]"))
					return KValue.Obj(new KList(null, items));
				Expect(",");
			}
		}

		private List<KValue> ParseArguments()
		{
			var arguments = new List<KValue>();
			if (TryTake(")"))
				return arguments;
			while (true)
			{
				arguments.Add(ParseExpression());
				if (TryTake(")"))
					return arguments;
				Expect(",");
			}
		}

		private KValue Lookup(string name)
		{
			if (_scope is not null && _scope.TryGet(name, out KValue bound))
				return bound;
			for (var slot = 0; slot < pause.LocalNames.Count; slot++)
				if (string.Equals(pause.LocalNames[slot], name, StringComparison.Ordinal) &&
					slot < pause.Locals.Count)
					return pause.Locals[slot];
			if (name.StartsWith("param", StringComparison.Ordinal) &&
				int.TryParse(name[5..], out int parameter) &&
				parameter >= 0 && parameter < pause.ParamCount && parameter < pause.Locals.Count &&
				(parameter >= pause.LocalNames.Count || pause.LocalNames[parameter].Length == 0))
				return pause.Locals[parameter];
			throw new FormatException($"нет локальной переменной '{name}'");
		}

		private KValue CallOrConstruct(string name, List<KValue> arguments)
		{
			Interpreter interpreter = Interpreter();
			foreach (FunctionDef function in interpreter.Module.FunctionPool)
			{
				if (function.OwnerType >= 0 || function.Name != name || function.ParamCount != arguments.Count)
					continue;
				if (function.IsNative)
					return CallNative(interpreter, function, receiver: null, arguments);
				return interpreter.RunValue(KValue.Obj(function), [.. arguments]);
			}

			TypeDef? definition = interpreter.Module.TypePool.FirstOrDefault(candidate => candidate.Name == name);
			if (definition is null)
				throw new FormatException($"нет функции или типа '{name}' с {arguments.Count} аргументами");
			if (definition.Kind == TypeDefKind.Union)
				throw new FormatException($"создание union-типа '{name}' в отладочном выражении не поддержано");
			if (definition.GenericParams.Count > 0)
				throw new FormatException($"создание generic-типа '{name}' в отладочном выражении не поддержано");

			KClassType objectType = interpreter.Types.Named(definition);
			KValue[] fields = new KValue[definition.Fields.Count];
			Array.Fill(fields, KValue.None);
			var instance = new KObject(
				objectType,
				fields,
				definition.Kind is TypeDefKind.Unit or TypeDefKind.ImmutableUnit);

			foreach (int index in definition.Ctors)
			{
				FunctionDef constructor = interpreter.Module.FunctionPool[index];
				if (constructor.ParamCount != arguments.Count + 1)
					continue;
				if (constructor.IsNative)
					throw new FormatException($"вызов нативного конструктора '{name}' не поддержан");
				KValue[] call = new KValue[arguments.Count + 1];
				call[0] = KValue.Obj(instance);
				for (var position = 0; position < arguments.Count; position++)
					call[position + 1] = Adapt(
						arguments[position],
						position + 1 < constructor.ParamTypes.Length
							? constructor.ParamTypes[position + 1]
							: TypeSig.Object);
				interpreter.RunValue(KValue.Obj(constructor), call);
				return KValue.Obj(instance);
			}

			if (arguments.Count != fields.Length)
				throw new FormatException(
					$"'{name}' ждёт {fields.Length} значений полей, передано {arguments.Count}");
			for (var index = 0; index < arguments.Count; index++)
				instance.SetField(index, Adapt(arguments[index], definition.Fields[index].Type));
			return KValue.Obj(instance);
		}

		/// <summary>
		/// Привести числовой литерал отладчика (по умолчанию <c>i64</c>) к объявленному
		/// числовому типу параметра/поля, иначе конструктор получит значение чужого типа.
		/// </summary>
		private static KValue Adapt(KValue value, TypeSig expected)
		{
			if (!IsNumeric(value) || expected is not TypeSig.PrimSig prim)
				return value;
			ValueKind target = prim.Kind switch
			{
				PrimKind.I8 => ValueKind.I8,
				PrimKind.I16 => ValueKind.I16,
				PrimKind.I32 => ValueKind.I32,
				PrimKind.I64 => ValueKind.I64,
				PrimKind.U8 => ValueKind.U8,
				PrimKind.U16 => ValueKind.U16,
				PrimKind.U32 => ValueKind.U32,
				PrimKind.U64 => ValueKind.U64,
				PrimKind.F16 => ValueKind.F16,
				PrimKind.F32 => ValueKind.F32,
				PrimKind.F64 => ValueKind.F64,
				_ => value.Kind,
			};
			return target == value.Kind ? value : KValueMath.Convert(value, target);
		}

		/// <summary>
		/// Вызвать нативную функцию или метод из отладчика. Числовые аргументы приводятся к
		/// объявленным типам параметров (у метода получатель занимает слот 0 и не адаптируется),
		/// затем вызов идёт через VM. Ошибку натива отдаём как <see cref="FormatException"/>,
		/// чтобы отладочный сеанс не падал.
		/// </summary>
		private static KValue CallNative(
			Interpreter interpreter,
			FunctionDef function,
			KValue? receiver,
			List<KValue> arguments)
		{
			int offset = receiver is null ? 0 : 1;
			var call = new KValue[function.ParamCount];
			if (receiver is { } target)
				call[0] = target;
			for (var index = 0; index < arguments.Count; index++)
			{
				int parameter = index + offset;
				if (parameter >= call.Length)
					throw new FormatException(
						$"нативная функция '{function.Name}' ожидает {function.ParamCount} аргументов, " +
						$"передано {arguments.Count + offset}");
				call[parameter] = Adapt(arguments[index], function.ParamTypes[parameter]);
			}

			try
			{
				return interpreter.RunValue(KValue.Obj(function), call);
			}
			catch (FormatException)
			{
				throw;
			}
			catch (DebugAbortedException)
			{
				throw;
			}
			catch (Exception exception)
			{
				throw new FormatException(
					$"вызов нативной функции '{function.Name}' не удался: {exception.Message}");
			}
		}

		private KValue CallMethod(KValue receiver, string name, List<KValue> arguments)
		{
			if (receiver.Ref is not KObject instance)
			{
				if (name == "to_str" && arguments.Count == 0)
					return KValue.Str(receiver.ToString() ?? "");
				if (arguments.Count == 1 && name is "map" or "filter")
				{
					if (receiver.Ref is KList list)
						return MapItems(list.Items, arguments[0], name == "filter");
					if (receiver.Ref is KArray array)
						return MapItems(array.Items.ToArray(), arguments[0], name == "filter");
				}
				throw new FormatException($"у значения '{receiver.TypeName}' нет метода '{name}'");
			}

			Interpreter interpreter = Interpreter();
			foreach (TypeDef definition in Chain(interpreter, instance.Type.Definition))
			{
				foreach (int index in definition.Methods)
				{
					FunctionDef method = interpreter.Module.FunctionPool[index];
					if (method.Name != name || method.ParamCount != arguments.Count + 1)
						continue;
					if (method.IsNative)
						return CallNative(interpreter, method, receiver, arguments);
					return interpreter.RunValue(KValue.Obj(method), [receiver, .. arguments]);
				}

				foreach (PropertyDef property in definition.Properties)
				{
					if (property.Name != name || arguments.Count != 0 || property.Getter < 0)
						continue;
					return interpreter.RunValue(
						KValue.Obj(interpreter.Module.FunctionPool[property.Getter]),
						[receiver]);
				}
			}

			throw new FormatException($"у типа '{instance.Type.Canonical}' нет метода '{name}'");
		}

		/// <summary><c>list.map</c>/<c>filter</c> в отладочном выражении (обычно с лямбдой).</summary>
		private KValue MapItems(IEnumerable<KValue> items, KValue function, bool filter)
		{
			Interpreter interpreter = Interpreter();
			var result = new List<KValue>();
			foreach (KValue item in items)
			{
				KValue mapped = interpreter.RunValue(function, item);
				if (!filter)
				{
					result.Add(mapped);
					continue;
				}
				if (mapped.Kind != ValueKind.Bool)
					throw new FormatException($"filter: предикат вернул {mapped.TypeName}, ожидался bool");
				if (mapped.AsBool)
					result.Add(item);
			}
			return KValue.Obj(new KList(null, result));
		}

		private KValue ReadMember(KValue value, string name)
		{
			if (value.Kind == ValueKind.Str && name == "len")
				return KValue.I32(value.AsStr.Length);
			if (name == "len")
			{
				return value.Ref switch
				{
					KList list => KValue.I32(list.Count),
					KArray array => KValue.I32(array.Length),
					KDict dict => KValue.I32(dict.Count),
					_ => throw new FormatException($"у значения '{value.TypeName}' нет len"),
				};
			}

			if (value.Ref is not KObject instance)
				throw new FormatException($"у значения '{value.TypeName}' нет поля '{name}'");

			Interpreter interpreter = Interpreter();
			foreach (TypeDef definition in Chain(interpreter, instance.Type.Definition))
			{
				foreach (FieldDef field in definition.Fields)
					if (field.Name == name && (field.Flags & MemberFlags.Static) == 0)
						return instance.GetField(field.Slot);
				foreach (PropertyDef property in definition.Properties)
					if (property.Name == name && property.Getter >= 0)
						return interpreter.RunValue(
							KValue.Obj(interpreter.Module.FunctionPool[property.Getter]),
							[value]);
			}

			throw new FormatException($"у типа '{instance.Type.Canonical}' нет поля или свойства '{name}'");
		}

		private static KValue Index(KValue target, KValue index)
		{
			if (target.Kind == ValueKind.Str)
			{
				int position = (int)Integer(index);
				string text = target.AsStr;
				if (position < 0 || position >= text.Length)
					throw new FormatException($"индекс {position} вне строки");
				return KValue.Char(text[position]);
			}

			return target.Ref switch
			{
				KList list => list[(int)Integer(index)],
				KArray array => array[(int)Integer(index)],
				KDict dict => dict.Get(index),
				_ => throw new FormatException($"значение '{target.TypeName}' не индексируется"),
			};
		}

		private Interpreter Interpreter() =>
			pause.Interpreter ?? throw new FormatException("VM недоступна для вычисления выражения");

		private static IEnumerable<TypeDef> Chain(Interpreter interpreter, TypeDef definition)
		{
			yield return definition;
			foreach (TypeSig parent in definition.Parents)
			{
				if (parent is not TypeSig.NamedSig named)
					continue;
				TypeDef? found = interpreter.Module.TypePool.FirstOrDefault(item => item.FullName == named.FullName);
				if (found is null || ReferenceEquals(found, definition))
					continue;
				foreach (TypeDef ancestor in Chain(interpreter, found))
					yield return ancestor;
			}
		}

		private KValue ParseNumber()
		{
			int start = _position;
			while (!AtEnd && (
				char.IsDigit(text[_position]) ||
				text[_position] is '_' or 'e' or 'E' ||
				(text[_position] == '.' && (_position + 1 >= text.Length || text[_position + 1] != '.')) ||
				((text[_position] is '+' or '-') && _position > start && text[_position - 1] is 'e' or 'E')))
			{
				_position++;
			}

			string raw = text[start.._position].Replace("_", "", StringComparison.Ordinal);
			if (raw.Contains('.') || raw.Contains('e') || raw.Contains('E'))
			{
				if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double real))
					throw new FormatException($"некорректное число '{raw}'");
				return KValue.F64(real);
			}

			if (!long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long integer))
				throw new FormatException($"некорректное число '{raw}'");
			return KValue.I64(integer);
		}

		private string ParseString()
		{
			_position++;
			var builder = new System.Text.StringBuilder();
			while (!AtEnd)
			{
				char symbol = text[_position++];
				if (symbol == '"')
					return builder.ToString();
				if (symbol == '\\' && !AtEnd)
				{
					char escaped = text[_position++];
					builder.Append(escaped switch
					{
						'n' => '\n',
						't' => '\t',
						'r' => '\r',
						_ => escaped,
					});
					continue;
				}
				builder.Append(symbol);
			}

			throw new FormatException("не закрыта строка");
		}

		private KValue ParseChar()
		{
			_position++;
			if (AtEnd)
				throw new FormatException("не закрыт char-литерал");
			char symbol = text[_position++];
			if (symbol == '\\' && !AtEnd)
			{
				char escaped = text[_position++];
				symbol = escaped switch
				{
					'n' => '\n',
					't' => '\t',
					'r' => '\r',
					'0' => '\0',
					'\\' => '\\',
					'\'' => '\'',
					_ => escaped,
				};
			}

			if (AtEnd || text[_position] != '\'')
				throw new FormatException("не закрыт char-литерал");
			_position++;
			return KValue.Char(symbol);
		}

		private string ParseIdentifier()
		{
			SkipSpaces();
			int start = _position;
			if (AtEnd || !(char.IsLetter(text[_position]) || text[_position] is '_' or '$'))
				return "";
			_position++;
			while (!AtEnd && (char.IsLetterOrDigit(text[_position]) || text[_position] is '_' or '$'))
				_position++;
			return text[start.._position];
		}

		private void SkipSpaces()
		{
			while (!AtEnd && char.IsWhiteSpace(text[_position]))
				_position++;
		}

		private bool TryTake(string token)
		{
			SkipSpaces();
			if (_position + token.Length > text.Length ||
				!string.Equals(text[_position..(_position + token.Length)], token, StringComparison.Ordinal))
				return false;
			// `<` не должен съесть начало `<=`, `>` — `>=`, `!` — `!=`.
			if (token is "<" or ">" && _position + 1 < text.Length && text[_position + 1] == '=')
				return false;
			if (token == "!" && _position + 1 < text.Length && text[_position + 1] == '=')
				return false;
			// `|` не должен съесть начало `||`, `..` — `..=`.
			if (token == "|" && _position + 1 < text.Length && text[_position + 1] == '|')
				return false;
			if (token == ".." && _position + 2 < text.Length && text[_position + 2] == '=')
				return false;
			_position += token.Length;
			return true;
		}

		private void Expect(string token)
		{
			if (!TryTake(token))
				throw new FormatException($"ожидался '{token}'");
		}

		private static KValue Numeric(
			KValue left,
			KValue right,
			Func<long, long, long?> integers,
			Func<double, double, double> reals)
		{
			if (IsInteger(left) && IsInteger(right))
			{
				long result = integers(Integer(left), Integer(right))
					?? throw new FormatException("деление на ноль");
				return KValue.I64(result);
			}

			return KValue.F64(reals(Real(left), Real(right)));
		}

		private static long? Divide(long left, long right) => right == 0 ? null : left / right;

		private static long? Modulo(long left, long right) => right == 0 ? null : left % right;

		private static bool Equal(KValue left, KValue right)
		{
			if (left.Kind != right.Kind)
				return IsNumeric(left) && IsNumeric(right) && Real(left) == Real(right);
			return left.Kind switch
			{
				ValueKind.Nil or ValueKind.None or ValueKind.Void => true,
				ValueKind.Bool => left.AsBool == right.AsBool,
				ValueKind.Char => left.AsChar == right.AsChar,
				ValueKind.Str => left.AsStr == right.AsStr,
				ValueKind.I8 or ValueKind.I16 or ValueKind.I32 or ValueKind.I64 or
					ValueKind.U8 or ValueKind.U16 or ValueKind.U32 or ValueKind.U64 => Integer(left) == Integer(right),
				ValueKind.F16 or ValueKind.F32 or ValueKind.F64 => Real(left) == Real(right),
				ValueKind.Ref => ReferenceEquals(left.Ref, right.Ref),
				_ => false,
			};
		}

		private static int Compare(KValue left, KValue right)
		{
			if (left.Kind == ValueKind.Str && right.Kind == ValueKind.Str)
				return string.CompareOrdinal(left.AsStr, right.AsStr);
			if (IsNumeric(left) && IsNumeric(right))
				return Real(left).CompareTo(Real(right));
			if (left.Kind == ValueKind.Char && right.Kind == ValueKind.Char)
				return left.AsChar.CompareTo(right.AsChar);
			throw new FormatException($"значения '{left.TypeName}' и '{right.TypeName}' нельзя сравнить");
		}

		private static bool Truthy(KValue value) => value.Kind switch
		{
			ValueKind.Nil or ValueKind.None or ValueKind.Void => false,
			ValueKind.Bool => value.AsBool,
			ValueKind.Str => value.AsStr.Length > 0,
			ValueKind.Ref => value.Ref is not null,
			_ => IsNumeric(value) && Real(value) != 0,
		};

		private static bool IsNumeric(KValue value) => IsInteger(value) ||
			value.Kind is ValueKind.F16 or ValueKind.F32 or ValueKind.F64;

		private static bool IsInteger(KValue value) =>
			value.Kind is ValueKind.I8 or ValueKind.I16 or ValueKind.I32 or ValueKind.I64
				or ValueKind.U8 or ValueKind.U16 or ValueKind.U32 or ValueKind.U64;

		private static long Integer(KValue value) => value.Kind switch
		{
			ValueKind.I8 => value.AsI8,
			ValueKind.I16 => value.AsI16,
			ValueKind.I32 => value.AsI32,
			ValueKind.I64 => value.AsI64,
			ValueKind.U8 => value.AsU8,
			ValueKind.U16 => value.AsU16,
			ValueKind.U32 => value.AsU32,
			ValueKind.U64 => (long)value.AsU64,
			_ => throw new FormatException($"ожидалось целое, получено {value.TypeName}"),
		};

		private static double Real(KValue value) => value.Kind switch
		{
			ValueKind.F16 => (double)value.AsF16,
			ValueKind.F32 => value.AsF32,
			ValueKind.F64 => value.AsF64,
			_ => IsInteger(value) ? Integer(value) : throw new FormatException($"ожидалось число, получено {value.TypeName}"),
		};
	}
}
