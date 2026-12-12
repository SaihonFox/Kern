using Kern.Bytecode;
using Kern.Cli;
using Kern.Cli.Build;
using Kern.Compiler.Semantics.Attributes;
using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class WasmCommandTests
{
	[Fact]
	public void Wasm_target_is_scoped_to_the_compilation()
	{
		const string source = """
			#[if(target = "wasm")] fun platform() -> str "wasm"
			#[if(target = "cli")] fun platform() -> str "cli"
			""";
		Assert.Equal(KValue.Str("wasm"), ConditionalCompilation.ForWasm(() => StdPipeline.Run(source, "platform")));
		Assert.Equal(KValue.Str("cli"), StdPipeline.Run(source, "platform"));
	}

	[Fact]
	public void Host_sources_and_uncompressed_bytecode_are_portable()
	{
		var module = StdPipeline.Compile("fun main { println(42) }").Module;
		WasmCompiler.CheckProfile(module);
		byte[] payload = KbcWriter.Write(module, compress: false);
		Assert.Equal(KbcWriter.Write(module), KbcWriter.Write(KbcReader.Read(payload)));
		var directory = Directory.CreateTempSubdirectory("kern-wasm-test-");
		try
		{
			string project = WasmCompiler.ExtractHost(directory.FullName, payload);
			Assert.True(File.Exists(project));
			string root = Path.GetDirectoryName(project)!;
			Assert.True(File.Exists(Path.Combine(root, "index.html")));
			Assert.True(File.Exists(Path.Combine(directory.FullName, "Kern.Bytecode", "KbcReader.cs")));
			Assert.Contains(Convert.ToBase64String(payload), File.ReadAllText(Path.Combine(root, "WasmProgram.g.cs")));
		}
		finally { directory.Delete(recursive: true); }
	}

	[Theory]
	[InlineData("fun main { println(file.list_dir(\".\")) }", "file.list_dir")]
	[InlineData("fun main { delay(10) }", "delay")]
	public void Unsupported_calls_fail_before_publish(string source, string member)
	{
		var module = StdPipeline.Compile(source).Module;
		var error = Assert.Throws<BuildException>(() => WasmCompiler.CheckProfile(module));
		Assert.Contains(member, error.Message);
		Assert.Contains("wasm", error.Message);
	}

	[Theory]
	[InlineData("-o", "bad.kbc")]
	[InlineData("--target", "linux-x64")]
	public void Invalid_arguments_are_rejected(string flag, string value)
	{
		using var errors = new StringWriter();
		Assert.Equal(2, KernCli.Run(["wasm", ".", flag, value], TextWriter.Null, errors));
		Assert.Contains("wasm", errors.ToString());
	}
}
