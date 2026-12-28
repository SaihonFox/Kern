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
	public void Async_main_and_timers_link_on_both_targets()
	{
		var module = StdPipeline.Compile("async fun main() { await delay(10)\n time.sleep(1) }").Module;
		Assert.False(WasmCompiler.UsesJsonTools(module));
		WasmCompiler.CheckProfile(module);
		WasmCompiler.CheckProfile(module, browser: true);
	}

	[Theory]
	[InlineData("fun main() -> i32 { time.sleep(2)\n 17 }")]
	[InlineData("async fun main() -> i32 { await delay(1)\n time.sleep(2)\n 17 }")]
	public void Browser_sleep_resumes_the_calling_frame(string source)
	{
		var module = StdPipeline.Compile(source).Module;
		WasmCompiler.LowerBrowserSleep(module);
		WasmCompiler.CheckProfile(module, browser: true);
		Assert.DoesNotContain(module.FunctionPool, f => f.NativeKey == "kern.time|sleep|m|1|i32");
		var vm = new Interpreter(module, new StaticNativeResolver(CoreNativeTable.Create()));
		var task = vm.StartAsync(KValue.Obj(module.FunctionPool[module.EntryPoint]));
		Assert.Equal(17, task.GetResult(vm).AsI32);
	}

	[Fact]
	public void Wasm_json_tools_match_cli_for_values_and_errors()
	{
		const string source = """
			use kern.json.*
			fun inspect() -> str {
				var output = format(json.query("{\"x\":[1,2,null]}", "$.x[*]"))
				output += format(json.query("[", "$"))
				output += format(json.patch("[1]", "[{\"op\":\"replace\",\"path\":\"/0\",\"value\":4}]"))
				output += format(json.patch("{}", "[{\"op\":\"remove\",\"path\":\"/missing\"}]"))
				output += format(json.validate_schema("1", "{\"type\":\"integer\"}"))
				output += format(json.validate_schema("false", "{\"type\":\"integer\"}"))
				output += format(json.validate_schema("1", "{"))
				output
			}
			fun main { println(inspect()) }
			""";
		var module = StdPipeline.Compile(source).Module;
		Assert.True(WasmCompiler.UsesJsonTools(module));
		WasmCompiler.CheckProfile(module);
		WasmCompiler.CheckProfile(module, browser: true);
		var table = CoreNativeTable.Create();
		table.AddRange(StdNativeTable.Create());
		var vm = new Interpreter(module, new StaticNativeResolver(table));
		Assert.Equal(StdPipeline.Run(source, "inspect").AsStr, vm.Run("inspect").AsStr);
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

	[Fact]
	public void Wasi_files_respect_needs_and_are_rejected_in_browser()
	{
		string root = Directory.CreateTempSubdirectory("kern-wasi-").FullName;
		try
		{
			string path = Directory.CreateDirectory(Path.Combine(root, "data")).FullName.Replace('\\', '/');
			string source = $$"""
				#[needs(fs.read("{{path}}"), fs.write("{{path}}"))]
				fun main {
					file.write_lines("{{path}}/lines", ["Раз", "Два"])
					file.copy("{{path}}/lines", "{{path}}/../outside")
				}
				""";
			var module = StdPipeline.Compile(source).Module;
			WasmCompiler.CheckProfile(module);
			Assert.Contains("file.write_lines", Assert.Throws<BuildException>(() => WasmCompiler.CheckProfile(module, browser: true)).Message);
			var table = CoreNativeTable.Create();
			table.AddRange(StdNativeTable.Create());
			table.AddRange(WasiFileTable.Create());
			var vm = new Interpreter(module, new StaticNativeResolver(table));
			Assert.Contains("fs.write", Assert.Throws<KernPanic>(() => vm.Run("main")).Message);
			Assert.Equal("Раз\nДва\n", File.ReadAllText(Path.Combine(path, "lines")));
		}
		finally { Directory.Delete(root, true); }
	}

	[Theory]
	[InlineData("fun main { println(env.get(\"HOME\")) }", "env.get")]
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
