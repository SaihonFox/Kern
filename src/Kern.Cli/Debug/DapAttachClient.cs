using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;

namespace Kern.Cli.Debug;

/// <summary>Передача сообщений DAP между stdio редактора и отлаживаемым процессом.</summary>
internal static class DapAttachClient
{
	public static int Run(int processId, Stream input, Stream output, TextWriter error)
	{
		DebugEndpoint? endpoint = DebugDiscovery.Find(processId);
		if (endpoint is null)
		{
			error.WriteLine($"ошибка: процесс {processId} не найден или запущен без --debug");
			return 1;
		}

		try
		{
			using var client = new TcpClient { NoDelay = true };
			client.Connect(IPAddress.Loopback, endpoint.Port);
			using NetworkStream stream = client.GetStream();
			stream.ReadTimeout = 10_000;
			using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
			using (var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true))
				writer.WriteLine(new JsonObject
				{
					["type"] = "hello",
					["protocol"] = "dap",
					["pid"] = processId,
					["token"] = endpoint.Token,
				}.ToJsonString());

			// До приветствия клиент не передаёт DAP. Сервер в этот момент ещё
			// не посылает кадры, поэтому буфер чтения не захватывает их.
			string? response = reader.ReadLine();
			var welcome = response is null ? null : JsonNode.Parse(response);
			if ((string?)welcome?["type"] != "welcome" || (string?)welcome?["protocol"] != "dap")
			{
				string message = (string?)welcome?["message"] ?? "процесс не подтвердил подключение по DAP";
				error.WriteLine($"ошибка отладки: {message}");
				return 1;
			}

			stream.ReadTimeout = Timeout.Infinite;
			Relay(client, input, output, stream).GetAwaiter().GetResult();
			return 0;
		}
		catch (Exception exception) when (exception is IOException or SocketException
			or ObjectDisposedException or System.Text.Json.JsonException)
		{
			error.WriteLine($"ошибка подключения к процессу {processId}: {exception.Message}");
			return 1;
		}
	}

	private static async Task Relay(TcpClient client, Stream input, Stream output, NetworkStream stream)
	{
		using var cancellation = new CancellationTokenSource();
		Task upstream = CopyInput();
		Task downstream = stream.CopyToAsync(output);
		Task finished = await Task.WhenAny(upstream, downstream);
		if (finished == upstream)
			await upstream;
		try
		{
			await downstream;
			await output.FlushAsync();
		}
		finally
		{
			cancellation.Cancel();
		}

		async Task CopyInput()
		{
			try
			{
				await input.CopyToAsync(stream, cancellation.Token);
				client.Client.Shutdown(SocketShutdown.Send);
			}
			catch (Exception exception) when (exception is OperationCanceledException or IOException
				or SocketException or ObjectDisposedException)
			{
				if (!cancellation.IsCancellationRequested)
					stream.Dispose();
			}
		}
	}
}
