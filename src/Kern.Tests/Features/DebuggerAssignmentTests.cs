using Kern.Binding.Resolution;
using Kern.Cli;
using Kern.Cli.Debug;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Присваивания в отладочной консоли (docs/DEBUGGER.md): локальные переменные и
/// параметры по имени или слоту, приведение чисел, отказ для временных слотов и
/// проверка, что программа видит новое значение после продолжения.
/// </summary>
[Collection("timing")]
public sealed class DebuggerAssignmentTests
{
	[Fact]
	public void Console_assigns_locals_and_reports_invalid_targets()
	{
		KValue[] locals = [KValue.I32(2), KValue.I32(5), KValue.Str("old"), KValue.None, KValue.None, KValue.I32(9)];
		var output = new StringWriter();
		var debugger = new ConsoleDebugger(
			new StringReader(
				"set n = 40\n" +
				"set 1 = x + 1\n" +
				"set s = \"a=b\"\n" +
				"set 0 = 7\n" +
				"set x = \"str\"\n" +
				"set #tmp = 1\n" +
				"set 4 = 1\n" +
				"set 5 = 1\n" +
				"set uninit = 1\n" +
				"set missing = 1\n" +
				"set 99 = 1\n" +
				"set x =\n" +
				"set x = 1 == 1\n" +
				"locals\n" +
				"continue\n"),
			output);
		var pause = new DebugPauseInfo
		{
			Function = "main",
			SourceFile = "main.kern",
			Line = 3,
			Offset = 0,
			FrameCount = 0,
			Stack = [],
			Locals = locals,
			LocalNames = ["n", "x", "s", "uninit", "#tmp", ""],
			ParamCount = 1,
		};

		Assert.True(debugger.Pause(pause));
		string text = output.ToString();
		Assert.Equal(KValue.I32(7), locals[0]);
		Assert.Equal(KValue.I32(6), locals[1]);
		Assert.Equal(KValue.Str("a=b"), locals[2]);
		Assert.Equal(KValue.None, locals[3]);
		Assert.Equal(KValue.None, locals[4]);
		Assert.Equal(KValue.I32(9), locals[5]);
		Assert.Contains("n = 40", text);
		Assert.Contains("1 = 6", text);
		Assert.Contains("s = a=b", text);
		Assert.Contains("нельзя записать значение типа str в переменную типа i32", text);
		Assert.Contains("'#tmp' — синтетический слот", text);
		Assert.Contains("слот 4 — временный", text);
		Assert.Contains("слот 5 — временный", text);
		Assert.Contains("переменная ещё не инициализирована", text);
		Assert.Contains("нет локальной переменной 'missing'", text);
		Assert.Contains("укажите слот 0..5", text);
		Assert.Contains("использование: set <имя|слот> = <выражение>", text);
		Assert.Contains("нельзя записать значение типа bool в переменную типа i32", text);
		Assert.Contains("uninit = <none>", text);
	}

	[Fact]
	public void Console_assigns_unnamed_parameter_by_slot_and_fallback_name()
	{
		KValue[] locals = [KValue.I32(3)];
		var output = new StringWriter();
		var debugger = new ConsoleDebugger(
			new StringReader("set 0 = 8\nprint(param0)\nset param0 = 9\ncontinue\n"),
			output);
		var pause = new DebugPauseInfo
		{
			Function = "main",
			SourceFile = "main.kern",
			Line = 3,
			Offset = 0,
			FrameCount = 0,
			Stack = [],
			Locals = locals,
			LocalNames = [],
			ParamCount = 1,
		};

		Assert.True(debugger.Pause(pause));
		Assert.Equal(KValue.I32(9), locals[0]);
		Assert.Contains("0 = 8", output.ToString());
		Assert.Contains("param0 = 8", output.ToString());
	}

	[Fact]
	public void Console_assignment_updates_captured_cell()
	{
		var cell = new KCell(KValue.I32(1));
		KValue[] locals = [KValue.Obj(cell)];
		var output = new StringWriter();
		var debugger = new ConsoleDebugger(new StringReader("set counter = 5\ncontinue\n"), output);
		var pause = new DebugPauseInfo
		{
			Function = "main",
			SourceFile = "main.kern",
			Line = 3,
			Offset = 0,
			FrameCount = 0,
			Stack = [],
			Locals = locals,
			LocalNames = ["counter"],
			ParamCount = 0,
		};

		Assert.True(debugger.Pause(pause));
		Assert.Equal(KValue.I32(5), cell.Value);
		Assert.Contains("counter = 5", output.ToString());
	}

	[Fact]
	public void Console_assignment_changes_value_seen_by_running_program()
	{
		const string source = """
			fun add(i32 a, i32 b) -> i32 {
				a + b
			}

			fun main() -> i32 {
				i32 x = add(2, 3)
				i32 y = x * 2
				y
			}
			""";

		string file = Path.Combine(Path.GetTempPath(), "kern-debug-assign-run-" + Guid.NewGuid().ToString("N") + ".kern");
		TextReader previous = Console.In;
		try
		{
			File.WriteAllText(file, source);
			Console.SetIn(new StringReader(
				"break 2\n" +
				"break 7\n" +
				"continue\n" +
				"print(a)\n" +
				"set a = 10\n" +
				"continue\n" +
				"print(x)\n" +
				"set x = 100\n" +
				"next\n" +
				"print(y)\n" +
				"continue\n"));
			var stdout = new StringWriter();
			var stderr = new StringWriter();

			int code = KernCli.Run(["debug", file], stdout, stderr);

			string text = stdout.ToString();
			Assert.Equal(200, code);
			Assert.Contains("a = 2", text);
			Assert.Contains("a = 10", text);
			Assert.Contains("x = 13", text);
			Assert.Contains("x = 100", text);
			Assert.Contains("y = 200", text);
			Assert.Equal(string.Empty, stderr.ToString());
		}
		finally
		{
			Console.SetIn(previous);
			File.Delete(file);
		}
	}

	[Fact]
	public void Debug_command_assignment_persists_after_continue()
	{
		const string source = """
			fun main() -> i32 {
				var value = 7
				value * 2
			}
			""";

		string file = Path.Combine(Path.GetTempPath(), "kern-debug-assign-" + Guid.NewGuid().ToString("N") + ".kern");
		TextReader previous = Console.In;
		try
		{
			File.WriteAllText(file, source);
			Console.SetIn(new StringReader("break 3\ncontinue\nset value = 21\ncontinue\n"));
			var stdout = new StringWriter();
			var stderr = new StringWriter();

			int code = KernCli.Run(["debug", file], stdout, stderr);

			Assert.Equal(42, code);
			Assert.Contains("value = 21", stdout.ToString());
			Assert.Equal(string.Empty, stderr.ToString());
		}
		finally
		{
			Console.SetIn(previous);
			File.Delete(file);
		}
	}
}
