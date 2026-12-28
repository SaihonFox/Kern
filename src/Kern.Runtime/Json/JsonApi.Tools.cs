using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Patch;
using Json.Path;
using Json.Pointer;
using Json.Schema;
using Kern.Binding.Attributes;
using Kern.Binding.Values;

namespace Kern.Runtime.Json;

public static partial class JsonApi
{
	/// <summary>JSONPath по тексту документа. Результат — текст массива всех совпадений.</summary>
	[KernMember]
	public static KResult<string, string> Query(string document, string path) => Attempt("query", () =>
	{
		var matches = JsonPath.Parse(path).Evaluate(JsonNode.Parse(document)).Matches;
		return new JsonArray([.. matches.Select(match => match.Value?.DeepClone())]).ToJsonString(Compact);
	});

	/// <summary>Применить RFC 6902 к копии документа.</summary>
	[KernMember]
	public static KResult<string, string> Patch(string document, string operations) => Attempt("patch", () =>
	{
		var items = JsonNode.Parse(operations) as JsonArray ?? throw new JsonException("Ожидался массив операций");
		var patch = new JsonPatch(items.Select(ReadOperation));
		var result = patch.Apply(JsonNode.Parse(document));
		if (!result.IsSuccess) throw new JsonException($"Операция {result.Operation}: {result.Error}");
		return result.Result?.ToJsonString(Compact) ?? "null";
	});

	// В NetWasm нет метаданных CLR для конвертера JsonPatch. Обработку указателей
	// и применение операций оставляем библиотекам JsonPointer.Net и JsonPatch.Net.
	private static PatchOperation ReadOperation(JsonNode? node)
	{
		var item = node as JsonObject ?? throw new JsonException("Ожидался объект операции");
		string Field(string name) =>
			item[name] is JsonValue field && field.TryGetValue<string>(out var text)
				? text : throw new JsonException($"Ожидалась строка «{name}»");
		JsonNode? Value() => item.TryGetPropertyValue("value", out var value)
			? value?.DeepClone() : throw new JsonException("Нет поля «value»");

		string operation = Field("op");
		var path = JsonPointer.Parse(Field("path"));
		return operation switch
		{
			"add" => PatchOperation.Add(path, Value()),
			"replace" => PatchOperation.Replace(path, Value()),
			"remove" => PatchOperation.Remove(path),
			"test" => PatchOperation.Test(path, Value()),
			"move" => PatchOperation.Move(JsonPointer.Parse(Field("from")), path),
			"copy" => PatchOperation.Copy(JsonPointer.Parse(Field("from")), path),
			_ => throw new JsonException($"Неизвестная операция «{operation}»"),
		};
	}

	/// <summary>Проверить документ по JSON Schema. Несоответствие даёт Ok(false), ошибки чтения — Err.</summary>
	[KernMember]
	public static KResult<bool, string> ValidateSchema(string document, string schema) => Attempt("validate_schema", () =>
	{
		using var input = JsonDocument.Parse(document);
		return JsonSchema.FromText(schema).Evaluate(input.RootElement).IsValid;
	});

	private static KResult<T, string> Attempt<T>(string operation, Func<T> apply)
	{
		try { return KResult<T, string>.Success(apply()); }
		catch (JsonException error) when (error.LineNumber is long line && error.BytePositionInLine is long offset)
		{
			// NetWasm возвращает ключи ресурсов вместо локализованного текста System.Text.Json.
			return KResult<T, string>.Failure($"json.{operation}: ошибка обработки документа: неверный JSON, строка {line + 1}, смещение {offset}");
		}
		catch (Exception error) when (error is not OutOfMemoryException)
		{
			return KResult<T, string>.Failure($"json.{operation}: ошибка обработки документа: {error.Message}");
		}
	}
}
