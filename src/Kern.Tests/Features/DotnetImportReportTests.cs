using Kern.Cli;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class DotnetImportReportTests
{
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Verbose_is_optional_and_does_not_create_warnings(bool project)
	{
		const string source = "use dotnet.System.IO[File]\nfun main { println(File.Exists(\"x\")) }";
		Assert.Empty(Check(source, project, 0, "--deny-warnings"));
		string report = Check(source, project, 0, "--verbose", "--deny-warnings");
		Assert.Contains("System.IO.File", report);
		Assert.Contains("File.OpenRead", report);
		Assert.Contains("System.IO.FileStream", report);
		Assert.DoesNotContain("File.Exists(", report);
	}

	[Fact]
	public void Failed_call_explains_only_the_requested_member()
	{
		string error = Check("use dotnet.System.IO[File]\nfun main { File.OpenRead(\"x\") }", false, 1);
		Assert.Contains("File.OpenRead", error);
		Assert.Contains("System.IO.FileStream", error);
		Assert.DoesNotContain("File.OpenWrite", error);
		string unknown = Check("use dotnet.System.IO[File]\nfun main { File.Missing() }", false, 1);
		Assert.DoesNotContain("Пропущено при use dotnet", unknown);
	}

	[Fact]
	public void Instance_member_is_matched_by_receiver()
	{
		string error = Check("use dotnet.System.Text[StringBuilder]\nfun main { var b = StringBuilder(); b.GetChunks() }", true, 1);
		Assert.Contains("StringBuilder.GetChunks", error);
		Assert.Contains("ChunkEnumerator", error);
	}

	private static string Check(string source, bool project, int expected, params string[] flags)
	{
		var directory = Directory.CreateTempSubdirectory("kern-dotnet-");
		try
		{
			string path = Path.Combine(directory.FullName, "main.kern");
			File.WriteAllText(path, source);
			using var stderr = new StringWriter();
			int code = KernCli.Run(["check", .. flags, project ? directory.FullName : path], TextWriter.Null, stderr);
			Assert.True(code == expected, stderr.ToString());
			return stderr.ToString();
		}
		finally { directory.Delete(recursive: true); }
	}
}
