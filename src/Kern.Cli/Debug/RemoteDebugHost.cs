using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Kern.Bytecode;
using Kern.Vm.Execution;

namespace Kern.Cli.Debug;

/// <summary>
/// Координирует несколько сеансов отладки одной VM через loopback.
/// Отдельный сервер принимает DAP напрямую. Сервер attach публикует данные
/// для обнаружения по PID, проверяет токен и принимает DAP и команды консоли.
/// </summary>
internal sealed class RemoteDebugHost : IDebugHook, IDisposable
{
	private readonly TcpListener _listener;
	private readonly ManualResetEventSlim _readyToRun = new(false);
	private readonly object _stateLock = new();
	private readonly int _processId = Environment.ProcessId;
	private readonly string _token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
	private readonly string? _program;
	private readonly int _port;
	private IReadOnlyDictionary<string, string> _sourcePaths = new Dictionary<string, string>();
	private readonly HashSet<Client> _clients = [];
	private DebugPauseInfo? _pause;
	private volatile bool _terminate;
	private volatile bool _disposed;

	private sealed class Client(NetworkStream stream, StreamWriter? writer)
	{
		public NetworkStream Stream { get; } = stream;
		public DapDebugger? Dap { get; set; }
		public DebugSession Session { get; } = new(attached: true);
		public bool Interrupt { get; set; }
		public bool CausedStop { get; set; }
		public bool Ready => Dap?.Configured ?? true;

		public void Send(string type, JsonObject? body = null, string? text = null)
		{
			try
			{
				writer?.WriteLine(new JsonObject { ["type"] = type, ["body"] = body, ["text"] = text }.ToJsonString());
			}
			catch (Exception error) when (error is IOException or ObjectDisposedException)
			{
				Stream.Dispose();
			}
		}

		public void Stopped(DebugPauseInfo pause)
		{
			Interrupt = false;
			if (Dap is not null)
				Dap.NotifyStopped(pause, shared: !CausedStop);
			else
			{
				Session.ResetForPause();
				Send("paused", new JsonObject
				{
					["function"] = pause.Function,
					["file"] = pause.SourceFile is { } file ? Path.GetFileName(file) : null,
					["path"] = pause.SourceFile,
					["line"] = pause.Line,
				});
			}
			CausedStop = false;
		}
	}

	public RemoteDebugHost(int? port, string program, bool waitOnStart = false,
		IReadOnlyDictionary<string, string>? sourcePaths = null)
		: this(port, waitOnStart, program, sourcePaths) { }

	public static RemoteDebugHost LaunchDap(int port) => new(port, true, null, null);

	private RemoteDebugHost(int? port, bool waitOnStart, string? program,
		IReadOnlyDictionary<string, string>? sourcePaths)
	{
		_program = program;
		if (sourcePaths is not null)
			_sourcePaths = sourcePaths;
		WaitOnStart = waitOnStart;
		_listener = new TcpListener(IPAddress.Loopback, port ?? 0);
		_listener.Start();
		int boundPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
		_port = boundPort;
		if (program is not null)
			DebugDiscovery.Publish(_processId, boundPort, _token, program);
		var accept = new Thread(AcceptLoop)
		{
			IsBackground = true,
			Name = "kern-debug-accept",
		};
		accept.Start();
	}

	public int Port => _port;

	public bool WaitOnStart { get; }

	internal bool IsDapLaunch => _program is null;

	internal bool WaitForDebugger(TextWriter stderr)
	{
		using var cancellation = new CancellationTokenSource();
		ConsoleCancelEventHandler handler = (_, args) =>
		{
			args.Cancel = true;
			cancellation.Cancel();
		};
		Console.CancelKeyPress += handler;
		try
		{
			if (!IsDapLaunch)
				stderr.WriteLine("отладка: ожидание подключения перед запуском программы; Ctrl+C — отмена");
			return WaitForDebugger(cancellation.Token);
		}
		catch (OperationCanceledException)
		{
			return false;
		}
		finally
		{
			Console.CancelKeyPress -= handler;
		}
	}

	public bool WaitForDebugger(CancellationToken cancellation)
	{
		_readyToRun.Wait(cancellation);
		return !_disposed && !_terminate;
	}

	public bool IsAttached
	{
		get { lock (_stateLock) return _clients.Count != 0; }
	}

	public void SetSourcePaths(IReadOnlyDictionary<string, string> paths)
	{
		lock (_stateLock)
		{
			_sourcePaths = paths;
			foreach (var client in _clients)
				if (client.Dap is { } dap) dap.SourcePaths = paths;
		}
	}

	public void Complete(int exitCode)
	{
		lock (_stateLock)
			foreach (var client in _clients)
				client.Dap?.Complete(exitCode);
	}

	public bool ShouldPause(FunctionDef function, int offset, int? line, int frameCount) =>
		CheckStop(function, offset, line, frameCount);

	public bool ShouldPauseWhileIdle() => CheckStop(null, 0, null, 0);

	private bool CheckStop(FunctionDef? function, int offset, int? line, int frameCount)
	{
		lock (_stateLock)
		{
			bool stop = _terminate;
			foreach (var client in _clients)
			{
				client.CausedStop = client.Ready && (client.Interrupt || (function is null
					? client.Dap?.ShouldPauseWhileIdle() == true
					: client.Dap?.ShouldPause(function, offset, line, frameCount)
						?? client.Session.ShouldPause(function, offset, line, frameCount)));
				stop |= client.CausedStop;
			}
			return stop;
		}
	}

	// Одна остановка VM для всех сессий. Чтение снимка и команды возобновления
	// сериализуются тем же монитором, поэтому первая команда снимает паузу у всех.
	public bool Pause(DebugPauseInfo pause)
	{
		lock (_stateLock)
		{
			if (_terminate) return false;
			if (_disposed || !_clients.Any(c => c.Ready)) return true;
			_pause = pause;
			foreach (var client in _clients)
				if (client.Ready) client.Stopped(pause);
			while (_pause is not null && !_terminate && !_disposed)
				Monitor.Wait(_stateLock);
			_pause = null;
			return !_terminate;
		}
	}

	private void Resume(Client initiator)
	{
		if (_pause is not { } pause) return;
		_pause = null;
		Monitor.PulseAll(_stateLock);
		foreach (var client in _clients)
		{
			if (client.Dap is { } dap)
				dap.NotifyContinued(client == initiator);
			else
			{
				if (client != initiator)
					client.Session.Execute("continue", pause, TextWriter.Null);
				client.Send("resumed");
			}
		}
	}

	private void AcceptLoop()
	{
		while (!_disposed && !_terminate)
		{
			try
			{
				var socket = _listener.AcceptTcpClient();
				new Thread(() => Serve(socket)) { IsBackground = true, Name = "kern-debug-peer" }.Start();
			}
			catch (Exception error) when (error is SocketException or InvalidOperationException)
			{
				break;
			}
		}
	}

	private void Serve(TcpClient socket)
	{
		using var connection = socket;
		Client? client = null;
		try
		{
			socket.NoDelay = true;
			var stream = socket.GetStream();
			bool dapMode = true;
			StreamReader? reader = null;
			StreamWriter? writer = null;
			if (_program is not null)
			{
				stream.ReadTimeout = 10_000;
				reader = new StreamReader(stream, Encoding.UTF8);
				writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
				if (!Handshake(reader, writer, out dapMode)) return;
				stream.ReadTimeout = Timeout.Infinite;
			}
			lock (_stateLock)
			{
				if (_disposed || _terminate) return;
				client = new Client(stream, writer);
				if (dapMode)
				{
					writer?.WriteLine(new JsonObject { ["type"] = "welcome", ["protocol"] = "dap" }.ToJsonString());
					client.Dap = new DapDebugger(stream, stream, attached: _program is not null, sourcePaths: _sourcePaths,
						onConfigured: () => Configured(client), coordination: _stateLock, onResumed: () => Resume(client));
					_clients.Add(client);
				}
				else
				{
					writer!.WriteLine(new JsonObject
					{
						["type"] = "welcome", ["pid"] = _processId, ["program"] = _program,
					}.ToJsonString());
					_clients.Add(client);
					Configured(client);
				}
			}

			if (client.Dap is { } dap)
				dap.WaitForDisconnect();
			else
				ReadCommands(reader!, client);
		}
		catch (Exception error) when (error is IOException or SocketException or InvalidOperationException or System.Text.Json.JsonException)
		{
			// Ошибка или обрыв соединения не останавливают другие сессии.
		}
		finally
		{
			if (client is not null)
			{
				lock (_stateLock)
				{
					_clients.Remove(client);
					if (client.Dap?.TerminateTarget == true) _terminate = true;
					if (_terminate) _readyToRun.Set();
					if (!_clients.Any(c => c.Ready)) _pause = null;
					Monitor.PulseAll(_stateLock);
				}
				client.Dap?.Dispose();
			}
		}
	}

	private void Configured(Client client)
	{
		if (_pause is { } pause && client.Ready)
			client.Stopped(pause);
		else if (client.Dap is null)
			client.Interrupt = true;
		_readyToRun.Set();
	}

	private bool Handshake(StreamReader reader, StreamWriter writer, out bool dapMode)
	{
		dapMode = false;
		string? line = reader.ReadLine();
		if (line is null)
			return false;
		try
		{
			JsonNode? message = JsonNode.Parse(line);
			if ((string?)message?["type"] != "hello")
			{
				Reject(writer, "ожидалось сообщение hello");
				return false;
			}
			string token = (string?)message["token"] ?? "";
			if (!CryptographicOperations.FixedTimeEquals(
				Encoding.UTF8.GetBytes(token),
				Encoding.UTF8.GetBytes(_token)))
			{
				Reject(writer, "неверный токен отладки");
				return false;
			}
			dapMode = (string?)message["protocol"] == "dap";
			return true;
		}
		catch (Exception exception) when (exception is System.Text.Json.JsonException or InvalidOperationException)
		{
			Reject(writer, "некорректное сообщение hello");
			return false;
		}
	}

	private static void Reject(StreamWriter writer, string message)
	{
		try
		{
			writer.WriteLine(new JsonObject
			{
				["type"] = "error",
				["message"] = message,
			}.ToJsonString());
		}
		catch (IOException)
		{
		}
	}

	private void ReadCommands(StreamReader reader, Client client)
	{
		while (!_disposed && !_terminate && reader.ReadLine() is { } line)
		{
			var message = JsonNode.Parse(line);
			if ((string?)message?["type"] != "command" || (string?)message["text"] is not { } text) continue;
			lock (_stateLock)
			{
				string command = text.Trim().ToLowerInvariant();
				if (command is "detach" or "disconnect" or "quit" or "exit" or "q")
				{
					client.Send("detached");
					return;
				}
				if (command == "terminate")
				{
					_terminate = true;
					client.Send("ended");
					return;
				}
				if (_pause is not { } pause)
				{
					if (command == "pause") client.Interrupt = true;
					else client.Send("output", text: "программа выполняется, остановите её командой pause\n");
					continue;
				}
				if (command == "pause")
				{
					client.Send("prompt");
					continue;
				}
				var output = new StringWriter();
				var result = client.Session.Execute(text, pause, output);
				if (output.GetStringBuilder().Length > 0) client.Send("output", text: output.ToString());
				switch (result)
				{
					case DebugCommandResult.Continue:
						Resume(client);
						break;
					case DebugCommandResult.Detach:
						client.Send("detached");
						return;
					case DebugCommandResult.Abort:
						_terminate = true;
						client.Send("ended");
						return;
					default:
						client.Send("prompt");
						break;
				}
			}
		}
	}

	public void Dispose()
	{
		lock (_stateLock)
		{
			if (_disposed) return;
			_disposed = true;
			_readyToRun.Set();
			Monitor.PulseAll(_stateLock);
			if (_program is not null) DebugDiscovery.Remove(_processId);
			_listener.Stop();
			foreach (var client in _clients)
			{
				if (client.Dap is null) client.Send("ended");
				client.Stream.Dispose();
			}
		}
	}
}
