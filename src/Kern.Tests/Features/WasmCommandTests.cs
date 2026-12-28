using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli;
using Kern.Cli.Build;
using Kern.Compiler.Semantics.Attributes;
using Kern.Runtime.Core;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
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
			string[] files = ["Program.cs", "JsExports.cs", "HostRunner.cs", "index.html", "run.mjs", "run.d.mts"];
			foreach (string file in files)
				Assert.True(File.Exists(Path.Combine(root, file)), file);
			Assert.True(File.Exists(Path.Combine(directory.FullName, "Kern.Bytecode", "KbcReader.cs")));
			Assert.Contains(Convert.ToBase64String(payload), File.ReadAllText(Path.Combine(root, "WasmProgram.g.cs")));
		}
		finally { directory.Delete(recursive: true); }
	}

	[Fact]
	public void Wasm_profile_links_and_executes_data_formats()
	{
		const string source = """
			use kern.ini.*
			use kern.json.*
			use kern.toml.*
			use kern.yaml.*

			unit settings(str name, i32 limit)

			fun inspect() -> str {
				var output = ""
				match ini.parse("[app]\nname = Kern") {
					Ok(sections) => { output += sections["app"]["name"] }
					Err(reason) => panic(reason)
				}
				match toml.parse("limit = 42") {
					Ok(values) => { output += "/" + format(values["limit"]) }
					Err(reason) => panic(reason)
				}
				match yaml.parse("enabled: true") {
					Ok(value) => { output += "/" + json.to_str(value) }
					Err(reason) => panic(reason)
				}
				match json.from_str<settings>("{\"name\":\"Kern\",\"limit\":7}") {
					Ok(model) => { output += f"/${model.name}/${model.limit}" }
					Err(reason) => panic(reason)
				}
				match json.parse("{") {
					Ok(_) => panic("Ожидалась ошибка JSON")
					Err(_) => { output += "/invalid" }
				}
				output
			}

			fun main { println(inspect()) }
			""";
		var module = StdPipeline.Compile(source).Module;
		WasmCompiler.CheckProfile(module);
		var table = CoreNativeTable.Create();
		table.AddRange(StdNativeTable.Create());
		var vm = new Interpreter(module, new StaticNativeResolver(table));
		Assert.Equal("Kern/42/{\"enabled\":true}/Kern/7/invalid", vm.Run("inspect").AsStr);
	}

	[Fact]
	public void Named_js_handlers_link_only_for_browser()
	{
		const string source = """
			use kern.js.*
			fun main() {
				println(js.register("echo", fun(str json) -> result<str, str> {
					ret js.call("wrap", json)
				}))
			}
			""";
		var module = StdPipeline.Compile(source).Module;
		WasmCompiler.CheckProfile(module, browser: true);
		Assert.Contains("kern.js", Assert.Throws<BuildException>(() => WasmCompiler.CheckProfile(module)).Message);
	}

	[Theory]
	[InlineData("fun main { println(file.list_dir(\".\")) }", "file.list_dir")]
	[InlineData("fun main { delay(10) }", "delay")]
	[InlineData("use kern.json.*\nfun main { println(json.query(\"{}\", \"$\")) }", "json.query")]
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
