using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Kern.Binding.Attributes;
using Kern.Runtime.Diff;
using Kern.Runtime.Json;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Test;

/// <summary>Результат измерения синхронного кода. Разогрев в результаты не входит.</summary>
[KernType("benchmark_result")]
public sealed record BenchmarkResult(int Iterations, double TotalMs, double MinNs, double MaxNs);

[KernType("benchmark_result")]
public static class BenchmarkResultApi
{
	[KernProperty]
	public static int Iterations(KNativeBox self) => Result(self).Iterations;

	[KernProperty]
	public static double TotalMs(KNativeBox self) => Result(self).TotalMs;

	[KernProperty]
	public static double MeanNs(KNativeBox self) => Result(self).TotalMs * 1_000_000.0 / Result(self).Iterations;

	[KernProperty]
	public static double MinNs(KNativeBox self) => Result(self).MinNs;

	[KernProperty]
	public static double MaxNs(KNativeBox self) => Result(self).MaxNs;

	private static BenchmarkResult Result(KNativeBox self) => (BenchmarkResult)self.Value;
}

public static partial class TestModule
{
	/// <summary>Явно создать или заменить эталон в существующем каталоге. Строки пишутся как текст, прочие значения как JSON.</summary>
	[KernMember, KernCapability("fs.write", PathArgument = 0)]
	public static void SaveSnapshot(string path, KValue value)
	{
		string content = SnapshotText(value);
		try
		{
			File.WriteAllText(path, content, new UTF8Encoding(false));
		}
		catch (Exception error) when (FileError(error))
		{
			throw new KernPanic($"save_snapshot: не удалось записать «{path}»: {error.Message}", error);
		}
	}

	/// <summary>Сравнить с сохранённым эталоном и вывести различия. Файл остаётся неизменным.</summary>
	[KernMember, KernCapability("fs.read", PathArgument = 0)]
	public static void AssertSnapshot(string path, KValue value)
	{
		string expected = ReadFile(path).ReplaceLineEndings("\n");
		string actual = SnapshotText(value);
		if (expected == actual)
			return;

		var diff = new KNativeBox(DiffApi.Lines(expected, actual));
		string changes = LineMembers.Unified(diff, "эталон", "получено");
		throw new KernPanic($"assert_snapshot: расхождение с эталоном «{path}» (длина {expected.Length} и {actual.Length})\n{changes}");
	}

	private static string SnapshotText(KValue value)
	{
		if (value.Kind == ValueKind.Str)
			return value.AsStr.ReplaceLineEndings("\n");

		try
		{
			JsonNode? node = JsonApi.ToNode(value);
			SortKeys(node);
			return node?.ToJsonString(new JsonSerializerOptions
			{
				WriteIndented = true,
				Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
			}).ReplaceLineEndings("\n") ?? "null";
		}
		catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException)
		{
			throw new KernPanic($"не удалось создать эталон: {error.Message}", error);
		}
	}

	private static void SortKeys(JsonNode? node)
	{
		if (node is JsonObject obj)
		{
			var fields = obj.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToArray();
			obj.Clear();
			foreach (var pair in fields)
			{
				SortKeys(pair.Value);
				obj.Add(pair.Key, pair.Value);
			}
		}
		else if (node is JsonArray array)
			foreach (var item in array)
				SortKeys(item);
	}

	/// <summary>Прочитать непустой JSON-массив, разбирая каждый элемент как T.</summary>
	[KernMember, KernReturn("list<T>"), KernCapability("fs.read", PathArgument = 0)]
	public static KValue TestCases<T>(string path, Interpreter interpreter, [KernTypeArgs] KType[] types) =>
		KValue.Obj(new KList(types[0], ReadRows(path, interpreter, types[0])));

	/// <summary>Проверить все элементы JSON-массива до первой ошибки. В сообщении указывается номер с единицы.</summary>
	[KernMember, KernCapability("fs.read", PathArgument = 0)]
	public static void ForCases<T>(string path, [KernParameterType("fun(T)->void")] KValue check,
		Interpreter interpreter, [KernTypeArgs] KType[] types)
	{
		int index = 0;
		foreach (var row in ReadRows(path, interpreter, types[0]))
		{
			index++;
			try
			{
				interpreter.RunValue(check, row);
			}
			catch (KernPanic failure)
			{
				throw new KernPanic($"for_cases: «{path}», набор {index}: {failure.Message}", failure);
			}
		}
	}

	private static IEnumerable<KValue> ReadRows(string path, Interpreter interpreter, KType type)
	{
		JsonDocument document;
		try
		{
			document = JsonDocument.Parse(ReadFile(path));
		}
		catch (JsonException error)
		{
			throw new KernPanic($"неверный JSON в «{path}»: {error.Message}", error);
		}

		using (document)
		{
			if (document.RootElement.ValueKind != JsonValueKind.Array || document.RootElement.GetArrayLength() == 0)
				throw new KernPanic($"«{path}»: нужен непустой JSON-массив тестовых данных");
			int index = 0;
			foreach (var row in document.RootElement.EnumerateArray())
			{
				index++;
				KValue value;
				try
				{
					if (row.ValueKind == JsonValueKind.Null && type is not KNullableType)
						throw new KernPanic($"для {type.Canonical} недопустим null");
					value = JsonApi.ParseInto(row.GetRawText(), type, interpreter);
				}
				catch (Exception error) when (error is KernPanic or FormatException or OverflowException or ArgumentException)
				{
					throw new KernPanic($"«{path}», набор {index}: {error.Message}", error);
				}
				yield return value;
			}
		}
	}

	private static bool FileError(Exception error) =>
		error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException;

	private static string ReadFile(string path)
	{
		try
		{
			return File.ReadAllText(path, new UTF8Encoding(false, true));
		}
		catch (Exception error) when (FileError(error))
		{
			throw new KernPanic($"не удалось прочитать «{path}»: {error.Message}", error);
		}
	}

	/// <summary>Измерить заданное число вызовов синхронной функции без разогрева.</summary>
	[KernMember]
	public static BenchmarkResult Benchmark(Interpreter interpreter, int iterations,
		[KernParameterType("fun()->void")] KValue action) => Benchmark(interpreter, iterations, 0, action);

	/// <summary>Перед измерением выполнить warmup вызовов, не включая их в статистику.</summary>
	[KernMember]
	public static BenchmarkResult Benchmark(Interpreter interpreter, int iterations, int warmup,
		[KernParameterType("fun()->void")] KValue action)
	{
		if (iterations <= 0 || warmup < 0)
			throw new KernPanic("benchmark: iterations должно быть положительным, warmup — неотрицательным");
		for (int index = 0; index < warmup; index++)
			interpreter.RunValue(action);

		long total = 0, min = long.MaxValue, max = 0;
		for (int index = 0; index < iterations; index++)
		{
			long start = Stopwatch.GetTimestamp();
			interpreter.RunValue(action);
			long elapsed = Stopwatch.GetTimestamp() - start;
			total += elapsed;
			min = System.Math.Min(min, elapsed);
			max = System.Math.Max(max, elapsed);
		}

		double ns = 1_000_000_000.0 / Stopwatch.Frequency;
		return new BenchmarkResult(iterations, total * 1000.0 / Stopwatch.Frequency, min * ns, max * ns);
	}
}
