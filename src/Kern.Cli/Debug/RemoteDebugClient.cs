using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;

namespace Kern.Cli.Debug;

/// <summary>
/// <c>kernc debug --attach &lt;pid&gt;</c>: подключается к процессу, запущенному с
/// <c>kernc run --debug</c>, находит порт и токен через <see cref="DebugDiscovery"/> и
/// ведёт обычный консольный сеанс отладки. Программа при подключении останавливается на
/// следующей инструкции; <c>quit</c>/<c>detach</c> отключает отладчик, оставляя процесс
/// работать, <c>terminate</c> завершает программу.
/// </summary>
internal static class RemoteDebugClient
{
	public static int Run(int processId, TextReader input, TextWriter output, TextWriter error)
	{
		DebugEndpoint? endpoint = DebugDiscovery.Find(processId);
		if (endpoint is null)
		{
			error.WriteLine($"ошибка: процесс {processId} не найден или запущен без --debug");
			return 1;
		}

		try
		{
			using var client = new TcpClient();
			client.Connect(IPAddress.Loopback, endpoint.Port);
			client.NoDelay = true;
			using NetworkStream stream = client.GetStream();
			using var reader = new StreamReader(stream, Encoding.UTF8);
			using var writer = new StreamWriter(stream, new UTF8Encoding(false))
			{
				AutoFlush = true,
				NewLine = "\n",
			};
			writer.WriteLine(new JsonObject
			{
				["type"] = "hello",
				["pid"] = processId,
				["token"] = endpoint.Token,
			}.ToJsonString());
			return Conversation(reader, writer, input, output, error, processId);
		}
		catch (Exception exception) when (
			exception is SocketException or IOException or ObjectDisposedException)
		{
			error.WriteLine($"ошибка подключения к процессу {processId}: {exception.Message}");
			return 1;
		}
	}

	private static int Conversation(
		StreamReader reader,
		StreamWriter writer,
		TextReader input,
		TextWriter output,
		TextWriter error,
		int processId)
	{
		bool interactive = ReferenceEquals(input, Console.In) && !Console.IsInputRedirected;
		using var done = new CancellationTokenSource();
		bool reading = false;
		try
		{
			return Listen();
		}
		finally { done.Cancel(); }

		// В интерактивном режиме другой клиент может снять паузу в любой момент.
		// Обрабатываем уведомления независимо от ввода команд, включая pause на ходу.
		void ReadInput()
		{
			try
			{
				while (!done.IsCancellationRequested)
				{
					string? line = input.ReadLine();
					if (done.IsCancellationRequested) return;
					writer.WriteLine(new JsonObject { ["type"] = "command", ["text"] = line ?? "quit" }.ToJsonString());
					if (line is null) return;
				}
			}
			catch (Exception error) when (error is IOException or ObjectDisposedException) { }
		}

		int Listen()
		{
			while (true)
			{
				JsonObject? message = ReadMessage(reader);
				if (message is null)
				{
					output.WriteLine("соединение с процессом закрыто");
					return 0;
				}

				switch ((string?)message["type"])
				{
					case "welcome":
						output.WriteLine($"подключено к процессу {processId} ({message["program"]})");
						break;
					case "paused":
						output.WriteLine($"остановлено: {Describe(message["body"])}");
						if (interactive)
						{
							if (!reading)
							{
								reading = true;
								new Thread(ReadInput) { IsBackground = true, Name = "kern-debug-input" }.Start();
							}
							goto case "prompt";
						}
						if (!Interaction(reader, writer, input, output))
							return 0;
						break;
					case "resumed":
						output.WriteLine("выполнение продолжено, команда pause для остановки");
						break;
					case "prompt":
						output.Write("(dbg) ");
						output.Flush();
						break;
					case "output":
						output.Write((string?)message["text"]);
						output.Flush();
						break;
					case "ended":
						output.WriteLine("программа завершена");
						return 0;
					case "detached":
						output.WriteLine("отладчик отключён");
						return 0;
					case "error":
						error.WriteLine($"ошибка отладки: {message["message"]}");
						return 1;
				}
			}
		}
	}

	/// <summary>Цикл команд на паузе. <c>true</c> — программа продолжает выполняться.</summary>
	private static bool Interaction(
		StreamReader reader,
		StreamWriter writer,
		TextReader input,
		TextWriter output)
	{
		while (true)
		{
			output.Write("(dbg) ");
			output.Flush();
			string? text = input.ReadLine();
			if (text is null)
			{
				// Ввод закрыт (Ctrl+Z / конец файла): отключаемся, не убивая программу.
				output.WriteLine();
				text = "quit";
			}

			writer.WriteLine(new JsonObject
			{
				["type"] = "command",
				["text"] = text,
			}.ToJsonString());

			while (true)
			{
				JsonObject? message = ReadMessage(reader);
				if (message is null)
					return false;
				switch ((string?)message["type"])
				{
					case "output":
						output.Write((string?)message["text"]);
						output.Flush();
						break;
					case "prompt":
						goto nextCommand;
					case "resumed":
						return true;
					case "detached":
						output.WriteLine("отладчик отключён");
						return false;
					case "ended":
						output.WriteLine("программа завершена");
						return false;
					case "paused":
						output.WriteLine($"остановлено: {Describe(message["body"])}");
						break;
				}
			}

		nextCommand:
			;
		}
	}

	private static JsonObject? ReadMessage(StreamReader reader)
	{
		string? line = reader.ReadLine();
		if (line is null)
			return null;
		try
		{
			return JsonNode.Parse(line) as JsonObject;
		}
		catch (System.Text.Json.JsonException)
		{
			return null;
		}
	}

	private static string Describe(JsonNode? body)
	{
		string file = (string?)body?["file"] ?? "<нет файла>";
		int line = (int?)body?["line"] ?? 0;
		string function = (string?)body?["function"] ?? "?";
		return $"{file}:{line} в {function}";
	}
}
