using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli;
using Kern.Cli.Debug;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Отладчик (docs/DEBUGGER.md): VM-хук <see cref="IDebugHook"/>, интерактивные команды
/// <see cref="ConsoleDebugger"/> и команда <c>kernc debug</c>.
/// </summary>
[Collection("timing")]
public sealed class DebuggerTests
{
	private const string Source = """
		fun add(i32 a, i32 b) -> i32 a + b

		fun main() -> i32 {
			i32 x = add(2, 3)
			i32 y = x * 2
			y
		}
		""";

	[Fact]
	public void Debug_hook_pauses_on_a_function_and_sees_parameters_and_stack()
	{
		var hook = new TestHook("add");
		var interpreter = new Interpreter(
			StdPipeline.Compile(Source).Module,
			new NativeResolver(StdPipeline.Catalog()))
		{
			Debugger = hook,
		};

		KValue result = interpreter.Run("main");

		Assert.Equal(KValue.I32(10), result);
		Assert.Equal(1, hook.Pauses);
		Assert.NotNull(hook.Last);
		Assert.Equal(KValue.I32(2), hook.Last!.Locals[0]);
		Assert.Equal(KValue.I32(3), hook.Last.Locals[1]);
		Assert.Contains(hook.Last.Stack, frame => frame.Function == "main");
	}

	[Fact]
	public void Debug_hook_can_abort_execution()
	{
		var hook = new TestHook("main") { Stop = true };
		var interpreter = new Interpreter(
			StdPipeline.Compile(Source).Module,
			new NativeResolver(StdPipeline.Catalog()))
		{
			Debugger = hook,
		};

		Assert.Throws<DebugAbortedException>(() => interpreter.Run("main"));
	}

	[Fact]
	public void Local_names_survive_kbc_roundtrip_and_reach_the_debugger()
	{
		KbcModule module = StdPipeline.Compile(Source).Module;
		KbcModule stored = KbcReader.Read(KbcWriter.Write(module));

		FunctionDef add = stored.FunctionPool.First(function => function.Name == "add");
		Assert.Equal(["a", "b"], add.LocalNames);
		FunctionDef main = stored.FunctionPool.First(function => function.Name == "main");
		Assert.Contains("x", main.LocalNames);
		Assert.Contains("y", main.LocalNames);

		var hook = new TestHook("add");
		var interpreter = new Interpreter(stored, new NativeResolver(StdPipeline.Catalog()))
		{
			Debugger = hook,
		};
		Assert.Equal(KValue.I32(10), interpreter.Run("main"));
		Assert.Equal(["a", "b"], hook.Last!.LocalNames);
	}

	[Fact]
	public void Console_debugger_prints_locals_by_name()
	{
		var output = new StringWriter();
		var debugger = new ConsoleDebugger(
			new StringReader("locals\nprint(value)\ncontinue\n"),
			output);
		var pause = new DebugPauseInfo
		{
			Function = "main",
			SourceFile = "main.kern",
			Line = 3,
			Offset = 0,
			FrameCount = 0,
			Stack = [],
			Locals = [KValue.I32(7)],
			LocalNames = ["value"],
			ParamCount = 0,
		};

		Assert.True(debugger.Pause(pause));
		string text = output.ToString();
		Assert.Contains("value = 7", text);
		Assert.DoesNotContain("slot0", text);
	}

	[Fact]
	public void Console_debugger_evaluates_simple_expressions()
	{
		var output = new StringWriter();
		var debugger = new ConsoleDebugger(
			new StringReader("print(value + 1)\nprint(value * 2 - 1)\nprint(\"x\" + \"y\")\ncontinue\n"),
			output);
		var pause = new DebugPauseInfo
		{
			Function = "main",
			SourceFile = "main.kern",
			Line = 3,
			Offset = 0,
			FrameCount = 0,
			Stack = [],
			Locals = [KValue.I32(7)],
			LocalNames = ["value"],
			ParamCount = 0,
		};

		Assert.True(debugger.Pause(pause));
		string text = output.ToString();
		Assert.Contains("value + 1 = 8", text);
		Assert.Contains("value * 2 - 1 = 13", text);
		Assert.Contains("\"x\" + \"y\" = xy", text);
	}

	[Fact]
	public void Console_debugger_print_requires_call_parentheses()
	{
		var output = new StringWriter();
		var debugger = new ConsoleDebugger(
			new StringReader(
				"print value\n" +
				"print\n" +
				"print()\n" +
				"print (value)\n" +
				"p(value)\n" +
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
			Locals = [KValue.I32(7)],
			LocalNames = ["value"],
			ParamCount = 0,
		};

		Assert.True(debugger.Pause(pause));
		string text = output.ToString();
		Assert.Equal(2, Count(text, "нужны скобки"));
		Assert.Equal(2, Count(text, "value = 7"));
		Assert.DoesNotContain("не удалось вычислить", text);
	}

	private static int Count(string text, string value)
	{
		var count = 0;
		for (int index = text.IndexOf(value, StringComparison.Ordinal); index >= 0;
			index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
			count++;
		return count;
	}

	[Fact]
	public void Console_debugger_evaluates_fields_and_method_calls()
	{
		const string source = """
			type Point(i32 x) {
				fun double() -> i32 x * 2
			}

			fun main() -> i32 {
				var point = Point(21)
				point.double()
			}
			""";

		string file = Path.Combine(Path.GetTempPath(), "kern-debug-" + Guid.NewGuid().ToString("N") + ".kern");
		TextReader previous = Console.In;
		try
		{
			File.WriteAllText(file, source);
			Console.SetIn(new StringReader("break 7\ncontinue\nprint(point.x)\nprint(point.double())\ncontinue\n"));
			var stdout = new StringWriter();
			var stderr = new StringWriter();

			_ = KernCli.Run(["debug", file], stdout, stderr);

			string text = stdout.ToString();
			Assert.Contains("point.x = 21", text);
			Assert.Contains("point.double() = 42", text);
		}
		finally
		{
			Console.SetIn(previous);
			File.Delete(file);
		}
	}

	[Fact]
	public void Console_debugger_evaluates_list_literals()
	{
		var output = new StringWriter();
		var debugger = new ConsoleDebugger(
			new StringReader("print([1, 2].len)\nprint([10, 20][1])\nprint([].len)\ncontinue\n"),
			output);
		var pause = new DebugPauseInfo
		{
			Function = "main",
			SourceFile = "main.kern",
			Line = 3,
			Offset = 0,
			FrameCount = 0,
			Stack = [],
			Locals = [],
			LocalNames = [],
			ParamCount = 0,
		};

		Assert.True(debugger.Pause(pause));
		string text = output.ToString();
		Assert.Contains("[1, 2].len = 2", text);
		Assert.Contains("[10, 20][1] = 20", text);
		Assert.Contains("[].len = 0", text);
	}

	[Fact]
	public void Console_debugger_constructs_objects_while_paused()
	{
		const string source = """
			type Point(i32 x) {
				fun double() -> i32 x * 2
			}

			fun main() -> i32 {
				var point = Point(21)
				point.double()
			}
			""";

		string file = Path.Combine(Path.GetTempPath(), "kern-debug-" + Guid.NewGuid().ToString("N") + ".kern");
		TextReader previous = Console.In;
		try
		{
			File.WriteAllText(file, source);
			Console.SetIn(new StringReader(
				"break 7\ncontinue\nprint(Point(5).x)\nprint(Point(6).double())\ncontinue\n"));
			var stdout = new StringWriter();
			var stderr = new StringWriter();

			_ = KernCli.Run(["debug", file], stdout, stderr);

			string text = stdout.ToString();
			Assert.Contains("Point(5).x = 5", text);
			Assert.Contains("Point(6).double() = 12", text);
		}
		finally
		{
			Console.SetIn(previous);
			File.Delete(file);
		}
	}

	[Fact]
	public void Console_debugger_handles_breakpoints_locals_stack_and_continue()
	{
		var output = new StringWriter();
		var debugger = new ConsoleDebugger(
			new StringReader("break 7\nbreak add\ninfo\nlocals\nstack\ncontinue\n"),
			output);
		var function = new FunctionDef
		{
			Name = "add",
			SourceFile = "main.kern",
			LineTable = [new LineEntry(0, 7)],
			LocalCount = 2,
			ParamTypes = [TypeSig.I32, TypeSig.I32],
			Code = [],
		};
		var pause = new DebugPauseInfo
		{
			Function = "main",
			SourceFile = "main.kern",
			Line = 4,
			Offset = 0,
			FrameCount = 0,
			Stack =
			[
				new DebugFrameInfo
				{
					Function = "main",
					SourceFile = "main.kern",
					Line = 4,
					Offset = 0,
					Locals = [KValue.I32(1)],
					ParamCount = 0,
				},
			],
			Locals = [KValue.I32(1)],
			ParamCount = 1,
		};

		Assert.True(debugger.Pause(pause));
		string text = output.ToString();
		Assert.Contains("точка останова 1", text);
		Assert.Contains("точка останова 2: функция add", text);
		Assert.Contains("param0 = 1", text);
		Assert.Contains("#0 main.kern:4 в main", text);

		// Точка по строке срабатывает только в исходном файле; функция — в любом.
		Assert.True(debugger.ShouldPause(function, 0, 7, 0));
		var other = new FunctionDef
		{
			Name = "other",
			SourceFile = "other.kern",
			LineTable = [new LineEntry(0, 7)],
			LocalCount = 0,
			Code = [],
		};
		Assert.False(debugger.ShouldPause(other, 0, 7, 0));

		var quit = new ConsoleDebugger(new StringReader("quit\n"), new StringWriter());
		Assert.False(quit.Pause(pause));
	}

	[Fact]
	public void Debug_command_aborts_on_quit_and_returns_130()
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-debug-" + Guid.NewGuid().ToString("N") + ".kern");
		TextReader previous = Console.In;
		try
		{
			File.WriteAllText(file, Source);
			Console.SetIn(new StringReader("quit\n"));
			var stdout = new StringWriter();
			var stderr = new StringWriter();

			int code = KernCli.Run(["debug", file], stdout, stderr);

			Assert.Equal(130, code);
			Assert.Contains("остановлено", stdout.ToString());
			Assert.Contains("отладка прервана", stderr.ToString());
		}
		finally
		{
			Console.SetIn(previous);
			File.Delete(file);
		}
	}

	[Fact]
	public void Console_debugger_evaluates_match_patterns()
	{
		var output = new StringWriter();
		var debugger = new ConsoleDebugger(
			new StringReader(
				"print(match value { 1 => \"one\"; 2 => \"two\"; _ => \"other\" })\n" +
				"print(match value { i32 n => n + 1; _ => 0 })\n" +
				"print(match value { v if v > 5 => \"big\"; _ => \"small\" })\n" +
				"print(match { value > 3 => \"pos\"; _ => \"neg\" })\n" +
				"print(match 3 { 1..=5 => \"in\"; _ => \"out\" })\n" +
				"print(match 7 { 1 | 2 => \"small\"; 7 | 8 => \"seven\"; _ => \"other\" })\n" +
				"print(match 'c' { 'a'..='z' => \"letter\"; _ => \"symbol\" })\n" +
				"print(match [1, 2, 3] { [first, ..rest] => rest.len; _ => 0 })\n" +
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
			Locals = [KValue.I32(7)],
			LocalNames = ["value"],
			ParamCount = 0,
		};

		Assert.True(debugger.Pause(pause));
		string text = output.ToString();
		Assert.Contains("match value { 1 => \"one\"; 2 => \"two\"; _ => \"other\" } = other", text);
		Assert.Contains("match value { i32 n => n + 1; _ => 0 } = 8", text);
		Assert.Contains("match value { v if v > 5 => \"big\"; _ => \"small\" } = big", text);
		Assert.Contains("match { value > 3 => \"pos\"; _ => \"neg\" } = pos", text);
		Assert.Contains("match 3 { 1..=5 => \"in\"; _ => \"out\" } = in", text);
		Assert.Contains("1 | 2 => \"small\"; 7 | 8 => \"seven\"; _ => \"other\" } = seven", text);
		Assert.Contains("'a'..='z' => \"letter\"; _ => \"symbol\" } = letter", text);
		Assert.Contains("[first, ..rest] => rest.len; _ => 0 } = 2", text);
		Assert.DoesNotContain("не удалось вычислить", text);
	}

	[Fact]
	public void Console_debugger_evaluates_lambdas()
	{
		const string source = """
			fun apply(i32 n, fun(i32) -> i32 f) -> i32 f(n)

			fun main() -> i32 {
				var value = 10
				apply(value, fun(i32 n) -> i32 n * 2)
			}
			""";

		string file = Path.Combine(Path.GetTempPath(), "kern-debug-" + Guid.NewGuid().ToString("N") + ".kern");
		TextReader previous = Console.In;
		try
		{
			File.WriteAllText(file, source);
			Console.SetIn(new StringReader(
				"break 5\ncontinue\n" +
				"print(apply(21, fun(i32 n) -> i32 n * 2))\n" +
				"print([1, 2, 3].map(fun(i32 n) -> i32 n * n)[2])\n" +
				"print([1, 2, 3, 4].filter(fun(i32 n) -> bool n % 2 == 0).len)\n" +
				"print([1, 2, 3].map(fun(i32 n) { n * 10 })[1])\n" +
				"continue\n"));
			var stdout = new StringWriter();
			var stderr = new StringWriter();

			_ = KernCli.Run(["debug", file], stdout, stderr);

			string text = stdout.ToString();
			Assert.Contains("apply(21, fun(i32 n) -> i32 n * 2) = 42", text);
			Assert.Contains("[1, 2, 3].map(fun(i32 n) -> i32 n * n)[2] = 9", text);
			Assert.Contains("[1, 2, 3, 4].filter(fun(i32 n) -> bool n % 2 == 0).len = 2", text);
			Assert.Contains("[1, 2, 3].map(fun(i32 n) { n * 10 })[1] = 20", text);
			Assert.DoesNotContain("не удалось вычислить", text);
		}
		finally
		{
			Console.SetIn(previous);
			File.Delete(file);
		}
	}

	[Fact]
	public void Console_debugger_matches_union_units()
	{
		const string source = """
			unit Circle(i32 radius)
			unit Square(i32 side)
			type Shape = [Circle, Square]

			fun main() -> i32 {
				Shape shape = Circle(3)
				match shape { Circle c => c.radius; Square s => s.side }
			}
			""";

		string file = Path.Combine(Path.GetTempPath(), "kern-debug-" + Guid.NewGuid().ToString("N") + ".kern");
		TextReader previous = Console.In;
		try
		{
			File.WriteAllText(file, source);
			Console.SetIn(new StringReader(
				"break 7\ncontinue\n" +
				"print(match shape { Circle(var r) => r * 2; Square(var s) => s; _ => 0 })\n" +
				"print(match shape { Circle(radius: var r) => r + 1; _ => 0 })\n" +
				"continue\n"));
			var stdout = new StringWriter();
			var stderr = new StringWriter();

			_ = KernCli.Run(["debug", file], stdout, stderr);

			string text = stdout.ToString();
			Assert.Contains("match shape { Circle(var r) => r * 2; Square(var s) => s; _ => 0 } = 6", text);
			Assert.Contains("match shape { Circle(radius: var r) => r + 1; _ => 0 } = 4", text);
			Assert.DoesNotContain("не удалось вычислить", text);
		}
		finally
		{
			Console.SetIn(previous);
			File.Delete(file);
		}
	}

	[Fact]
	public void Console_debugger_evaluates_native_function_calls()
	{
		const string source = """
			use kern.security.*

			fun digest() -> str security.blake3("abc")

			fun main() {
				digest()
			}
			""";

		var catalog = StdPipeline.Catalog();
		var interpreter = new Interpreter(StdPipeline.Compile(source, catalog).Module, new NativeResolver(catalog));
		string expected = interpreter.Run("digest").AsStr;
		var output = new StringWriter();
		var debugger = new ConsoleDebugger(
			new StringReader(
				"print(blake3(\"abc\"))\n" +
				"print(blake3(\"abc\", 8))\n" +
				"print(blake3(\"abc\", 0))\n" +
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
			Locals = [],
			LocalNames = [],
			ParamCount = 0,
			Interpreter = interpreter,
		};

		Assert.True(debugger.Pause(pause));
		string text = output.ToString();
		Assert.Contains($"blake3(\"abc\") = {expected}", text);
		Assert.Contains($"blake3(\"abc\", 8) = {expected[..16]}", text);
		// Сбой нативной функции — сообщение отладчика, а не исключение.
		Assert.Contains("не удалось вычислить", text);
		Assert.Contains("размер выхода", text);
	}

	[Fact]
	public void Console_debugger_matches_tuple_patterns()
	{
		const string source = """
			fun main() {
				var pair = (1, "x")
				println(match pair { (1, var s) => s; _ => "no" })
			}
			""";

		string file = Path.Combine(Path.GetTempPath(), "kern-debug-" + Guid.NewGuid().ToString("N") + ".kern");
		TextReader previous = Console.In;
		try
		{
			File.WriteAllText(file, source);
			Console.SetIn(new StringReader(
				"break 3\ncontinue\n" +
				"print(match pair { (1, var s) => s; _ => \"no\" })\n" +
				"print(match pair { (2, var q) => q; _ => \"no\" })\n" +
				"print(match pair { (1, var s) => s + \"!\"; _ => \"no\" })\n" +
				"print(match 1 { (1) => \"grouped\"; _ => \"no\" })\n" +
				"continue\n"));
			var stdout = new StringWriter();
			var stderr = new StringWriter();

			_ = KernCli.Run(["debug", file], stdout, stderr);

			string text = stdout.ToString();
			Assert.Contains("(1, var s) => s; _ => \"no\" } = x", text);
			Assert.Contains("(2, var q) => q; _ => \"no\" } = no", text);
			Assert.Contains("(1, var s) => s + \"!\"; _ => \"no\" } = x!", text);
			Assert.Contains("(1) => \"grouped\"; _ => \"no\" } = grouped", text);
			Assert.DoesNotContain("не удалось вычислить", text);
		}
		finally
		{
			Console.SetIn(previous);
			File.Delete(file);
		}
	}

	private sealed class TestHook(string pauseOn) : IDebugHook
	{
		public bool Stop { get; init; }

		public int Pauses { get; private set; }

		public DebugPauseInfo? Last { get; private set; }

		public bool ShouldPause(FunctionDef function, int offset, int? line, int frameCount) =>
			function.Name == pauseOn && offset == 0;

		public bool Pause(DebugPauseInfo pause)
		{
			Pauses++;
			Last = pause;
			return !Stop;
		}
	}
}
