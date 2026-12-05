using Kern.Bytecode;
using Kern.Vm.Execution;

namespace Kern.Cli.Debug;

/// <summary>
/// Интерактивный отладчик CLI (docs/DEBUGGER.md): точки останова по файлу/строке/функции,
/// <c>step</c>/<c>next</c>/<c>finish</c>, просмотр локальных слотов по именам, стека кадров
/// и вычисление выражений. Логика команд — в <see cref="DebugSession"/>, чтобы удалённый
/// отладчик вёл себя так же.
/// </summary>
internal sealed class ConsoleDebugger : IDebugHook
{
	private readonly TextReader _input;
	private readonly TextWriter _output;
	private readonly DebugSession _session = new(attached: false);
	private bool _entry = true;

	public ConsoleDebugger(TextReader input, TextWriter output)
	{
		_input = input;
		_output = output;
	}

	public bool ShouldPause(FunctionDef function, int offset, int? line, int frameCount)
	{
		if (_entry)
			return string.Equals(function.Name, "main", StringComparison.Ordinal);
		return _session.ShouldPause(function, offset, line, frameCount);
	}

	public bool Pause(DebugPauseInfo pause)
	{
		_entry = false;
		_session.ResetForPause();
		_output.WriteLine($"остановлено: {DebugSession.Location(pause)}");
		while (true)
		{
			_output.Write("(dbg) ");
			_output.Flush();
			string? text = _input.ReadLine();
			if (text is null)
			{
				_output.WriteLine();
				return false;
			}

			DebugCommandResult result = _session.Execute(text, pause, _output);
			switch (result)
			{
				case DebugCommandResult.Continue:
					return true;
				case DebugCommandResult.Abort:
					return false;
				case DebugCommandResult.Detach:
					return true;
			}
		}
	}
}
