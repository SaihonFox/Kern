using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Cli.Debug;

/// <summary>Что делать после команды отладчика.</summary>
internal enum DebugCommandResult
{
	/// <summary>Остаться на паузе и читать следующую команду.</summary>
	Stay,

	/// <summary>Продолжить выполнение программы.</summary>
	Continue,

	/// <summary>Прервать программу (<see cref="DebugAbortedException"/>).</summary>
	Abort,

	/// <summary>Отключиться от процесса, оставив его работать (режим attach).</summary>
	Detach,
}

/// <summary>
/// Общая логика отладчика: точки останова, шаг и команды. Используется и локальным
/// <see cref="ConsoleDebugger"/>, и удалённым <see cref="RemoteDebugHost"/>, поэтому
/// текст команд и формат вывода у них совпадают.
/// </summary>
internal sealed class DebugSession
{
	private sealed record Breakpoint(int Id, string? File, int? Line, string? Function)
	{
		public bool Matches(FunctionDef function, int offset, int line)
		{
			if (Function is not null)
				return offset == 0 && string.Equals(Function, function.Name, StringComparison.Ordinal);
			if (Line is null || Line != line || !DebugStep.IsSourcePoint(function, offset, line))
				return false;
			if (File is null)
				return true;
			return string.Equals(Path.GetFileName(File), Path.GetFileName(function.SourceFile), StringComparison.OrdinalIgnoreCase) ||
				string.Equals(File, function.SourceFile, StringComparison.OrdinalIgnoreCase);
		}

		public string Describe() => Function is not null
			? $"функция {Function}"
			: $"{File ?? "текущий файл"}:{Line}";
	}

	private sealed record Resumed(string Function, string? SourceFile, int? Line, int Offset, int Depth);

	private readonly bool _attached;
	private readonly List<Breakpoint> _breakpoints = [];
	private DebugStep? _step;
	private Resumed? _resumed;

	/// <param name="attached">
	/// <c>true</c> — отладчик подключён к чужому процессу: <c>quit</c> отключается, а не
	/// завершает программу.
	/// </param>
	public DebugSession(bool attached)
	{
		_attached = attached;
	}

	public bool ShouldPause(FunctionDef function, int offset, int? line, int frameCount)
	{
		if (_resumed is { } resumed &&
			string.Equals(resumed.Function, function.Name, StringComparison.Ordinal) &&
			string.Equals(resumed.SourceFile, function.SourceFile, StringComparison.Ordinal) &&
			resumed.Depth == frameCount)
		{
			if (resumed.Line == line && offset > resumed.Offset && _step is null)
				return false;
			_resumed = null;
		}
		if (_step?.ShouldStop(function, offset, line, frameCount) == true)
			return true;
		foreach (Breakpoint breakpoint in _breakpoints)
			if (breakpoint.Matches(function, offset, line ?? 0))
				return true;
		return false;
	}

	/// <summary>Сбросить режим шага перед новой остановкой (как в начале <c>Pause</c>).</summary>
	public void ResetForPause()
	{
		_step = null;
		_resumed = null;
	}

	/// <summary>Выполнить одну команду и записать её вывод в <paramref name="output"/>.</summary>
	public DebugCommandResult Execute(string text, DebugPauseInfo pause, TextWriter output)
	{
		text = text.Trim();
		if (text.Length == 0)
			text = "continue";
		bool call = TryParseCall(text, out string command, out string argument);
		if (!call)
		{
			int space = text.IndexOf(' ');
			command = (space < 0 ? text : text[..space]).ToLowerInvariant();
			argument = space < 0 ? string.Empty : text[(space + 1)..].Trim();
		}
		switch (command)
		{
			case "c" or "cont" or "continue":
				_step = null;
				_resumed = new Resumed(pause.Function, pause.SourceFile, pause.Line, pause.Offset, pause.FrameCount);
				return DebugCommandResult.Continue;
			case "s" or "step":
				_step = new DebugStep(pause, DebugStepMode.Into);
				return DebugCommandResult.Continue;
			case "n" or "next":
				_step = new DebugStep(pause, DebugStepMode.Over);
				return DebugCommandResult.Continue;
			case "f" or "finish":
				_step = new DebugStep(pause, DebugStepMode.Out);
				return DebugCommandResult.Continue;
			case "b" or "break":
				AddBreakpoint(argument, pause, output);
				return DebugCommandResult.Stay;
			case "d" or "delete":
				DeleteBreakpoint(argument, output);
				return DebugCommandResult.Stay;
			case "i" or "info":
				PrintBreakpoints(output);
				return DebugCommandResult.Stay;
			case "l" or "locals":
				PrintLocals(pause, output);
				return DebugCommandResult.Stay;
			case "bt" or "where" or "stack":
				PrintStack(pause, output);
				return DebugCommandResult.Stay;
			case "p" or "print":
				if (!call)
				{
					output.WriteLine("print — функция: нужны скобки, print(<выражение>)");
					return DebugCommandResult.Stay;
				}
				PrintValue(argument, pause, output);
				return DebugCommandResult.Stay;
			case "set" or "assign":
				if (!DebugAssignment.TrySplit(argument, out string target, out string expression))
				{
					output.WriteLine("использование: set <имя|слот> = <выражение>");
					return DebugCommandResult.Stay;
				}
				Assign(target, expression, pause, output);
				return DebugCommandResult.Stay;
			case "h" or "help" or "?":
				PrintHelp(output);
				return DebugCommandResult.Stay;
			case "q" or "quit" or "exit":
				return _attached ? DebugCommandResult.Detach : DebugCommandResult.Abort;
			case "detach" or "disconnect":
				if (_attached)
					return DebugCommandResult.Detach;
				output.WriteLine("отключение доступно только при attach");
				return DebugCommandResult.Stay;
			case "terminate":
				return DebugCommandResult.Abort;
			default:
				if (DebugAssignment.TrySplit(text, out string assignTarget, out string assignExpression))
				{
					Assign(assignTarget, assignExpression, pause, output);
					return DebugCommandResult.Stay;
				}
				output.WriteLine($"неизвестная команда '{command}'; help — список");
				return DebugCommandResult.Stay;
		}
	}

	private static void Assign(string target, string expression, DebugPauseInfo pause, TextWriter output)
	{
		if (DebugAssignment.TryAssign(target, expression, pause, out KValue value, out string? error))
			output.WriteLine($"{target} = {Format(value)}");
		else
			output.WriteLine($"не удалось присвоить '{target}': {error}");
	}

	/// <summary>
	/// Разобрать командную строку как вызов: имя и аргумент в скобках. Пробелы между
	/// именем и <c>(</c> допустимы. Если после закрывающей скобки есть текст, строка
	/// разбирается обычным способом, чтобы команда показала подсказку.
	/// </summary>
	private static bool TryParseCall(string text, out string command, out string argument)
	{
		command = string.Empty;
		argument = string.Empty;
		int index = 0;
		while (index < text.Length && (char.IsLetter(text[index]) || text[index] == '_'))
			index++;
		if (index == 0)
			return false;
		command = text[..index].ToLowerInvariant();
		while (index < text.Length && char.IsWhiteSpace(text[index]))
			index++;
		if (index >= text.Length || text[index] != '(')
			return false;

		int depth = 0;
		int start = index + 1;
		while (index < text.Length)
		{
			char symbol = text[index];
			if (symbol is '"' or '\'')
			{
				if (!SkipQuoted(text, ref index))
					return false;
				continue;
			}
			if (symbol == '(')
			{
				depth++;
				index++;
				continue;
			}
			if (symbol == ')')
			{
				depth--;
				index++;
				if (depth == 0)
				{
					argument = text[start..(index - 1)].Trim();
					return text[index..].Trim().Length == 0;
				}
				continue;
			}
			index++;
		}

		return false;
	}

	/// <summary>Пропустить строковый или char-литерал вместе с кавычками.</summary>
	private static bool SkipQuoted(string text, ref int index)
	{
		char quote = text[index++];
		while (index < text.Length)
		{
			char symbol = text[index++];
			if (symbol == '\\' && index < text.Length)
			{
				index++;
				continue;
			}
			if (symbol == quote)
				return true;
		}

		return false;
	}

	private void AddBreakpoint(string argument, DebugPauseInfo pause, TextWriter output)
	{
		if (argument.Length == 0)
		{
			output.WriteLine("использование: break <строка> | break <файл>:<строка> | break <функция>");
			return;
		}

		int colon = argument.LastIndexOf(':');
		if (colon > 0 && int.TryParse(argument[(colon + 1)..], out int fileLine) && fileLine > 0)
		{
			Add(new Breakpoint(NextId(), argument[..colon], fileLine, null), output);
			return;
		}
		if (int.TryParse(argument, out int line) && line > 0)
		{
			Add(new Breakpoint(NextId(), pause.SourceFile, line, null), output);
			return;
		}
		Add(new Breakpoint(NextId(), null, null, argument), output);
	}

	private void Add(Breakpoint breakpoint, TextWriter output)
	{
		_breakpoints.Add(breakpoint);
		output.WriteLine($"точка останова {breakpoint.Id}: {breakpoint.Describe()}");
	}

	private void DeleteBreakpoint(string argument, TextWriter output)
	{
		if (argument.Equals("all", StringComparison.OrdinalIgnoreCase) || argument == "*")
		{
			_breakpoints.Clear();
			output.WriteLine("все точки останова удалены");
			return;
		}
		if (!int.TryParse(argument, out int id) ||
			_breakpoints.RemoveAll(breakpoint => breakpoint.Id == id) == 0)
		{
			output.WriteLine($"нет точки останова '{argument}'");
			return;
		}
		output.WriteLine($"точка останова {id} удалена");
	}

	private void PrintBreakpoints(TextWriter output)
	{
		if (_breakpoints.Count == 0)
		{
			output.WriteLine("точек останова нет");
			return;
		}
		foreach (Breakpoint breakpoint in _breakpoints)
			output.WriteLine($"{breakpoint.Id}: {breakpoint.Describe()}");
	}

	private static void PrintLocals(DebugPauseInfo pause, TextWriter output)
	{
		if (pause.Locals.Count == 0)
		{
			output.WriteLine("(нет локальных слотов)");
			return;
		}
		for (var slot = 0; slot < pause.Locals.Count; slot++)
			output.WriteLine($"{SlotName(pause.LocalNames, slot, pause.ParamCount)} = {Format(pause.Locals[slot])}");
	}

	private static void PrintStack(DebugPauseInfo pause, TextWriter output)
	{
		for (var index = 0; index < pause.Stack.Count; index++)
		{
			DebugFrameInfo frame = pause.Stack[index];
			output.WriteLine($"#{index} {Location(frame)}");
		}
	}

	private static void PrintValue(string argument, DebugPauseInfo pause, TextWriter output)
	{
		if (argument.Length == 0)
			return;

		if (int.TryParse(argument, out int slot))
		{
			if (slot < 0 || slot >= pause.Locals.Count)
			{
				output.WriteLine($"укажите слот 0..{pause.Locals.Count - 1}");
				return;
			}
			output.WriteLine($"[{slot}] {SlotName(pause.LocalNames, slot, pause.ParamCount)} = {Format(pause.Locals[slot])}");
			return;
		}

		for (var index = 0; index < pause.LocalNames.Count; index++)
		{
			if (!string.Equals(pause.LocalNames[index], argument, StringComparison.Ordinal) ||
				index >= pause.Locals.Count)
				continue;
			output.WriteLine($"{argument} = {Format(pause.Locals[index])}");
			return;
		}

		if (DebugExpression.TryEvaluate(argument, pause, out KValue value, out string? error))
			output.WriteLine($"{argument} = {Format(value)}");
		else
			output.WriteLine($"не удалось вычислить '{argument}': {error}");
	}

	/// <summary>Имя слота: из <c>.kbc</c>, иначе запасное <c>paramN</c>/<c>slotN</c>.</summary>
	private static string SlotName(IReadOnlyList<string> names, int slot, int paramCount)
	{
		if (slot < names.Count && names[slot].Length > 0)
			return names[slot];
		return slot < paramCount ? $"param{slot}" : $"slot{slot}";
	}

	private void PrintHelp(TextWriter output)
	{
		output.WriteLine("команды:");
		output.WriteLine("  continue|c        продолжить до следующей точки останова");
		output.WriteLine("  step|s            следующая строка с входом в вызов");
		output.WriteLine("  next|n            следующая строка без входа в вызов");
		output.WriteLine("  finish|f          до возврата из текущего кадра");
		output.WriteLine("  break|b <…>       точка останова: строка, файл:строка или функция");
		output.WriteLine("  delete|d <id|all> удалить точку останова");
		output.WriteLine("  info|i            список точек останова");
		output.WriteLine("  locals|l          локальные слоты текущего кадра");
		output.WriteLine("  stack|bt          стек кадров");
		output.WriteLine("  print(<выражение>) значение локальной переменной, слота или выражения");
		output.WriteLine("  set <имя|слот> = <выражение>");
		output.WriteLine("                    изменить локальную переменную или параметр кадра");
		if (_attached)
		{
			output.WriteLine("  detach|quit       отключиться, программа продолжит работу");
			output.WriteLine("  terminate         завершить программу");
		}
		else
		{
			output.WriteLine("  quit|q            прервать программу");
		}
	}

	private int NextId() => _breakpoints.Count == 0 ? 1 : _breakpoints.Max(breakpoint => breakpoint.Id) + 1;

	internal static string Location(DebugPauseInfo pause) =>
		$"{ShortFile(pause.SourceFile)}:{pause.Line} в {pause.Function}";

	private static string Location(DebugFrameInfo frame) =>
		$"{ShortFile(frame.SourceFile)}:{frame.Line} в {frame.Function}";

	private static string ShortFile(string? file) =>
		string.IsNullOrEmpty(file) ? "<нет файла>" : Path.GetFileName(file);

	internal static string Format(KValue value) =>
		value.Kind == ValueKind.None ? "<none>" : value.ToString() ?? value.TypeName;
}
