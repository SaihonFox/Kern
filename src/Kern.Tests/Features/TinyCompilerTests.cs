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
	[InlineData("05_functions", "")]
	[InlineData("18_time", "HAS_TIME")]
	[InlineData("30_threads", "HAS_THREADS")]
	public async Task Tiny_image_selects_required_modules(string example, string feature)
	{
		var root = new DirectoryInfo(AppContext.BaseDirectory);
		while (root is not null && !File.Exists(Path.Combine(root.FullName, "Kern.slnx")))
			root = root.Parent;
		Assert.NotNull(root);
		string path = Path.Combine(root.FullName, "examples", example);
		var result = SourceCompiler.Compile(Path.Combine(path, "src", "main.kern"));
		Assert.True(result.Success);
		string image = TinyImage.Generate(KbcReader.Read(ApplicationBytecode.Write(result.Program!)));
		Assert.Equal(feature == "HAS_TIME", image.Contains("#define HAS_TIME"));
		Assert.Equal(feature == "HAS_THREADS", image.Contains("#define HAS_THREADS"));
		Assert.DoesNotContain(path, image);

		if (!RunMsvc)
			return;
		var dir = Directory.CreateTempSubdirectory("kern-tiny-");
		try
		{
			string output = await BuildAndRun(path, dir.FullName);
			// Обе очередности захвата amutex разрешены.
			output = output.Replace("""["B+", "B-", "A+", "A-"]""", """["A+", "A-", "B+", "B-"]""");
			Assert.Equal(File.ReadAllText(Path.Combine(path, "expected.out")).ReplaceLineEndings().TrimEnd(), output);
		}
		finally
		{
			dir.Delete(recursive: true);
		}
	}

	[Fact]
	public void Tiny_refuses_unsupported_instructions_and_bindings()
	{
		var fn = new FunctionDef { Name = "main", Code = [(int)OpCode.PushF64, 0, 0, (int)OpCode.Ret] };
		var module = new KbcModule { Name = "unit_test", EntryPoint = 0, FunctionPool = [fn] };
		Assert.Contains("PushF64", Assert.Throws<BuildException>(() => TinyImage.Generate(module)).Message);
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
					await BuildAndRun(file, Path.Combine(dir.FullName, "out"), "А Б", "🌍"));
		}
		finally
		{
			dir.Delete(recursive: true);
		}
	}

	private static bool RunMsvc => OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("KERN_TEST_TINY") == "1";

	private static async Task<string> BuildAndRun(string source, string directory, params string[] args)
	{
		var output = new StringWriter();
		var error = new StringWriter();
		Assert.True(BuildCommand.Run(["--tiny", source, "-o", directory], output, error) == 0, error.ToString());
		var host = Assert.Single(new DirectoryInfo(directory).GetFiles());
		Assert.Equal(".exe", host.Extension);
		Assert.InRange(host.Length, 1, 500 * 1024);
		var start = new ProcessStartInfo(host.FullName) { UseShellExecute = false, RedirectStandardOutput = true };
		foreach (string arg in args)
			start.ArgumentList.Add(arg);
		using var process = Process.Start(start)!;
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
