using System.Diagnostics;
using Kern.Cli.Build;
using Kern.Cli.Infrastructure;
using Kern.Tests.Features.Support;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class NativeImageTests
{
	private const string RoundTrip = """
		use kern.image.*
		use kern.color.*
		fun main() {
			var img = image.create(4, 2, color.rgb(20, 40, 60))
			match img.save("test.png") {
				Err(reason) => panic(reason)
				Ok(_) => match image.open("test.png") {
					Ok(loaded) => {
						println(loaded.width)
						println(loaded.height)
						println(loaded.pixel(3, 1).b)
					}
					Err(reason) => panic(reason)
				}
			}
		}
		""";

	[Theory]
	[InlineData(RoundTrip, true)]
	[InlineData("fun main() { println(1) }", false)]
	public void Skia_is_only_needed_for_image_calls(string source, bool usesSkia)
	{
		var result = SourceCompiler.CompileFiles([("main.kern", source)], "app", StdPipeline.Catalog(), CompileOptions.Default);
		Assert.True(result.Success, string.Join('\n', result.ProjectMessages));
		Assert.Equal(usesSkia, NativeCompiler.UsesSkia(result.Program!));
		Assert.Equal(usesSkia, ProgramBundle.RuntimeFiles(result.Program!.Module, []).Contains("SkiaSharp"));
		Assert.True(NativeCompiler.AotCompatible(result.Program!, null, new CliOptions(), out var reason), reason);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task Published_image_app_roundtrips_png_with_its_own_codec(bool full)
	{
		if (!full && !OperatingSystem.IsWindows()) return;
		if (Environment.GetEnvironmentVariable(full ? "KERN_TEST_NATIVE_AOT" : "KERN_TEST_TINY_STD") != "1")
			return;

		var directory = Directory.CreateTempSubdirectory("kern-aot-image-");
		try
		{
			string file = Path.Combine(directory.FullName, "roundtrip.kern");
			string output = Path.Combine(directory.FullName, "out");
			File.WriteAllText(file, RoundTrip);
			var log = new StringWriter();
			string exe = NativeCompiler.BuildFile(file, output, new CliOptions { Verbose = true, Full = full }, log);
			Assert.Contains(full ? "native: NativeAOT" : "native: Tiny VM (win-x64)", log.ToString());
			Assert.DoesNotContain("single-file", log.ToString());
			string codec = OperatingSystem.IsWindows() ? "libSkiaSharp.dll" :
				OperatingSystem.IsMacOS() ? "libSkiaSharp.dylib" : "libSkiaSharp.so";
			Assert.True(File.Exists(Path.Combine(output, codec)), log.ToString());

			var start = new ProcessStartInfo(exe)
			{
				WorkingDirectory = directory.FullName,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
			};
			using Process process = Process.Start(start)!;
			var cancellation = TestContext.Current.CancellationToken;
			var stderr = process.StandardError.ReadToEndAsync(cancellation);
			string stdout = await process.StandardOutput.ReadToEndAsync(cancellation);
			await process.WaitForExitAsync(cancellation);
			Assert.True(process.ExitCode == 0, await stderr);
			Assert.Equal(["4", "2", "60"], stdout.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
			Assert.True(File.Exists(Path.Combine(directory.FullName, "test.png")));
		}
		finally
		{
			await PublishedTestApp.CleanAsync(directory);
		}
	}
}
