using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Kern.Bytecode;
using Kern.Vm.Execution;

namespace Kern.Cli.Debug;

/// <summary>Одна сессия DAP поверх переданного транспорта.</summary>
internal sealed partial class DapDebugger : IDebugHook, IDisposable
{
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
	private readonly object? _coordination;
	private readonly Action? _onResumed;
	private volatile bool _terminateTarget;
	private DebugStep? _step;
	private bool _stopOnEntry;
	private bool _entryStop;
	private bool _pauseStop;
	private bool _stepStop;
	private int _pauseRequested;
	private bool _noDebug;
	private bool _entry = true;
	private (string Function, string? SourceFile, int Line, int Offset, int Depth)? _resumed;
	private int _sequence;

	public DapDebugger(Stream input, Stream output, bool attached = false,
		IReadOnlyDictionary<string, string>? sourcePaths = null, Action? onConfigured = null,
		object? coordination = null, Action? onResumed = null)
	{
		_attached = attached;
		_onConfigured = onConfigured;
		_coordination = coordination;
		_onResumed = onResumed;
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
		if (_resumed is { } resumed &&
			resumed.Function == function.Name && resumed.SourceFile == function.SourceFile && resumed.Depth == frameCount)
		{
			if (line == resumed.Line && offset > resumed.Offset && _step is null)
				return false;
			_resumed = null;
		}

		if (_step?.ShouldStop(function, offset, line, frameCount) == true)
		{
			_stepStop = true;
			return true;
		}

		lock (_stateLock)
		{
			if (offset == 0 && _functionBreakpoints.Contains(function.Name))
				return true;
			if (_breakpoints.Count == 0 || line is null || !DebugStep.IsSourcePoint(function, offset, line.Value))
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
		if (!_clientReady.Wait(TimeSpan.FromSeconds(30)) || _output is null)
			return !_abort;
		_resume.Reset();
		NotifyStopped(pause);
		while (!_resume.IsSet && !_abort)
			_resume.Wait(100);
		_resume.Reset();
		lock (_stateLock)
			_current = null;
		return !_abort || _attached && !_terminateTarget;
	}

	internal bool Configured => _configured.IsSet && !_abort && !_noDebug;

	internal void NotifyStopped(DebugPauseInfo pause, bool shared = false)
	{
		bool entry = _entryStop;
		bool requested = _pauseStop;
		bool stepped = _stepStop;
		_entryStop = false;
		_pauseStop = false;
		_stepStop = false;
		_entry = false;
		_step = null;
		_resumed = null;
		Interlocked.Exchange(ref _pauseRequested, 0);
		lock (_stateLock)
			_current = pause;
		SendEvent("stopped", new JsonObject
		{
			["reason"] = entry ? "entry" : requested ? "pause" : stepped ? "step" : shared ? "pause" : "breakpoint",
			["description"] = DebugSession.Location(pause),
			["threadId"] = 1,
			["allThreadsStopped"] = true,
		});
	}

	internal void NotifyContinued(bool initiator)
	{
		if (_current is not { } pause) return;
		_current = null;
		if (initiator) return;
		_step = null;
		_resumed = (pause.Function, pause.SourceFile, pause.Line, pause.Offset, pause.FrameCount);
		SendEvent("continued", new JsonObject { ["threadId"] = 1, ["allThreadsContinued"] = true });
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
				if (_coordination is null)
					HandleRequest(message);
				else
					lock (_coordination)
						HandleRequest(message);
			}
		}
		catch (IOException)
		{
		}
		catch (ObjectDisposedException)
		{
		}
		catch (Exception error) when (error is JsonException or InvalidOperationException or FormatException or ArgumentException)
		{
			// Некорректный запрос отключает только его отправителя.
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
					["supportsSetVariable"] = true,
					["supportsFunctionBreakpoints"] = true,
					["supportsSteppingGranularity"] = true,
					["supportTerminateDebuggee"] = _attached || _coordination is not null,
					["supportsTerminateRequest"] = _attached || _coordination is not null,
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
				Respond(sequence, command, Scopes((int?)arguments?["frameId"] ?? 0));
				break;
			case "variables":
				Respond(sequence, command, Variables((int?)arguments?["variablesReference"] ?? 0));
				break;
			case "evaluate":
				Evaluate(sequence, arguments);
				break;
			case "setVariable":
				SetVariable(sequence, arguments);
				break;
			case "continue":
				Resume(null, sequence, command);
				break;
			case "next":
				Resume(DebugStepMode.Over, sequence, command, (string?)arguments?["granularity"]);
				break;
			case "stepIn":
				Resume(DebugStepMode.Into, sequence, command, (string?)arguments?["granularity"]);
				break;
			case "stepOut":
				Resume(DebugStepMode.Out, sequence, command, (string?)arguments?["granularity"]);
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

	private void Resume(DebugStepMode? mode, int sequence, string command, string? granularity = null)
	{
		if (_coordination is not null && _current is null)
		{
			Respond(sequence, command, success: false, message: "программа уже выполняется");
			return;
		}
		// Снять возможный устаревший запрос паузы: он относится к текущей остановке,
		// а не к следующей (иначе continue сразу же останавливался бы снова).
		Interlocked.Exchange(ref _pauseRequested, 0);
		lock (_stateLock)
		{
			_step = mode is { } step && _current is { } current
				? new DebugStep(current, step, granularity == "instruction") : null;
			_resumed = _current is { } pause
				? (pause.Function, pause.SourceFile, pause.Line, pause.Offset, pause.FrameCount) : null;
		}
		Respond(sequence, command);
		_onResumed?.Invoke();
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

		if (DebugAssignment.TrySplitStatement(expression, out string target, out string right))
		{
			if (DebugAssignment.TryAssign(target, right, pause, out Vm.Values.KValue assigned, out string? assignError))
			{
				Respond(sequence, "evaluate", new JsonObject
				{
					["result"] = Format(assigned),
					["type"] = assigned.TypeName,
					["variablesReference"] = 0,
				});
			}
			else
			{
				Respond(sequence, "evaluate", success: false, message: assignError ?? "ошибка присваивания");
			}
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

	private void SetVariable(int sequence, JsonNode? arguments)
	{
		int reference = (int?)arguments?["variablesReference"] ?? 0;
		string name = (string?)arguments?["name"] ?? "";
		string text = (string?)arguments?["value"] ?? "";
		DebugPauseInfo? pause;
		lock (_stateLock)
			pause = _current;
		if (pause is null)
		{
			Respond(sequence, "setVariable", success: false, message: "программа не остановлена");
			return;
		}
		if (reference <= 0 || (reference - 1) % ScopesPerFrame == 2)
		{
			Respond(sequence, "setVariable", success: false, message: "эта переменная недоступна для записи");
			return;
		}
		int frameIndex = (reference - 1) / ScopesPerFrame;
		if ((uint)frameIndex >= (uint)pause.Stack.Count)
		{
			Respond(sequence, "setVariable", success: false, message: "эта переменная недоступна для записи");
			return;
		}
		DebugFrameInfo frame = pause.Stack[frameIndex];
		bool argumentsScope = (reference - 1) % ScopesPerFrame == 1;
		int first = argumentsScope ? 0 : frame.ParamCount;
		int end = argumentsScope ? frame.ParamCount : frame.Locals.Count;
		for (int slot = first; slot < end && slot < frame.Locals.Count; slot++)
		{
			string? shown = slot < frame.LocalNames.Count && frame.LocalNames[slot].Length > 0
				? frame.LocalNames[slot]
				: argumentsScope ? $"param{slot}" : null;
			if (shown is null || shown.StartsWith('#') || !string.Equals(shown, name, StringComparison.Ordinal))
				continue;
			if (DebugAssignment.TryAssignFrameSlot(pause, frame, slot, text,
				out Vm.Values.KValue value, out string? error))
			{
				Respond(sequence, "setVariable", new JsonObject
				{
					["value"] = Format(value),
					["type"] = value.TypeName,
					["variablesReference"] = 0,
				});
			}
			else
			{
				Respond(sequence, "setVariable", success: false, message: error ?? "ошибка присваивания");
			}
			return;
		}
		Respond(sequence, "setVariable", success: false, message: $"переменная '{name}' не найдена или недоступна для записи");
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
				["instructionPointerReference"] = $"0x{frame.Offset:x}",
				["source"] = new JsonObject
				{
					["name"] = Path.GetFileName(source),
					["path"] = source,
				},
			});
		}

		return new JsonObject { ["stackFrames"] = frames };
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
				if (_attached) _input?.Dispose();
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
		if (_reader?.Join(150) == false || _attached)
			return;
		_clientReady.Dispose();
		_configured.Dispose();
		_resume.Dispose();
	}
}
