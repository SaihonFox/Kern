using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Kern.Bytecode;
using Kern.Vm.Execution;

namespace Kern.Cli.Debug;

/// <summary>
/// Отладчик по протоколу DAP (Debug Adapter Protocol) поверх TCP: <c>kernc debug --dap
/// &lt;порт&gt; ...</c>. Клиент (VS Code, IDE или тест) подключается к loopback-порту и
/// управляет точками останова, шагом, стеком, локальными и выражениями. Сервер живёт в
/// фоновом потоке, поэтому вывод программы не смешивается с сообщениями DAP.
/// </summary>
internal sealed class DapDebugger : IDebugHook, IDisposable
{
	private readonly TcpListener? _listener;
	private readonly ManualResetEventSlim _clientReady = new(false);
	private readonly ManualResetEventSlim _configured = new(false);
	private readonly ManualResetEventSlim _resume = new(false);
	private readonly object _writeLock = new();
	private readonly object _stateLock = new();
	private readonly Dictionary<string, HashSet<int>> _breakpoints = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _functionBreakpoints = new(StringComparer.Ordinal);
	private Stream? _input;
	private Stream? _output;
	private Thread? _reader;
	private DebugPauseInfo? _current;
	private volatile bool _abort;
	private readonly bool _attached;
	private readonly Action? _onConfigured;
	private volatile bool _terminateTarget;
	private Mode _mode = Mode.None;
	private int _depth;
	private bool _stopOnEntry;
	private bool _entryStop;
	private bool _pauseStop;
	private int _pauseRequested;
	private bool _noDebug;
	private bool _entry = true;
	private (string Function, int Line)? _resumed;
	private int _sequence;

	private enum Mode
	{
		None,
		Step,
		Next,
		Finish,
	}

	public DapDebugger(int port)
	{
		_listener = new TcpListener(IPAddress.Loopback, port);
		_listener.Start();
		AcceptClient();
		// Клиент DAP сначала присылает initialize/launch/setBreakpoints; программу
		// запускаем только после configurationDone, иначе она успеет завершиться.
		_configured.Wait(TimeSpan.FromSeconds(30));
	}

	public DapDebugger(Stream input, Stream output, bool attached = false,
		IReadOnlyDictionary<string, string>? sourcePaths = null, Action? onConfigured = null)
	{
		_attached = attached;
		_onConfigured = onConfigured;
		if (sourcePaths is not null)
			SourcePaths = sourcePaths;
		StartReader(input, output);
	}

	public bool WaitForLaunch() => _configured.Wait(TimeSpan.FromSeconds(30)) && !_abort;

	public bool TerminateTarget => _terminateTarget;

	public void WaitForDisconnect() => _reader?.Join();

	public IReadOnlyDictionary<string, string> SourcePaths { get; set; } = new Dictionary<string, string>();

	public void Output(string category, string value) =>
		SendEvent("output", new JsonObject { ["category"] = category, ["output"] = value });

	public void Complete(int exitCode)
	{
		SendEvent("exited", new JsonObject { ["exitCode"] = exitCode });
		SendEvent("terminated", new JsonObject());
	}

	public bool ShouldPause(FunctionDef function, int offset, int? line, int frameCount)
	{
		if (_attached && _terminateTarget)
			return true;
		if (_abort || _noDebug || _attached && !_configured.IsSet)
			return false;
		if (_entry && string.Equals(function.Name, "main", StringComparison.Ordinal))
		{
			_entry = false;
			if (_stopOnEntry)
			{
				_entryStop = true;
				return true;
			}
		}

		if (Interlocked.Exchange(ref _pauseRequested, 0) == 1)
		{
			_pauseStop = true;
			return true;
		}
		if (_mode == Mode.Step)
			return true;
		if (_mode == Mode.Next && frameCount <= _depth)
			return true;
		if (_mode == Mode.Finish && frameCount < _depth)
			return true;
		if (_resumed is { } resumed &&
			string.Equals(resumed.Function, function.Name, StringComparison.Ordinal))
		{
			if (line == resumed.Line)
				return false;
			_resumed = null;
		}

		lock (_stateLock)
		{
			if (_functionBreakpoints.Contains(function.Name))
				return true;
			if (_breakpoints.Count == 0 || line is null)
				return false;
			foreach (var (file, lines) in _breakpoints)
			{
				if (!lines.Contains(line.Value))
					continue;
				string? source = SourcePath(function.SourceFile);
				if (file.Length == 0 || string.Equals(file, source, PathComparison) ||
					!Path.IsPathFullyQualified(file) && Path.GetFileName(file) == Path.GetFileName(source))
					return true;
			}
		}

		return false;
	}

	/// <summary>
	/// Программа простаивает (ждёт внешнего события в <c>await</c>): остановиться может только
	/// явный запрос <c>pause</c>. Точки останова и шаг в простое не срабатывают — инструкций
	/// нет, и повторная остановка без прогресса зациклила бы VM.
	/// </summary>
	public bool ShouldPauseWhileIdle()
	{
		if (_abort || _noDebug || _attached && !_configured.IsSet)
			return false;
		if (Interlocked.Exchange(ref _pauseRequested, 0) != 1)
			return false;
		_pauseStop = true;
		return true;
	}

	public bool Pause(DebugPauseInfo pause)
	{
		if (_abort)
			return _attached && !_terminateTarget;
		bool entry = _entryStop;
		bool requested = _pauseStop;
		_entryStop = false;
		_pauseStop = false;
		_entry = false;
		_mode = Mode.None;
		_resumed = null;
		if (!_clientReady.Wait(TimeSpan.FromSeconds(30)) || _output is null)
			return !_abort;

		_resume.Reset();
		lock (_stateLock)
			_current = pause;
		SendEvent("stopped", new JsonObject
		{
			["reason"] = entry ? "entry" : requested ? "pause" : "breakpoint",
			["threadId"] = 1,
			["allThreadsStopped"] = true,
		});
		while (!_resume.IsSet)
		{
			if (_abort)
				break;
			_resume.Wait(100);
		}
		_resume.Reset();
		lock (_stateLock)
			_current = null;
		return !_abort || _attached && !_terminateTarget;
	}

	private void AcceptClient()
	{
		try
		{
			TcpClient client = _listener!.AcceptTcpClient();
			client.NoDelay = true;
			var stream = client.GetStream();
			StartReader(stream, stream);
		}
		catch (SocketException)
		{
			_abort = true;
		}
		catch (ObjectDisposedException)
		{
			_abort = true;
		}
	}

	private void StartReader(Stream input, Stream output)
	{
		_input = input;
		_output = output;
		_clientReady.Set();
		_reader = new Thread(ReadLoop) { IsBackground = true, Name = "kern-dap-reader" };
		_reader.Start();
	}

	private void ReadLoop()
	{
		try
		{
			while (!_abort && _input is not null)
			{
				JsonNode? message = ReadMessage(_input);
				if (message is null)
					break;
				if (!string.Equals((string?)message["type"], "request", StringComparison.Ordinal))
					continue;
				HandleRequest(message);
			}
		}
		catch (IOException)
		{
		}
		catch (ObjectDisposedException)
		{
		}
		catch (JsonException)
		{
		}
		finally
		{
			_abort = true;
			_resume.Set();
			_configured.Set();
		}
	}

	private void HandleRequest(JsonNode request)
	{
		int sequence = (int?)request["seq"] ?? 0;
		string command = (string?)request["command"] ?? "";
		JsonNode? arguments = request["arguments"];

		switch (command)
		{
			case "initialize":
				Respond(sequence, command, new JsonObject
				{
					["supportsConfigurationDoneRequest"] = true,
					["supportsEvaluateForHovers"] = true,
					["supportsSetVariable"] = false,
					["supportsFunctionBreakpoints"] = true,
					["supportTerminateDebuggee"] = _attached,
					["supportsTerminateRequest"] = _attached,
				});
				break;
			case "launch":
			case "attach":
				if (_attached && command != "attach")
				{
					Respond(sequence, command, success: false, message: "ожидался запрос attach");
					break;
				}
				_stopOnEntry = (bool?)arguments?["stopOnEntry"] ?? false;
				_noDebug = (bool?)arguments?["noDebug"] ?? false;
				Respond(sequence, command);
				SendEvent("initialized", new JsonObject());
				break;
			case "configurationDone":
				Respond(sequence, command);
				if (_attached && !_configured.IsSet)
					Interlocked.Exchange(ref _pauseRequested, 1);
				_configured.Set();
				if (!_abort)
					_onConfigured?.Invoke();
				break;
			case "setBreakpoints":
				Respond(sequence, command, new JsonObject { ["breakpoints"] = SetBreakpoints(arguments) });
				break;
			case "setFunctionBreakpoints":
				lock (_stateLock)
				{
					_functionBreakpoints.Clear();
					foreach (JsonNode? item in (arguments?["breakpoints"] as JsonArray) ?? [])
						if ((string?)item?["name"] is { Length: > 0 } name)
							_functionBreakpoints.Add(name);
				}
				Respond(sequence, command, new JsonObject { ["breakpoints"] = new JsonArray() });
				break;
			case "setExceptionBreakpoints":
				Respond(sequence, command);
				break;
			case "threads":
				Respond(sequence, command, new JsonObject
				{
					["threads"] = new JsonArray(new JsonObject
					{
						["id"] = 1,
						["name"] = "main",
					}),
				});
				break;
			case "stackTrace":
				Respond(sequence, command, StackTrace());
				break;
			case "scopes":
				Respond(sequence, command, new JsonObject
				{
					["scopes"] = new JsonArray(new JsonObject
					{
						["name"] = "Локальные",
						["variablesReference"] = 1,
						["expensive"] = false,
					}),
				});
				break;
			case "variables":
				Respond(sequence, command, Variables());
				break;
			case "evaluate":
				Evaluate(sequence, arguments);
				break;
			case "continue":
				Resume(Mode.None, sequence, command);
				break;
			case "next":
			case "stepIn":
				Resume(Mode.Step, sequence, command);
				break;
			case "stepOut":
				Resume(Mode.Finish, sequence, command);
				break;
			case "pause":
				Respond(sequence, command);
				// Запрос паузы не теряется, даже если VM ещё не успела снять текущую
				// остановку после continue: следующий шаг цикла или простой его увидит.
				Interlocked.Exchange(ref _pauseRequested, 1);
				break;
			case "disconnect":
			case "terminate":
				_terminateTarget = command == "terminate" || (bool?)arguments?["terminateDebuggee"] == true;
				Respond(sequence, command);
				_abort = true;
				_resume.Set();
				_configured.Set();
				break;
			default:
				Respond(sequence, command);
				break;
		}
	}

	private JsonArray SetBreakpoints(JsonNode? arguments)
	{
		string path = (string?)arguments?["source"]?["path"] ?? "";
		if (Path.IsPathFullyQualified(path))
			path = Path.GetFullPath(path);
		var lines = new HashSet<int>();
		var result = new JsonArray();
		foreach (JsonNode? item in (arguments?["breakpoints"] as JsonArray) ?? [])
		{
			int line = (int?)item?["line"] ?? 0;
			result.Add(new JsonObject { ["verified"] = line > 0, ["line"] = line });
			if (line > 0)
				lines.Add(line);
		}
		lock (_stateLock)
		{
			if (lines.Count == 0)
				_breakpoints.Remove(path);
			else
				_breakpoints[path] = lines;
		}
		return result;
	}

	private static StringComparison PathComparison =>
		OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

	private string? SourcePath(string? file) => string.IsNullOrEmpty(file) ? null
		: SourcePaths.GetValueOrDefault(file) ?? Path.GetFullPath(file);

	private void Resume(Mode mode, int sequence, string command)
	{
		// Снять возможный устаревший запрос паузы: он относится к текущей остановке,
		// а не к следующей (иначе continue сразу же останавливался бы снова).
		Interlocked.Exchange(ref _pauseRequested, 0);
		lock (_stateLock)
		{
			_mode = mode;
			_depth = _current?.FrameCount ?? 0;
			_resumed = mode == Mode.None && _current is { } current
				? (current.Function, current.Line)
				: null;
		}
		Respond(sequence, command);
		_resume.Set();
	}

	private void Evaluate(int sequence, JsonNode? arguments)
	{
		string expression = (string?)arguments?["expression"] ?? "";
		DebugPauseInfo? pause;
		lock (_stateLock)
			pause = _current;
		if (pause is null)
		{
			Respond(sequence, "evaluate", success: false, message: "программа не остановлена");
			return;
		}

		if (DebugExpression.TryEvaluate(expression, pause, out Vm.Values.KValue value, out string? error))
		{
			Respond(sequence, "evaluate", new JsonObject
			{
				["result"] = Format(value),
				["type"] = value.TypeName,
				["variablesReference"] = 0,
			});
			return;
		}

		Respond(sequence, "evaluate", success: false, message: error ?? "ошибка выражения");
	}

	private JsonObject StackTrace()
	{
		DebugPauseInfo? pause;
		lock (_stateLock)
			pause = _current;
		var frames = new JsonArray();
		if (pause is null)
			return new JsonObject { ["stackFrames"] = frames };
		for (var index = 0; index < pause.Stack.Count; index++)
		{
			DebugFrameInfo frame = pause.Stack[index];
			string? source = SourcePath(frame.SourceFile);
			frames.Add(new JsonObject
			{
				["id"] = index,
				["name"] = frame.Function,
				["line"] = frame.Line,
				["column"] = 1,
				["source"] = new JsonObject
				{
					["name"] = Path.GetFileName(source),
					["path"] = source,
				},
			});
		}

		return new JsonObject { ["stackFrames"] = frames };
	}

	private JsonObject Variables()
	{
		DebugPauseInfo? pause;
		lock (_stateLock)
			pause = _current;
		var variables = new JsonArray();
		if (pause is not null)
			for (var slot = 0; slot < pause.Locals.Count; slot++)
			{
				string name = slot < pause.LocalNames.Count && pause.LocalNames[slot].Length > 0
					? pause.LocalNames[slot]
					: slot < pause.ParamCount ? $"param{slot}" : $"slot{slot}";
				Vm.Values.KValue value = pause.Locals[slot];
				variables.Add(new JsonObject
				{
					["name"] = name,
					["value"] = Format(value),
					["type"] = value.TypeName,
					["variablesReference"] = 0,
				});
			}

		return new JsonObject { ["variables"] = variables };
	}

	private void SendEvent(string name, JsonObject body)
	{
		Send(new JsonObject
		{
			["seq"] = Interlocked.Increment(ref _sequence),
			["type"] = "event",
			["event"] = name,
			["body"] = body,
		});
	}

	private void Respond(int requestSequence, string command, JsonObject? body = null)
	{
		var message = new JsonObject
		{
			["seq"] = Interlocked.Increment(ref _sequence),
			["type"] = "response",
			["request_seq"] = requestSequence,
			["success"] = true,
			["command"] = command,
		};
		if (body is not null)
			message["body"] = body;
		Send(message);
	}

	private void Respond(int requestSequence, string command, bool success, string message)
	{
		Send(new JsonObject
		{
			["seq"] = Interlocked.Increment(ref _sequence),
			["type"] = "response",
			["request_seq"] = requestSequence,
			["success"] = success,
			["command"] = command,
			["message"] = message,
		});
	}

	private void Send(JsonObject message)
	{
		if (_output is null)
			return;
		byte[] body = Encoding.UTF8.GetBytes(message.ToJsonString());
		lock (_writeLock)
		{
			try
			{
				byte[] header = Encoding.ASCII.GetBytes($"Content-Length: {body.Length}\r\n\r\n");
				_output.Write(header);
				_output.Write(body);
				_output.Flush();
			}
			catch (IOException)
			{
				_abort = true;
			}
			catch (ObjectDisposedException)
			{
				_abort = true;
			}
		}
	}

	private static JsonNode? ReadMessage(Stream stream)
	{
		int length = -1;
		while (true)
		{
			string? line = ReadLine(stream);
			if (line is null)
				return null;
			if (line.Length == 0)
				break;
			if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase) &&
				int.TryParse(line["Content-Length:".Length..].Trim(), out int parsed))
				length = parsed;
		}

		if (length < 0)
			return null;
		var body = new byte[length];
		var read = 0;
		while (read < length)
		{
			int chunk = stream.Read(body, read, length - read);
			if (chunk <= 0)
				return null;
			read += chunk;
		}

		return JsonNode.Parse(body);
	}

	private static string? ReadLine(Stream stream)
	{
		var builder = new StringBuilder();
		while (true)
		{
			int value = stream.ReadByte();
			if (value < 0)
				return null;
			if (value == '\n')
				return builder.ToString().TrimEnd('\r');
			builder.Append((char)value);
		}
	}

	private static string Format(Vm.Values.KValue value) =>
		value.Kind == Vm.Values.ValueKind.None ? "<none>" : value.ToString() ?? value.TypeName;

	public void Dispose()
	{
		_abort = true;
		_resume.Set();
		_input?.Dispose();
		if (!ReferenceEquals(_input, _output))
			_output?.Dispose();
		_listener?.Stop();
		if (_reader?.Join(150) == false || _attached)
			return;
		_clientReady.Dispose();
		_configured.Dispose();
		_resume.Dispose();
	}
}
