using Kern.Vm.Execution;

namespace Kern.Lib.Ffi.Native;

/// <summary>
/// FFI-сигнатура <c>"i32(i32, str)"</c>: возвращаемый тип и типы аргументов.
/// Поддерживаются примитивы, <c>ptr</c>/<c>str</c>, массивы <c>[T]</c>,
/// структуры по имени и обратные вызовы <c>fn(...)->T</c>.
/// </summary>
internal sealed class NativeSignature
{
	public NativeSignature(NativeType returnType, NativeParameter[] parameters)
	{
		Return = returnType ?? throw new ArgumentNullException(nameof(returnType));
		Params = parameters ?? throw new ArgumentNullException(nameof(parameters));
	}

	public NativeType Return { get; }

	public NativeParameter[] Params { get; }

	public static NativeSignature Parse(
		string text,
		IReadOnlyDictionary<string, KernNativeStruct>? structures = null)
	{
		if (string.IsNullOrWhiteSpace(text))
			throw new KernPanic("ffi: пустая сигнатура; ожидается вид \"i32(i32, str)\"");
		var parser = new Parser(text, structures);
		return parser.ParseSignature();
	}

	public override string ToString() =>
		$"{Return.Describe()}({string.Join(", ", Params.Select(parameter => parameter.Describe()))})";

	private sealed class Parser(string text, IReadOnlyDictionary<string, KernNativeStruct>? structures)
	{
		private readonly string _text = text;
		private readonly IReadOnlyDictionary<string, KernNativeStruct>? _structures = structures;
		private int _position;

		public NativeSignature ParseSignature()
		{
			NativeType returnType = ParseType();
			SkipSpace();
			Expect('(');
			NativeParameter[] parameters = ParseParameters(')');
			SkipSpace();
			if (_position != _text.Length)
				throw Error($"лишний текст после сигнатуры: '{_text[_position..]}'");
			ValidateReturn(returnType);
			return new NativeSignature(returnType, parameters);
		}

		private NativeParameter[] ParseParameters(char close)
		{
			var parameters = new List<NativeParameter>();
			SkipSpace();
			if (TryConsume(close))
				return [];
			while (true)
			{
				parameters.Add(ParseParameter());
				SkipSpace();
				if (TryConsume(close))
					return [.. parameters];
				Expect(',');
				SkipSpace();
			}
		}

		private NativeParameter ParseParameter()
		{
			SkipSpace();
			bool byReference = TryConsume('*');
			NativeType type = ParseType();
			if (byReference)
			{
				if (type.Kind is NativeKind.Str or NativeKind.Ptr)
					throw Error("по ссылке можно передавать только bool, числа и структуры");
				if (type.Kind is NativeKind.Array or NativeKind.Callback or NativeKind.Void)
					throw Error($"тип '{type.Describe()}' нельзя передавать по ссылке");
			}

			if (type.Kind == NativeKind.Void)
				throw Error("void не может быть типом аргумента");
			return new NativeParameter(type, byReference);
		}

		private NativeType ParseType()
		{
			SkipSpace();
			if (TryConsume('['))
			{
				NativeType element = ParseType();
				SkipSpace();
				Expect(']');
				return NativeType.Array(element);
			}

			string name = ParseIdentifier();
			if (name == "fn")
				return ParseCallback();

			if (NativeType.TryPrimitive(name, out NativeKind kind))
				return NativeType.Primitive(kind);

			if (_structures is not null && _structures.TryGetValue(name, out KernNativeStruct? structure))
				return NativeType.Struct(structure);

			throw Error(
				$"неизвестный тип '{name}'; объявите структуру через native_lib.struct или используйте примитив");
		}

		private NativeType ParseCallback()
		{
			SkipSpace();
			Expect('(');
			NativeParameter[] parameters = ParseParameters(')');
			SkipSpace();
			NativeType result = NativeType.Primitive(NativeKind.Void);
			if (TryConsumeArrow())
				result = ParseType();
			ValidateCallbackParameters(parameters);
			ValidateCallbackReturn(result);
			return NativeType.Callback(new NativeSignature(result, parameters));
		}

		private void ValidateCallbackParameters(NativeParameter[] parameters)
		{
			foreach (NativeParameter parameter in parameters)
			{
				if (parameter.ByReference)
					throw Error("в обратном вызове нельзя использовать параметры по ссылке");
				if (parameter.Type.Kind is NativeKind.Struct or NativeKind.Array or NativeKind.Callback)
					throw Error(
						$"в обратном вызове поддерживаются только примитивы, ptr и str, не '{parameter.Type.Describe()}'");
			}
		}

		private static void ValidateCallbackReturn(NativeType result)
		{
			if (result.Kind is NativeKind.Str or NativeKind.Struct or NativeKind.Array or NativeKind.Callback)
				throw new KernPanic(
					$"ffi: обратный вызов не может возвращать '{result.Describe()}'; используйте ptr");
		}

		private static void ValidateReturn(NativeType returnType)
		{
			if (returnType.Kind is NativeKind.Array or NativeKind.Callback)
				throw new KernPanic(
					$"ffi: нельзя вернуть '{returnType.Describe()}' напрямую; используйте ptr или параметр *T");
		}

		private bool TryConsumeArrow()
		{
			SkipSpace();
			if (_position + 1 < _text.Length && _text[_position] == '-' && _text[_position + 1] == '>')
			{
				_position += 2;
				SkipSpace();
				return true;
			}
			return false;
		}

		private string ParseIdentifier()
		{
			SkipSpace();
			int start = _position;
			while (_position < _text.Length &&
				(char.IsLetterOrDigit(_text[_position]) || _text[_position] == '_'))
				_position++;
			if (start == _position)
				throw Error($"ожидался тип, получено '{_text[_position..]}'");
			return _text[start.._position];
		}

		private void Expect(char expected)
		{
			SkipSpace();
			if (_position >= _text.Length || _text[_position] != expected)
				throw Error($"ожидался '{expected}'");
			_position++;
		}

		private bool TryConsume(char value)
		{
			SkipSpace();
			if (_position < _text.Length && _text[_position] == value)
			{
				_position++;
				return true;
			}
			return false;
		}

		private void SkipSpace()
		{
			while (_position < _text.Length && char.IsWhiteSpace(_text[_position]))
				_position++;
		}

		private KernPanic Error(string message) =>
			new($"ffi: неверная сигнатура \"{_text}\": {message}");
	}
}
