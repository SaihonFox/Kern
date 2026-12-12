using System.Globalization;
using System.Text;
using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Bytecode;
using Kern.Runtime.Core;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Yaml;

/// <summary>
/// <c>kern.yaml</c> (spec §16, S3a): отображения, последовательности, скаляры,
/// анкоры/алиасы (<c>&amp;name</c>/<c>*name</c>), теги (<c>!!str</c>, <c>!!int</c>,
/// <c>!!float</c>, <c>!!bool</c>, <c>!!null</c>) и multi-document (<c>---</c>).
/// Комментарии <c>#</c> и пустые строки игнорируются. Документ представлен
/// <c>dict&lt;str, object&gt;</c> и <c>list&lt;object&gt;</c>; <c>to_str</c> пишет обратно
/// в блочном стиле.
/// </summary>
[KernModule("kern.yaml")]
public static partial class YamlApi
{
	/// <summary><c>yaml.parse(text)</c>: первый документ из потока.</summary>
	[KernMember]
	public static KResult<KValue, string> Parse(string text, Interpreter interpreter)
	{
		try
		{
			List<Document> documents = SplitDocuments(text);
			return KResult<KValue, string>.Success(
				documents.Count == 0 ? KValue.Nil : ParseDocument(documents[0], interpreter.Types));
		}
		catch (FormatException exception)
		{
			return KResult<KValue, string>.Failure($"yaml: {exception.Message}");
		}
	}

	/// <summary><c>yaml.parse_all(text)</c>: все документы потока в порядке текста.</summary>
	[KernName("parse_all")]
	[KernReturn("result<list<object>, str>")]
	[KernMember]
	public static KValue ParseAll(string text, Interpreter interpreter)
	{
		KType obj = interpreter.Types.Prim(PrimKind.Object);
		KType listType = interpreter.Types.Builtin(BuiltinGenericKind.List, obj);
		try
		{
			var values = new List<KValue>();
			foreach (Document document in SplitDocuments(text))
				values.Add(ParseDocument(document, interpreter.Types));
			return KernResults.Ok(interpreter, listType, KValue.Obj(new KList(obj, values)));
		}
		catch (FormatException exception)
		{
			return KernResults.Err(
				interpreter,
				interpreter.Types.Prim(PrimKind.Str),
				KValue.Str($"yaml: {exception.Message}"));
		}
	}

	/// <summary><c>yaml.to_str(value)</c>: записать словарь/список/скаляр в YAML.</summary>
	[KernMember]
	public static string ToStr(KValue value)
	{
		var builder = new StringBuilder();
		Write(value, builder, 0);
		return builder.ToString().TrimEnd('\n');
	}

	private static KValue ParseDocument(Document document, TypeFactory factory) =>
		new Parser(document, factory).Parse();

	private static void Write(KValue value, StringBuilder builder, int indent)
	{
		if (value.Ref is KList { Count: 0 } or KDict { Count: 0 })
		{
			builder.Append(' ', indent).Append(Inline(value)).Append('\n');
			return;
		}

		switch (value.Kind)
		{
			case ValueKind.Ref when value.Ref is KDict dict:
				foreach (var (key, item) in dict.Items)
				{
					builder.Append(' ', indent).Append(Key(key)).Append(':');
					if (item.Kind == ValueKind.Ref && item.Ref is KDict or KList)
					{
						builder.Append('\n');
						Write(item, builder, indent + 2);
					}
					else
					{
						builder.Append(' ').Append(Inline(item)).Append('\n');
					}
				}

				break;
			case ValueKind.Ref when value.Ref is KList list:
				foreach (KValue item in list.Items)
				{
					builder.Append(' ', indent).Append('-');
					if (item.Kind == ValueKind.Ref && item.Ref is KDict or KList)
					{
						builder.Append('\n');
						Write(item, builder, indent + 2);
					}
					else
					{
						builder.Append(' ').Append(Inline(item)).Append('\n');
					}
				}

				break;
			default:
				builder.Append(Inline(value)).Append('\n');
				break;
		}
	}

	private static string Inline(KValue value) => value.Kind switch
	{
		ValueKind.Ref when value.Ref is KDict dict =>
			"{" + string.Join(", ", dict.Items.Select(pair =>
				Key(pair.Key) + ": " + Inline(pair.Value))) + "}",
		ValueKind.Ref when value.Ref is KList list =>
			"[" + string.Join(", ", list.Items.Select(Inline)) + "]",
		_ => Scalar(value),
	};

	private static string Key(KValue key) => key.Kind switch
	{
		ValueKind.Str => QuoteIfNeeded(key.AsStr),
		ValueKind.Char => key.AsChar.ToString(),
		_ => Scalar(key),
	};

	private static string Scalar(KValue value) => value.Kind switch
	{
		ValueKind.None or ValueKind.Nil => "null",
		ValueKind.Bool => value.AsBool ? "true" : "false",
		ValueKind.Char => value.AsChar.ToString(),
		ValueKind.Str => QuoteIfNeeded(value.AsStr),
		ValueKind.I8 or ValueKind.I16 or ValueKind.I32 or ValueKind.I64 =>
			value.AsI64.ToString(CultureInfo.InvariantCulture),
		ValueKind.U8 or ValueKind.U16 or ValueKind.U32 or ValueKind.U64 =>
			value.AsU64.ToString(CultureInfo.InvariantCulture),
		ValueKind.F16 or ValueKind.F32 or ValueKind.F64 =>
			double.IsPositiveInfinity(value.AsF64) ? ".inf"
			: double.IsNegativeInfinity(value.AsF64) ? "-.inf"
			: double.IsNaN(value.AsF64) ? ".nan"
			: value.AsF64.ToString("R", CultureInfo.InvariantCulture),
		_ => throw new FormatException($"yaml.to_str: значение типа {value.Kind} не поддержано"),
	};

	private static string QuoteIfNeeded(string text)
	{
		if (text.Length == 0)
			return "''";
		bool plain = text[0] is not (' ' or '#' or '-' or '?' or ':' or '[' or ']' or '{' or '}' or
				'"' or '\'' or '&' or '*' or '!' or '|' or '>') &&
			!text.Contains(':') && !text.Contains('#') &&
			!text.Equals("null", StringComparison.OrdinalIgnoreCase) &&
			!text.Equals("true", StringComparison.OrdinalIgnoreCase) &&
			!text.Equals("false", StringComparison.OrdinalIgnoreCase) &&
			!LooksNumeric(text) &&
			text.Trim() == text;
		return plain ? text : "'" + text.Replace("'", "''") + "'";
	}

	private static bool LooksNumeric(string text) =>
		text is "~" or ".inf" or ".nan" ||
		double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _) ||
		long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
}
