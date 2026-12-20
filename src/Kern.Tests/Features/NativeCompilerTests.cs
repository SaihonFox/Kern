using System.Diagnostics;
using Kern.Cli.Build;
using Kern.Cli.Infrastructure;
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
			string exe = NativeCompiler.BuildFile(source, Path.Combine(directory, "out"), new CliOptions { Verbose = true }, stderr);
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
