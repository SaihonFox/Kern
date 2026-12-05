using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Kern.Cli.Debug;

/// <summary>Куда подключаться: порт, токен и данные запущенного процесса.</summary>
internal sealed record DebugEndpoint(int ProcessId, int Port, string Token, string Program, DateTimeOffset Started);

/// <summary>
/// Обнаружение отлаживаемого процесса по PID: <c>kernc run --debug</c> пишет временный
/// файл <c>&lt;temp&gt;/kern-debug/&lt;pid&gt;.json</c>, а <c>kernc debug --attach &lt;pid&gt;</c>
/// читает его. Токен не даёт постороннему локальному процессу подключиться к отладчику;
/// время старта отсекает совпадение PID после переиспользования.
/// </summary>
internal static class DebugDiscovery
{
	private static string Root => Path.Combine(Path.GetTempPath(), "kern-debug");

	public static string PathFor(int processId) => Path.Combine(Root, $"{processId}.json");

	public static void Publish(int processId, int port, string token, string program)
	{
		Directory.CreateDirectory(Root);
		using Process process = Process.GetProcessById(processId);
		DateTimeOffset started = new(process.StartTime.ToUniversalTime(), TimeSpan.Zero);
		var endpoint = new JsonObject
		{
			["pid"] = processId,
			["port"] = port,
			["token"] = token,
			["program"] = program,
			["started"] = started.ToString("O"),
		};
		string path = PathFor(processId);
		string temporary = path + ".tmp";
		File.WriteAllText(temporary, endpoint.ToJsonString());
		File.Move(temporary, path, overwrite: true);
	}

	public static DebugEndpoint? Find(int processId)
	{
		string path = PathFor(processId);
		if (!File.Exists(path))
			return null;
		try
		{
			JsonNode? node = JsonNode.Parse(File.ReadAllText(path));
			if (node is null ||
				(int?)node["pid"] != processId ||
				(int?)node["port"] is not { } port ||
				(string?)node["token"] is not { Length: > 0 } token ||
				(string?)node["program"] is not { } program ||
				!(DateTimeOffset.TryParse((string?)node["started"], out DateTimeOffset started)))
				return null;

			using Process process = Process.GetProcessById(processId);
			DateTimeOffset actual = new(process.StartTime.ToUniversalTime(), TimeSpan.Zero);
			if ((actual - started).Duration() > TimeSpan.FromSeconds(5))
			{
				Remove(processId);
				return null;
			}

			return new DebugEndpoint(processId, port, token, program, started);
		}
		catch (Exception exception) when (
			exception is IOException or JsonException or FormatException or ArgumentException or InvalidOperationException)
		{
			return null;
		}
	}

	public static void Remove(int processId)
	{
		try
		{
			File.Delete(PathFor(processId));
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
		}
	}
}
