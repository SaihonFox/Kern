using System.Diagnostics;
using Kern.Bytecode;
using Kern.Cli.Build;
using Kern.Cli.Build.Tiny;
using Kern.Cli.Commands;
using Kern.Cli.Infrastructure;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class TinyCompilerTests
{
	[Theory]
	[InlineData("01_basics", "")]
	[InlineData("02_types", "")]
	[InlineData("03_units", "")]
	[InlineData("04_flow", "")]
	[InlineData("05_functions", "")]
	[InlineData("06_generics_operators", "HAS_REFLECTION")]
	[InlineData("07_async_errors", "HAS_THREADS")]
	[InlineData("08_multi_module", "")]
	[InlineData("10_testing", "")]
	[InlineData("39_builtin_attributes", "HAS_REFLECTION")]
	[InlineData("24_reflection", "HAS_REFLECTION")]
	[InlineData("33_references", "")]
	[InlineData("34_out_parameters", "")]
	[InlineData("37_reflection_dynamic", "HAS_REFLECTION")]
	[InlineData("38_attribute_metadata", "HAS_REFLECTION")]
	[InlineData("43_units", "HAS_TIME")]
	[InlineData("46_safe_operators", "")]
	[InlineData("47_generators", "")]
	[InlineData("48_dictionary", "")]
	[InlineData("49_ranges", "")]
	[InlineData("50_expressions", "")]
	[InlineData("arch_mvp", "")]
	[InlineData("18_time", "HAS_TIME")]
	[InlineData("30_threads", "HAS_THREADS")]
	public async Task Tiny_image_selects_required_modules(string example, string feature)
	{
		var root = new DirectoryInfo(AppContext.BaseDirectory);
		while (root is not null && !File.Exists(Path.Combine(root.FullName, "Kern.slnx")))
			root = root.Parent;
		Assert.NotNull(root);
		string path = Path.Combine(root.FullName, "examples", example);
		var result = SourceCompiler.Compile(path, SourceKind.Project);
		Assert.True(result.Success, result.FailureMessage ?? string.Join("\n", result.ProjectMessages));
		string image = TinyImage.Generate(KbcReader.Read(ApplicationBytecode.Write(result.Program!)));
		Assert.Equal(feature == "HAS_TIME", image.Contains("#define HAS_TIME"));
		Assert.Equal(feature == "HAS_THREADS", image.Contains("#define HAS_THREADS"));
		Assert.Equal(feature == "HAS_REFLECTION", image.Contains("#define HAS_REFLECTION"));
		Assert.DoesNotContain(path, image);

		if (!RunMsvc)
			return;
		var dir = Directory.CreateTempSubdirectory("kern-tiny-");
		try
		{
			string output = await BuildAndRun(path, dir.FullName);
			// Обе очередности захвата amutex разрешены.
			output = output.Replace("""["B+", "B-", "A+", "A-"]""", """["A+", "A-", "B+", "B-"]""");
			string expected = example switch
			{
				"39_builtin_attributes" => "version(major=2, minor=0)\nfibonacci(10) = 55\n7² = 49",
				"37_reflection_dynamic" => "Счётчик\n5\n42\n42",
				"38_attribute_metadata" => """
					Версия модуля: 1.0
					Таблица: inventory
					name: Наименование
					describe: Карточка товара
					Тип с атрибутом table: item
					""",
				_ => File.ReadAllText(Path.Combine(path, "expected.out")),
			};
			Assert.Equal(expected.ReplaceLineEndings().TrimEnd(), output);
		}
		finally
		{
			dir.Delete(recursive: true);
		}
	}

	[Fact]
	public void Tiny_refuses_unsupported_instructions_and_bindings()
	{
		var fn = new FunctionDef { Name = "main", Code = [(int)OpCode.Yield, (int)OpCode.Ret] };
		var module = new KbcModule { Name = "unit_test", EntryPoint = 0, FunctionPool = [fn] };
		Assert.Contains("Yield", Assert.Throws<BuildException>(() => TinyImage.Generate(module)).Message);
		fn.Code = [(int)OpCode.PushVoid, (int)OpCode.Ret];
		module.FunctionPool.Add(new FunctionDef
		{
			Name = "println", NativeKey = "other|println|m|1|object", Flags = MemberFlags.Native,
		});
		Assert.Contains("other|println", Assert.Throws<BuildException>(() => TinyImage.Generate(module)).Message);
	}

	[Fact]
	public async Task Tiny_file_handles_arguments_and_escaped_data()
	{
		var dir = Directory.CreateTempSubdirectory("kern-tiny-");
		try
		{
			string file = Path.Combine(dir.FullName, "cli.kern");
			File.WriteAllText(file, """
				use kern.threading[mutex]

				unit Point(i32 x)

				fun count(i32 n, i32 sum) -> i32 {
					if n == 0 { ret sum }
					ret count(n - 1, sum + 1)
				}

				fun main(list<str> args) {
					println(args[0])
					println(args[-1])
					println("привет \"Kern\" \\")
					i32 sum = 0
					loop var i in 1..=5 { sum += i }
					println(sum)
					println(count(50000, 0))
					println(Point(5) == Point(5))
					var gate = mutex()
					use var first = gate.guard()
					use var second = gate.guard()
					println("ok")
				}
				""");
			var result = SourceCompiler.Compile(file);
			Assert.True(result.Success);
			string image = TinyImage.Generate(KbcReader.Read(ApplicationBytecode.Write(result.Program!)));
			Assert.DoesNotContain("привет", image);
			Assert.Contains(@"\x22", image);
			if (RunMsvc)
				Assert.Equal("А Б\n🌍\nпривет \"Kern\" \\\n15\n50000\ntrue\nok".ReplaceLineEndings(),
					await BuildAndRun(file, Path.Combine(dir.FullName, "out"), false, "А Б", "🌍"));
		}
		finally
		{
			dir.Delete(recursive: true);
		}
	}

	[Theory]
	[InlineData("build")]
	[InlineData("exe")]
	[InlineData("dist")]
	public void Vm_selection_is_automatic_and_explicit_modes_conflict(string command)
	{
		var error = new StringWriter();
		bool Parse(string[] args, out CliOptions options) =>
			SourceArguments.TryParse(args, command, command == "build", false, error, out _, out _, out _, out _, out options);
		Assert.True(Parse(["."], out var defaults));
		Assert.False(defaults.Tiny || defaults.Full);
		Assert.True(Parse(["--full", "."], out var full));
		Assert.True(full.Full);
		Assert.True(Parse(["--tiny", "."], out var tiny));
		Assert.True(tiny.Tiny);
		Assert.False(Parse(["--full", "--tiny", "."], out _));
		Assert.Contains("нельзя", error.ToString());
	}

	[Fact]
	public void Tiny_compilation_does_not_modify_the_source_module()
	{
		var fn = new FunctionDef { Name = "main", Code = [(int)OpCode.PushVoid, (int)OpCode.Ret] };
		var module = new KbcModule { Name = "test", EntryPoint = 0, FunctionPool = [fn] };
		var bytes = KbcWriter.Write(module);
		Assert.Null(TinyCompiler.TryPublish(module, ".", "test", false, new CliOptions { Full = true }, TextWriter.Null));
		if (OperatingSystem.IsWindows() && System.Runtime.InteropServices.RuntimeInformation.OSArchitecture == System.Runtime.InteropServices.Architecture.X64)
			Assert.Contains("--full", Assert.Throws<BuildException>(() =>
				TinyCompiler.TryPublish(module, ".", "test", true, new CliOptions(), TextWriter.Null)).Message);
		Assert.Throws<BuildException>(() =>
			TinyCompiler.TryPublish(module, ".", "test", true, new CliOptions { Tiny = true }, TextWriter.Null));
		Assert.Equal(bytes, KbcWriter.Write(module));
	}

	[Fact]
	public void Default_dist_embeds_the_program_and_tiny_uses_an_isolated_work_directory()
	{
		if (!RunMsvc)
			return;
		var dir = Directory.CreateTempSubdirectory("kern-auto-");
		try
		{
			string path = dir.FullName;
			string file = Path.Combine(path, "main.kern");
			string kbc = Path.Combine(path, "project.kbc");
			File.WriteAllText(file, "fun main() -> i32 { 42 }");
			var stderr = new StringWriter();
			var output = new StringWriter();
			Assert.Equal(0, DistCommand.Run(["--verbose", path], output, stderr));
			Assert.Contains("Tiny VM (win-x64)", stderr.ToString());
			Assert.Single(Directory.GetFiles(Path.Combine(path, "dist", dir.Name)));

			Assert.Equal(0, BuildCommand.Run([file, "-o", kbc], TextWriter.Null, stderr));
			File.Delete(file);
			string header = Path.Combine(path, "image.h");
			File.WriteAllText(header, "сохранить");
			stderr.GetStringBuilder().Clear();
			Assert.Equal(0, ExeCommand.Run(["--verbose", kbc], TextWriter.Null, stderr));
			Assert.Contains("Tiny VM (win-x64)", stderr.ToString());
			Assert.Equal("сохранить", File.ReadAllText(header));
			Assert.False(File.Exists(Path.Combine(path, "vm.h")));
		}
		finally
		{
			dir.Delete(recursive: true);
		}
	}

	[Fact]
	public Task Lazy_sequences_reuse_the_cache_with_independent_cursors() =>
		CheckTiny("sequence", """
			fun numbers(i32 n) -> seq<i32> {
				println("start")
				loop var i in 0..n { yield i * 2 }
				println("end")
			}
			fun main {
				var seq1 = numbers(5)
				println("begin")
				println(seq1.next())
				println(seq1.skip(1).filter(fun(i32 i) -> bool i % 4 == 0).map(fun(i32 i) -> i32 i + 1).take(1).to_list())
				println(seq1.iter().next())
				println(seq1.len)
				println(seq1.next())
				loop var i in seq1 { println(i) }
				println(seq1.to_list())
			}
			""", """
			begin
			start
			0
			[5]
			0
			end
			5
			2
			0
			2
			4
			6
			8
			[0, 2, 4, 6, 8]
			""");

	[Fact]
	public Task Scalar_conversions_and_array_reductions_preserve_results() =>
		CheckTiny("numbers", """
			open type Parent { str kind = "parent" }
			type Child()[Parent] {}
			fun main {
				Parent value = Child()
				println(value === value)
				println(value !== Parent())
				println((value:>Child).kind)
				println(Parent():?>Child)
				println(255:>i8)
				println(65535:>i16)
				println((-1):>u16)
				println((-1):>u32)
				println((-1):>u64 >> 1)
				println(2049:>f16)
				println(16777217:>f32:>i32)
				println((-0.0):>bool)
				println(65:>char)
				println('Я':>i32)
				list<char> letters = "🌍Я":>list<char>
				println(letters:>str)
				array<i32> xs = <i32>[1,2,3]
				i32 sum = 0
				loop x in xs { sum += x * x }
				println(sum)
				array<f32> ys = <f32>[1.25f32,2.5f32]
				f32 total = 0.0f32
				loop y in ys { total += y * y }
				println(total)
				println("255":?>u8)
				println("256":?>u8)
				println("-33":?>i16)
				println(" 1.25 ":?>f32)
				println("True":?>bool)
				println("Я":?>char)
			}
			""", """
			true
			true
			parent
			nil
			-1
			-1
			65535
			4294967295
			9223372036854775807
			2048
			16777216
			false
			A
			1071
			🌍Я
			14
			7.8125
			255
			nil
			-33
			1.25
			true
			Я
			""");

	[Fact]
	public Task Reified_types_and_derived_protocols_match_the_managed_vm() =>
		CheckTiny("structure", """
			use kern.derive[derive]
			use kern.derive.protocols[clone, compare, hash]
			#[derive(clone, compare, hash)]
			unit pair<T>(T value, str label)
			#[derive(compare, hash)]
			type item(i32 id)
			fun describe<T>(T v) -> str typeof<T>().name
			fun main {
				var a = pair<i32>(1, "one")
				var b = a.clone()
				println(a.compare(b))
				println(a.hash() == b.hash())
				println(a.hash())
				println(item(2).compare(item(3)))
				println(item(2).hash())
				println(describe(1))
				println(describe("a"))
				println(typeof(a).name)
				println(typeof(item(2)).name)
				println(typeof(10).name)
			}
			""", expected: null);

	[Fact]
	public Task Generic_method_receives_its_own_and_inherited_type_arguments() =>
		CheckTiny("inherit", """
			type base<T> {
				pub fun read -> str typeof<T>().name
				pub fun both<U>(U value) -> str typeof<T>().name + "/" + typeof<U>().name
			}
			type middle<U>[base<U>]
			type derived[middle<i32>]
			fun main {
				var instance = derived()
				println(instance.read())
				println(instance.both("text"))
				println(base<str>().both(1))
				println(typeof(<i32>[1, 2]).args[0].name)
			}
			""", "i32\ni32/str\nstr/i32\ni32");

	[Fact]
	public Task Math_utf16_and_mutable_span_stay_in_the_compact_host() =>
		CheckTiny("primitives", """
			use kern.math[sqrt, round, hypot, pi, abs]
			fun main {
				println(sqrt(81.0))
				println(hypot(3.0, 4.0))
				println(round(2.5))
				println(round(pi(), 3))
				println(abs(-9))
				println(" Я 🌍 ".trim().len)
				println("a.б.в".split("."))
				println("a🌍б".last_index_of("б"))
				println("Керн".substring(-2))
				println("3.5".to_f64())
				println("xyz".replace("y","ё"))
				println("z".pad_left(4, '0'))
				var xs = [1,2,3]
				var view = span(xs, 1, 2)
				view.set(-1, 9)
				println(xs)
				println(view.to_list())
			}
			""", expected: null);

	private static async Task CheckTiny(string name, string source, string? expected)
	{
		var dir = Directory.CreateTempSubdirectory("kern-tiny-");
		try
		{
			string file = Path.Combine(dir.FullName, name + ".kern");
			File.WriteAllText(file, source);
			var result = SourceCompiler.Compile(file, new CompileOptions { Optimize = 2 });
			Assert.True(result.Success);
			byte[] bytes = ApplicationBytecode.Write(result.Program!);
			var module = KbcReader.Read(bytes);
			string image = TinyImage.Generate(module);
			if (name == "primitives")
				Assert.DoesNotContain("#define HAS_STD", image);
			if (name == "sequence")
				Assert.Contains("#define HAS_SEQ", image);
			if (name == "numbers")
				Assert.Contains(module.FunctionPool, f => f.Code.Contains((int)OpCode.ArraySumSquares));
			if (!RunMsvc)
				return;
			// В хэш типа входит полное имя модуля, зависящее от пути. Сравниваем один и тот же модуль.
			string bytecode = Path.Combine(dir.FullName, name + ".kbc");
			File.WriteAllBytes(bytecode, bytes);
			string managed = await RunHost(Path.Combine(AppContext.BaseDirectory, "kernc.exe"), "run", bytecode);
			if (expected is not null)
				Assert.Equal(expected.ReplaceLineEndings(), managed);
			Assert.Equal(managed, await BuildAndRun(file, Path.Combine(dir.FullName, "out"), optimize: true));
		}
		finally
		{
			dir.Delete(recursive: true);
		}
	}

	private static bool RunMsvc => OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("KERN_TEST_TINY") == "1";

	private static async Task<string> BuildAndRun(string source, string directory, bool optimize = false, params string[] args)
	{
		var output = new StringWriter();
		var error = new StringWriter();
		string mode = Path.GetFileName(source) == "05_functions" ? "--native" : "--tiny";
		Assert.True(BuildCommand.Run([mode, "--verbose", optimize ? "-O2" : "-O1", source, "-o", directory], output, error) == 0, error.ToString());
		Assert.Contains("Tiny VM (win-x64)", error.ToString());
		var host = Assert.Single(new DirectoryInfo(directory).GetFiles());
		Assert.Equal(".exe", host.Extension);
		Assert.InRange(host.Length, 1, 500 * 1024);
		return await RunHost(host.FullName, args);
	}

	private static async Task<string> RunHost(string host, params string[] args)
	{
		var start = new ProcessStartInfo(host) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true };
		foreach (string arg in args)
			start.ArgumentList.Add(arg);
		using var process = Process.Start(start)!;
		process.StandardInput.Close();
		var text = process.StandardOutput.ReadToEndAsync();
		try
		{
			await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
		}
		finally
		{
			if (!process.HasExited)
				process.Kill();
		}
		Assert.Equal(0, process.ExitCode);
		return (await text).ReplaceLineEndings().TrimEnd();
	}
}
