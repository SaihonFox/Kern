using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Kern.Bytecode;
using Kern.Vm.Execution;

namespace Kern.Cli.Debug;

/// <summary>
/// Отладочный сервер внутри запущенной программы (<c>kernc run --debug</c>): слушает
/// loopback-порт, пишет данные для обнаружения по PID и ждёт подключения
/// <c>kernc debug --attach &lt;pid&gt;</c>. Пока клиент не подключён, программа работает
/// обычным образом; при подключении останавливается на следующей инструкции.
/// Протокол — JSON-строки: <c>hello</c>/<c>welcome</c>, команды, <c>paused</c>/<c>output</c>/
/// <c>prompt</c>/<c>resumed</c>/<c>detached</c>/<c>ended</c>.
/// </summary>
internal sealed class RemoteDebugHost : IDebugHook, IDisposable
{
	private readonly TcpListener _listener;
	private readonly DebugSession _session = new(attached: true);
	private readonly BlockingCollection<string> _commands = new();
	private readonly ManualResetEventSlim _pauseFinished = new(true);
	private readonly ManualResetEventSlim _readyToRun = new(false);
	private readonly object _stateLock = new();
	private readonly int _processId = Environment.ProcessId;
	private readonly string _token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
	private readonly string _program;
	private readonly int _port;
	private volatile NetworkStream? _stream;
	private volatile DapDebugger? _dap;
	private volatile bool _terminateDap;
	private IReadOnlyDictionary<string, string> _sourcePaths = new Dictionary<string, string>();
	private StreamWriter? _writer;
	private volatile bool _abort;
	private volatile bool _interrupt;
	private volatile bool _clientDetached;
	private volatile bool _endedSent;
	private volatile bool _disposed;

	public RemoteDebugHost(int? port, string program, bool waitOnStart = false)
	{
		_program = program;
		WaitOnStart = waitOnStart;
		_listener = new TcpListener(IPAddress.Loopback, port ?? 0);
		_listener.Start();
		int boundPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
		_port = boundPort;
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

	public bool WaitForDebugger(CancellationToken cancellation)
	{
		_readyToRun.Wait(cancellation);
		return !_disposed && !_terminateDap;
	}

	/// <summary>Клиент подключён и приветствие отправлено (attach состоялся).</summary>
	public bool IsAttached => (_interrupt || _dap is not null) && _stream is not null;

	public void SetSourcePaths(IReadOnlyDictionary<string, string> paths)
	{
		lock (_stateLock)
		{
			_sourcePaths = paths;
			if (_dap is { } dap)
				dap.SourcePaths = paths;
		}
	}

	public void Complete(int exitCode) => _dap?.Complete(exitCode);

	public bool ShouldPause(FunctionDef function, int offset, int? line, int frameCount)
	{
		if (_terminateDap)
			return true;
		if (_dap is { } dap)
			return dap.ShouldPause(function, offset, line, frameCount);
		if (_abort)
			return false;
		if (_interrupt)
			return true;
		if (_stream is null || _clientDetached)
			return false;
		return _session.ShouldPause(function, offset, line, frameCount);
	}

	/// <summary>
	/// Программа простаивает (обычно ждёт в <c>await</c>). В DAP-режиме решение принимает
	/// <see cref="DapDebugger"/> (останавливает только явный <c>pause</c>); у консольного
	/// attach команды паузы нет, поэтому просто&nbsp;— <c>false</c>. Запрошенное завершение
	/// процесса останавливает VM и в простое.
	/// </summary>
	public bool ShouldPauseWhileIdle()
	{
		if (_terminateDap)
			return true;
		if (_dap is { } dap)
			return dap.ShouldPauseWhileIdle();
		return false;
	}

	public bool Pause(DebugPauseInfo pause)
	{
		if (_terminateDap)
			return false;
		if (_dap is { } dap)
			return dap.Pause(pause);
		_interrupt = false;
		bool attached = false;
		lock (_stateLock)
		{
			if (_stream is not null)
				attached = true;
		}
		if (!attached)
			return true;

		_session.ResetForPause();
		_pauseFinished.Reset();
		try
		{
			SendEvent("paused", new JsonObject
			{
				["function"] = pause.Function,
				["file"] = pause.SourceFile is { } file ? Path.GetFileName(file) : null,
				["path"] = pause.SourceFile,
				["line"] = pause.Line,
			});
			while (!_abort && !_clientDetached)
			{
				if (!_commands.TryTake(out string? text, 100))
					continue;
				var output = new StringWriter();
				DebugCommandResult result = _session.Execute(text, pause, output);
				string written = output.ToString();
				if (written.Length > 0)
					SendText(written);
				switch (result)
				{
					case DebugCommandResult.Continue:
						SendEvent("resumed", new JsonObject());
						return true;
					case DebugCommandResult.Detach:
						SendEvent("detached", new JsonObject());
						return true;
					case DebugCommandResult.Abort:
						_abort = true;
						SendEnded();
						return false;
					default:
						SendEvent("prompt", new JsonObject());
						break;
				}
			}

			return true;
		}
		finally
		{
			_pauseFinished.Set();
		}
	}

	private void AcceptLoop()
	{
		while (!_abort)
		{
			TcpClient client;
			try
			{
				client = _listener.AcceptTcpClient();
			}
			catch (SocketException)
			{
				break;
			}
			catch (ObjectDisposedException)
			{
				break;
			}
			catch (InvalidOperationException)
			{
				break;
			}

			using (client)
			{
				client.NoDelay = true;
				try
				{
					NetworkStream stream = client.GetStream();
					stream.ReadTimeout = 10_000;
					var reader = new StreamReader(stream, Encoding.UTF8);
					var writer = new StreamWriter(stream, new UTF8Encoding(false))
					{
						AutoFlush = true,
						NewLine = "\n",
					};
					if (!Handshake(reader, writer, out bool dapMode))
						continue;
					stream.ReadTimeout = Timeout.Infinite;
					if (dapMode)
					{
						RunDap(stream, writer);
						continue;
					}
					lock (_stateLock)
					{
						_stream = stream;
						_writer = writer;
					}
					_clientDetached = false;
					DrainCommands();
					// Приветствие и включение остановки — под одним замком, чтобы отладчик
					// не начал паузу раньше, чем клиент узнает, что подключился.
					lock (_stateLock)
					{
						Send(new JsonObject
						{
							["type"] = "welcome",
							["pid"] = _processId,
							["program"] = _program,
						});
						_interrupt = true;
						if (!_clientDetached)
							_readyToRun.Set();
					}
					ReadCommands(reader);
				}
				catch (Exception exception) when (
					exception is IOException or SocketException or ObjectDisposedException or InvalidOperationException)
				{
				}
				finally
				{
					_clientDetached = true;
					_pauseFinished.Wait(TimeSpan.FromSeconds(5));
					lock (_stateLock)
					{
						_stream = null;
						_writer = null;
					}
					_interrupt = false;
					DrainCommands();
					_session.ResetForPause();
				}
			}
		}
	}

	private void RunDap(NetworkStream stream, StreamWriter writer)
	{
		DapDebugger dap;
		lock (_stateLock)
		{
			if (_disposed)
				return;
			_stream = stream;
			writer.WriteLine(new JsonObject { ["type"] = "welcome", ["protocol"] = "dap" }.ToJsonString());
			dap = new DapDebugger(stream, stream, attached: true, sourcePaths: _sourcePaths,
				onConfigured: _readyToRun.Set);
			_dap = dap;
		}
		using (dap)
		{
			dap.WaitForDisconnect();
			if (dap.TerminateTarget)
			{
				_terminateDap = true;
				_readyToRun.Set();
			}
			_dap = null;
		}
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

	private void ReadCommands(StreamReader reader)
	{
		while (!_abort && !_clientDetached)
		{
			string? line = reader.ReadLine();
			if (line is null)
				return;
			try
			{
				JsonNode? message = JsonNode.Parse(line);
				if ((string?)message?["type"] != "command")
					continue;
				if ((string?)message["text"] is { } text)
					_commands.Add(text);
			}
			catch (Exception exception) when (exception is System.Text.Json.JsonException or InvalidOperationException)
			{
				// Битое сообщение клиента не должно ронять отлаживаемую программу.
			}
		}
	}

	private void DrainCommands()
	{
		while (_commands.TryTake(out _))
		{
		}
	}

	private void SendText(string text) =>
		Send(new JsonObject
		{
			["type"] = "output",
			["text"] = text,
		});

	private void SendEvent(string name, JsonObject body) =>
		Send(new JsonObject
		{
			["type"] = name,
			["body"] = body,
		});

	private void SendEnded()
	{
		if (_endedSent)
			return;
		_endedSent = true;
		SendEvent("ended", new JsonObject());
	}

	private void Send(JsonObject message)
	{
		lock (_stateLock)
		{
			if (_writer is null)
				return;
			try
			{
				_writer.WriteLine(message.ToJsonString());
			}
			catch (IOException)
			{
				_clientDetached = true;
			}
			catch (ObjectDisposedException)
			{
				_clientDetached = true;
			}
		}
	}

	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		_readyToRun.Set();
		SendEnded();
		_abort = true;
		_pauseFinished.Set();
		DebugDiscovery.Remove(_processId);
		try
		{
			_listener.Stop();
		}
		catch (SocketException)
		{
		}

		lock (_stateLock)
		{
			_writer = null;
			_stream?.Dispose();
			_stream = null;
		}
	}
}
