using System.Text;

namespace Kern.Cli.Debug;

/// <summary>Передаёт вывод программы в консоль отладки как события DAP.</summary>
internal sealed class DapConsoleWriter(DapDebugger debugger, string category) : TextWriter
{
	public override Encoding Encoding => Encoding.UTF8;
	public override void Write(char value) => debugger.Output(category, value.ToString());
	public override void Write(string? value)
	{
		if (!string.IsNullOrEmpty(value))
			debugger.Output(category, value);
	}

	public override void WriteLine(string? value) => debugger.Output(category, value + NewLine);
	public override void WriteLine() => debugger.Output(category, NewLine);
}
