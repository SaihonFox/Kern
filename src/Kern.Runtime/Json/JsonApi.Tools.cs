using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Patch;
using Json.Path;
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
		var patch = JsonSerializer.Deserialize<JsonPatch>(operations) ?? throw new JsonException("Ожидался массив операций");
		var result = patch.Apply(JsonNode.Parse(document));
		if (!result.IsSuccess) throw new JsonException($"Операция {result.Operation}: {result.Error}");
		return result.Result?.ToJsonString(Compact) ?? "null";
	});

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
		catch (Exception error) when (error is not OutOfMemoryException)
		{
			return KResult<T, string>.Failure($"json.{operation}: ошибка обработки документа: {error.Message}");
		}
	}
}
