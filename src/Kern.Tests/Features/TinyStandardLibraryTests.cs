using System.Diagnostics;
using Kern.Binding.Catalog;
using Kern.Bytecode;
using Kern.Cli.Build;
using Kern.Cli.Build.Tiny;
using Kern.Cli.Commands;
using Kern.Cli.Infrastructure;
using Kern.Runtime.Core;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class TinyStandardLibraryTests
{
	private static bool Publish => OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("KERN_TEST_TINY_STD") == "1";

	[Fact]
	public async Task All_standard_bindings_can_be_linked_without_application_bytecode_in_the_library_context()
	{
		var catalog = NativeCatalog.Scan(typeof(CoreModule).Assembly);
		var keys = catalog.Functions.Where(f => f.IsBound).Select(f => f.NativeKey).Distinct().Order().ToArray();
		var module = new KbcModule { Name = "catalog", EntryPoint = 0 };
		module.FunctionPool.Add(new FunctionDef { Name = "main", Code = [(int)OpCode.PushVoid, (int)OpCode.Ret] });
		foreach (string key in keys)
			module.FunctionPool.Add(new FunctionDef { Name = key.Split('|')[1], Flags = MemberFlags.Native, NativeKey = key });

		var links = new TinyStdLinks();
		string image = TinyImage.Generate(module, links);
		Assert.True(links.Required);
		Assert.Contains("#define HAS_STD", image);
		Assert.Contains("std_call", image);
		Assert.Contains("kern.test|for_all|m|1|test_generator<T>,fun(T)->bool", keys);
		Assert.Contains("kern.regex|regex|m|1|str", keys);
		if (!Publish) return;

		var dir = Directory.CreateTempSubdirectory("kern-tiny-catalog-");
		try
		{
			var log = new StringWriter();
			string? exe = TinyCompiler.TryPublish(module, dir.FullName, "catalog", false,
				new CliOptions { Tiny = true, Verbose = true }, log);
			Assert.NotNull(exe);
			Assert.Contains("Tiny VM (win-x64)", log.ToString());
			Assert.Empty(await Run(exe));
		}
		finally
		{
			dir.Delete(recursive: true);
		}
	}

	[Fact]
	public async Task Default_exe_runs_std_generics_callbacks_and_mutations_on_tiny()
	{
		const string source = """
			use kern.json[json]
			use kern.events[event]
			use kern.time[datetime]
			use kern.schedule[schedule]
			unit person(str name, i32 age)
			fun main {
				var input = readln()
				match json.from_str<person>(input) {
					Ok(p) => println(p.name)
					Err(e) => panic(e)
				}
				var updated = event<i32>()
				var handler = fun(i32 n) { println(n * 2) }
				updated += handler
				updated.emit(21)
				updated -= handler
				updated.emit(23)
				var pattern = regex(r"([a-z]+)=(\d+)")
				println(pattern.replace_with("a=12", fun(regex_match m) -> str m.groups[1]))
				var xs = [1, 2, 3]
				span(xs, 1, 2).set(-1, 9)
				println(xs)
				println(schedule.next_cron("0 0 1 1 *", datetime.of(2026, 12, 31)).year)
			}
			""";
		var dir = Directory.CreateTempSubdirectory("kern-tiny-std-");
		try
		{
			string path = Path.Combine(dir.FullName, "main.kern");
			File.WriteAllText(path, source);
			var compilation = SourceCompiler.Compile(path);
			var error = new StringWriter();
			SourceCompiler.Report(compilation, error);
			Assert.True(compilation.Success, error.ToString());
			var module = KbcReader.Read(ApplicationBytecode.Write(compilation.Program!));
			Assert.Contains("#define HAS_STD", TinyImage.Generate(module));
			if (!Publish) return;
			var output = new StringWriter();
			Assert.True(ExeCommand.Run(["--verbose", dir.FullName], output, error) == 0, error.ToString());
			Assert.Contains("Tiny VM (win-x64)", error.ToString());
			Assert.DoesNotContain("native: NativeAOT", error.ToString());
			Assert.DoesNotContain("single-file", error.ToString());
			Assert.Equal("Аня\n42\n12\n[1, 2, 9]\n2027", await Run(output.ToString().Trim(), """{"name":"Аня","age":25}"""));
		}
		finally
		{
			dir.Delete(recursive: true);
		}
	}

	[Theory]
	[InlineData("14_threads_compress")]
	[InlineData("21_syntax_round15")]
	[InlineData("23_native_inheritance")]
	[InlineData("29_async")]
	[InlineData("35_reflection_catalog")]
	[InlineData("44_std")]
	[InlineData("45_analysis")]
	[InlineData("56_mock_predicates")]
	public async Task Std_examples_use_tiny_by_default(string example)
	{
		var root = new DirectoryInfo(AppContext.BaseDirectory);
		while (root != null && !File.Exists(Path.Combine(root.FullName, "Kern.slnx")))
			root = root.Parent;
		Assert.NotNull(root);
		string path = Path.Combine(root.FullName, "examples", example);
		var result = SourceCompiler.Compile(path, SourceKind.Project);
		Assert.True(result.Success, result.FailureMessage);
		var module = KbcReader.Read(ApplicationBytecode.Write(result.Program!));
		Assert.Contains("#define HAS_STD", TinyImage.Generate(module));
		if (!Publish) return;

		var dir = Directory.CreateTempSubdirectory("kern-tiny-example-");
		try
		{
			var log = new StringWriter();
			string? exe = TinyCompiler.TryPublish(module, dir.FullName, example, false, new CliOptions { Verbose = true }, log);
			Assert.NotNull(exe);
			Assert.Contains("Tiny VM (win-x64)", log.ToString());
			string actual = await Run(exe);
			if (example == "35_reflection_catalog")
			{
				Assert.Contains("число 7\nlist<i32>.first -> i32\n42", actual);
				Assert.Contains("shared<i32>.value = 7\nВариант: Ok<list<str>>", actual);
			}
			else
				Assert.Equal(File.ReadAllText(Path.Combine(path, "expected.out")).ReplaceLineEndings("\n").TrimEnd(), actual);
		}
		finally
		{
			dir.Delete(recursive: true);
		}
	}

	private static async Task<string> Run(string host, string? input = null)
	{
		using var process = Process.Start(new ProcessStartInfo(host)
		{
			WorkingDirectory = Path.GetDirectoryName(host)!,
			StandardInputEncoding = new System.Text.UTF8Encoding(false),
			StandardOutputEncoding = System.Text.Encoding.UTF8,
			UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
		})!;
		if (input != null) process.StandardInput.WriteLine(input);
		process.StandardInput.Close();
		var stdout = process.StandardOutput.ReadToEndAsync();
		var stderr = process.StandardError.ReadToEndAsync();
		try
		{
			await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
		}
		finally
		{
			if (!process.HasExited) process.Kill();
		}
		Assert.True(process.ExitCode == 0, await stderr);
		return (await stdout).ReplaceLineEndings("\n").TrimEnd();
	}
}
