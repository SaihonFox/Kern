using System.Diagnostics;
using Kern.Cli.Build;
using Kern.Cli.Infrastructure;
using Kern.Tests.Features.Support;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Выбор пути <c>kernc build --native</c>: NativeAOT для совместимых программ и
/// резервный хост для неизвестных библиотек и другого RID.
/// </summary>
[Collection("timing")]
public sealed class NativeCompilerTests
{
	[Fact]
	public void Simple_program_uses_native_aot()
	{
		CompiledProgram program = Compile("fun main() { println(1) }");
		Assert.True(NativeCompiler.AotCompatible(program, null, new CliOptions(), out _));
	}

	[Theory]
	[InlineData("30_threads")]
	[InlineData("38_attribute_metadata")]
	public void Standalone_host_can_bind_threads_and_metadata(string example)
	{
		var root = new DirectoryInfo(AppContext.BaseDirectory);
		while (root is not null && !File.Exists(Path.Combine(root.FullName, "Kern.slnx")))
			root = root.Parent;
		Assert.NotNull(root);
		string path = Path.Combine(root.FullName, "examples", example, "src", "main.kern");
		CompiledProgram program = Compile(File.ReadAllText(path));
		Assert.True(NativeCompiler.AotCompatible(program, null, new CliOptions(), out var reason), reason);
		string? source = NativeCompiler.StaticHostBindings(program);
		Assert.NotNull(source);
		Assert.DoesNotContain("SkiaSharp", source);
		Assert.DoesNotContain("BouncyCastle", source);
		if (example == "30_threads")
		{
			Assert.Contains("ThreadApi.Spawn<object>", source);
			Assert.Contains("ParallelApi.Reduce<object>", source);
		}
	}

	[Fact]
	public void Indirect_native_calls_require_the_runtime_catalog()
	{
		var program = Compile("""
			fun main {
				var method = typeof<str>().get_method("upper")!
				println(method.call("kern", <object>[]))
			}
			""");
		Assert.Null(NativeCompiler.StaticHostBindings(program));
	}

	[Fact]
	public void Non_generic_dotnet_members_can_use_aot()
	{
		var program = Compile("""
			use dotnet.System[Math]
			use dotnet.System.Text[StringBuilder]
			fun main {
				var b = StringBuilder()
				b.Append("hello")
				println(b.Length)
				println(Math.Abs(-42))
			}
			""");
		Assert.True(NativeCompiler.AotCompatible(program, null, new CliOptions(), out string? reason), reason);
	}

	[Theory]
	[InlineData("use dotnet.System[Activator]\nfun main { println(Activator.CreateInstance<i32>()) }")]
	[InlineData("use dotnet.System.Collections.Generic[List]\nfun main { List<i32> xs = List<i32>(); xs.Add(1) }")]
	[InlineData("use dotnet.System.Collections.Generic[List]\nfun main { var xs = List<i32>(); xs.ForEach(fun(i32 x) { println(x) }) }")]
	public void Generic_dotnet_members_have_aot_specializations(string source)
	{
		var program = Compile(source);
		Assert.True(NativeCompiler.AotCompatible(program, null, new CliOptions(), out string? reason), reason);
		Assert.True(NativeCompiler.TryGenerateBindings(program, out var code, out _));
		Assert.Contains("namespace Kern.Cli.Infrastructure;", code);
		Assert.Contains("using Kern.Binding.Marshalling;", code);
		Assert.Contains("using Kern.Vm.Values;", code);
		Assert.DoesNotContain("KernDirectBindings.Create()", code);
		Assert.Contains("global::System.Int32", code);
		Assert.Contains("Canonical == \"i32\"", code);
	}

	[Fact]
	public void Generic_native_is_compiled_with_reified_type_arguments()
	{
		CompiledProgram program = Compile(
			"""
			unit Point(i32 x)

			fun main() {
				config.load<Point>("settings.json")
			}
			""");
		Assert.True(NativeCompiler.AotCompatible(program, null, new CliOptions(), out string? reason), reason);
		Assert.True(NativeCompiler.TryGenerateBindings(program, out var code, out _));
		Assert.Contains("Load<object>", code);
		Assert.Contains("typeArguments", code);
	}

	[Fact]
	public void Reflection_and_managed_library_are_available_to_aot()
	{
		var program = Compile("unit Point(i32 x)\nfun main { println(typeof<Point>().fields.len) }");
		Assert.True(NativeCompiler.AotCompatible(program, null, new CliOptions(), out var reason), reason);
		var withLibrary = program with { Catalog = Kern.Binding.Catalog.NativeCatalog.Scan(
			typeof(Kern.Runtime.Core.CoreModule).Assembly, typeof(Kern.Lib.Di.DiModule).Assembly) };
		Assert.True(NativeCompiler.AotCompatible(withLibrary, new TargetModel { Name = "app", Libs = ["kern.di"] },
			new CliOptions(), out reason), reason);
	}

	[Fact]
	public void Unresolved_libraries_and_foreign_rid_fall_back()
	{
		CompiledProgram program = Compile("fun main() { println(1) }");
		var target = new TargetModel { Name = "app", Libs = ["kern.db"] };
		Assert.False(NativeCompiler.AotCompatible(program, target, new CliOptions(), out string? libraryReason));
		Assert.Contains("DLL", libraryReason);

		string foreign = OperatingSystem.IsWindows() ? "linux-x64" : "win-x64";
		Assert.False(NativeCompiler.AotCompatible(
			program,
			null,
			new CliOptions { TargetRid = foreign },
			out string? ridReason));
		Assert.Contains("текущей платформы", ridReason);
	}

	[Fact]
	public async Task Trimmed_native_host_returns_list_of_regex_group_names()
	{
		const string source = """
			fun main {
				var found = regex(r"(?<word>\w+)").match("kern")!
				loop var name in found.group_names { println(name) }
			}
			""";
		Assert.NotNull(NativeCompiler.StaticHostBindings(Compile(source)));
		if (Environment.GetEnvironmentVariable("KERN_TEST_NATIVE_AOT") == "1")
			await VerifyPublished(source, ["word"], fallback: false);
	}

	[Fact]
	public async Task Unbounded_specializations_fall_back_before_publishing()
	{
		const string source = """
			use dotnet.System.Collections.Generic[List]
			fun expand<T>(i32 limit) {
				var xs = List<T>()
				println(xs.Count)
				if limit > 0 { expand<list<T>>(limit - 1) }
			}
			fun main { expand<i32>(2) }
			""";
		var program = Compile(source);
		Assert.False(NativeCompiler.AotCompatible(program, null, new CliOptions(), out var reason));
		Assert.Contains("рекурсивный рост типа", reason);
		if (Environment.GetEnvironmentVariable("KERN_TEST_NATIVE_AOT") == "1")
			await VerifyPublished(source, ["0", "0", "0"], fallback: true);
	}

	[Fact]
	public async Task Native_interop_example_covers_nested_frames_writeback_and_delegates()
	{
		var root = new DirectoryInfo(AppContext.BaseDirectory);
		while (root is not null && !File.Exists(Path.Combine(root.FullName, "Kern.slnx")))
			root = root.Parent;
		Assert.NotNull(root);
		string example = Path.Combine(root.FullName, "examples", "52_native");
		string source = Path.Combine(example, "src", "main.kern");
		var program = Compile(File.ReadAllText(source));
		Assert.True(NativeCompiler.TryGenerateBindings(program, out var code, out var reason), reason);
		Assert.Contains("CreateInstance<global::System.Int64>", code);
		Assert.Contains("CreateInstance<global::System.Int32>", code);
		Assert.Contains("List<global::System.Collections.Generic.List<global::System.String>>", code);
		Assert.Contains("List<global::System.Int64>", code);
		Assert.Contains("KList<global::System.Int32>", code);
		if (Environment.GetEnvironmentVariable("KERN_TEST_NATIVE_AOT") != "1")
			return;

		await VerifyPublished(File.ReadAllText(source), File.ReadAllLines(Path.Combine(example, "expected.out")), fallback: false);
	}

	private static async Task VerifyPublished(string code, string[] expected, bool fallback)
	{
		var directory = Directory.CreateTempSubdirectory("kern-interop-");
		try
		{
			string source = Path.Combine(directory.FullName, "interop.kern");
			File.WriteAllText(source, code);
			var log = new StringWriter();
			string exe = NativeCompiler.BuildFile(source, directory.FullName, new CliOptions { Verbose = true, Full = true }, log);
			if (fallback)
			{
				Assert.Contains("native: single-file", log.ToString());
				Assert.Contains("interop (", log.ToString());
				Assert.Contains("рекурсивный рост типа", log.ToString());
			}
			else
			{
				Assert.Contains("native: NativeAOT", log.ToString());
				Assert.DoesNotContain("single-file", log.ToString());
			}
			using var process = Process.Start(new ProcessStartInfo(exe)
			{
				WorkingDirectory = directory.FullName,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
			})!;
			var token = TestContext.Current.CancellationToken;
			var stderr = process.StandardError.ReadToEndAsync(token);
			string output = await process.StandardOutput.ReadToEndAsync(token);
			await process.WaitForExitAsync(token);
			Assert.True(process.ExitCode == 0, await stderr);
			Assert.Equal(expected, output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
		}
		finally
		{
			await PublishedTestApp.CleanAsync(directory);
		}
	}

	[Fact]
	public void Native_aot_end_to_end()
	{
		// Тяжёлый тест (dotnet publish NativeAOT, ~1-2 мин); включается явно:
		//   $env:KERN_TEST_NATIVE_AOT = "1"; dotnet test --filter NativeCompilerTests
		if (Environment.GetEnvironmentVariable("KERN_TEST_NATIVE_AOT") != "1")
			return;

		string directory = Path.Combine(Path.GetTempPath(), "kern-aot-test-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(directory);
		string source = Path.Combine(directory, "main.kern");
		File.WriteAllText(source, """
			use dotnet.System[Math, Activator]
			use dotnet.System.Text[StringBuilder]
			use dotnet.System.Collections.Generic[List]
			unit Point(i32 x)
			fun main {
				var xs = List<i32>()
				xs.Add(123)
				xs.ForEach(fun(i32 x) { println(x) })
				println(xs.Count)
				println(Activator.CreateInstance<i32>())
				println(typeof<Point>().fields.len)
				match json.from_str<Point>("{\"x\":7}") {
					Ok(point) => println(point.x)
					Err(e) => panic(e)
				}
				var b = StringBuilder()
				b.Append("aot")
				println(b.ToString())
				println(Math.Abs(-42))
				println(mean([1.0, 2.0, 3.0]))
			}
			""");
		try
		{
			var stderr = new StringWriter();
			string exe = NativeCompiler.BuildFile(source, Path.Combine(directory, "out"), new CliOptions { Verbose = true, Full = true }, stderr);
			Assert.Contains("native: NativeAOT", stderr.ToString());
			Assert.DoesNotContain("single-file", stderr.ToString());
			Assert.True(File.Exists(exe), stderr.ToString());

			var start = new ProcessStartInfo(exe)
			{
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
			};
			using Process process = Process.Start(start)!;
			string output = process.StandardOutput.ReadToEnd();
			process.WaitForExit();
			Assert.Equal(0, process.ExitCode);
			Assert.Contains("aot", output);
			Assert.Equal(["123", "1", "0", "1", "7"], output.Split(Environment.NewLine)[..5]);
			// Нативный вызов в AOT идёт через интерпретируемый делегат без MethodInfo.Invoke.
			Assert.Contains("42", output);
			Assert.Contains("2", output.Split(Environment.NewLine));
		}
		finally
		{
			try
			{
				Directory.Delete(directory, recursive: true);
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
			}
		}
	}

	private static CompiledProgram Compile(string source)
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-native-test-" + Guid.NewGuid().ToString("N") + ".kern");
		File.WriteAllText(file, source);
		try
		{
			CompileResult result = SourceCompiler.Compile(file, CompileOptions.Default);
			Assert.True(result.Success, string.Join('\n', result.ProjectMessages));
			return result.Program!;
		}
		finally
		{
			File.Delete(file);
		}
	}
}
