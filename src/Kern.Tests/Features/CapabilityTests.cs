using Kern.Bytecode;
using Kern.Binding.Resolution;
using Kern.Cli.Infrastructure;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Capabilities (spec §7/§16): <c>#[needs(...)]</c> проверяется binder'ом, а
/// <c>--deny</c> — VM-политикой перед нативным вызовом. По умолчанию разрешено всё.
/// </summary>
public sealed class CapabilityTests
{
	[Fact]
	public void Declared_needs_must_cover_used_capabilities()
	{
		var module = StdPipeline.CompileOrNull(
			"""
			#[needs(net)]
			fun main() {
				println(file.read_text("data.txt"))
			}
			""",
			out var diagnostics);

		Assert.Null(module);
		Assert.Contains(diagnostics, diagnostic =>
			diagnostic.Code == "KRN2401" && diagnostic.Message.Contains("fs.read"));
	}

	[Fact]
	public void Without_needs_compiles_and_is_left_to_runtime_policy()
	{
		var module = StdPipeline.CompileOrNull(
			"""
			fun main() {
				println(file.read_text("data.txt"))
			}
			""",
			out var diagnostics);

		Assert.NotNull(module);
		Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.IsError);
	}

	[Fact]
	public void Needs_with_fs_scope_compiles()
	{
		var module = StdPipeline.CompileOrNull(
			"""
			#[needs(net, fs.read("data/"), fs.write("out/"))]
			fun main() {}
			""",
			out var diagnostics);

		Assert.NotNull(module);
		Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.IsError);
	}

	[Fact]
	public void Runtime_policy_allows_by_default_and_denies_native_capabilities()
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-cap-" + Guid.NewGuid().ToString("N") + ".txt");
		File.WriteAllText(file, "secret");
		try
		{
			string source = $$"""
				#[needs(fs.read)]
				fun read_it(str path) -> str {
					match file.read_text(path) {
						Ok(value) => value
						Err(message) => panic(message)
					}
				}
				""";
			var program = StdPipeline.Compile(source);
			var allowed = new Interpreter(program.Module, new NativeResolver(StdPipeline.Catalog()))
			{
				Capabilities = CapabilityPolicy.AllowAll,
			};
			Assert.Equal(KValue.Str("secret"), allowed.Run("read_it", KValue.Str(file)));

			var denied = new Interpreter(program.Module, new NativeResolver(StdPipeline.Catalog()))
			{
				Capabilities = new CapabilityPolicy(["fs.read"]),
			};
			Assert.Throws<KernPanic>(() => denied.Run("read_it", KValue.Str(file)));

			var deniedAll = new Interpreter(program.Module, new NativeResolver(StdPipeline.Catalog()))
			{
				Capabilities = new CapabilityPolicy(["all"]),
			};
			Assert.Throws<KernPanic>(() => deniedAll.Run("read_it", KValue.Str(file)));
		}
		finally
		{
			File.Delete(file);
		}
	}

	[Fact]
	public void Scoped_file_copy_checks_both_paths_from_bytecode()
	{
		string root = Path.Combine(Path.GetTempPath(), "kern-scope-" + Guid.NewGuid().ToString("N"));
		string input = Path.Combine(root, "data");
		string output = Path.Combine(root, "out");
		string neighbor = Path.Combine(root, "database");
		Directory.CreateDirectory(input);
		Directory.CreateDirectory(output);
		Directory.CreateDirectory(neighbor);
		try
		{
			string source = $$"""
				#[needs(fs.read, fs.write)]
				fun call_copy(str from, str to) {
					copy_file(from, to)
				}

				#[needs(fs.read({{QuotePath(input)}}), fs.write({{QuotePath(output)}}))]
				fun copy_file(str from, str to) {
					match file.copy(from, to) {
						Ok(_) => println("ok")
						Err(message) => panic(message)
					}
				}
				""";
			string data = Path.Combine(input, "source.txt");
			string destination = Path.Combine(output, "destination.txt");
			string outside = Path.Combine(neighbor, "outside.txt");
			File.WriteAllText(data, "text");
			var program = StdPipeline.Compile(source);
			var stored = KbcReader.Read(KbcWriter.Write(program.Module));
			var vm = new Interpreter(stored, new NativeResolver(StdPipeline.Catalog()));

			vm.Run("call_copy", KValue.Str(data), KValue.Str(destination));
			Assert.Equal("text", File.ReadAllText(destination));
			var write = Assert.Throws<KernPanic>(() => vm.Run("call_copy", KValue.Str(data), KValue.Str(outside)));
			Assert.Contains("fs.write", write.Message);
			Assert.False(File.Exists(outside));
			File.WriteAllText(outside, "outside");
			var read = Assert.Throws<KernPanic>(() => vm.Run("call_copy", KValue.Str(outside), KValue.Str(destination)));
			Assert.Contains("fs.read", read.Message);
		}
		finally
		{
			Directory.Delete(root, recursive: true);
		}
	}

	[Theory]
	[InlineData("config.load(path)", "fs.read")]
	[InlineData("log.to_file(path)", "fs.write")]
	[InlineData("compress.zip_list(path)", "fs.read")]
	[InlineData("compress.gzip_file(\"allowed/a.txt\", path)", "fs.write")]
	public void File_scopes_cover_library_paths_in_serialized_bytecode(string call, string permission)
	{
		string source = $$"""
			#[needs(fs.read("allowed"), fs.write("allowed"))]
			fun probe(str path) { {{call}} }
			""";
		var program = StdPipeline.Compile(source);
		var module = KbcReader.Read(KbcWriter.Write(program.Module));
		var vm = new Interpreter(module, new NativeResolver(StdPipeline.Catalog()));
		var panic = Assert.Throws<KernPanic>(() => vm.Run("probe", KValue.Str("outside/other.txt")));
		Assert.Contains(permission, panic.Message);
	}

	[Fact]
	public void Helper_cannot_widen_parent_scope_or_leak_it_after_return()
	{
		var module = StdPipeline.Compile("""
			#[needs(fs.read("allowed"))]
			fun outer(str path) -> bool helper(path)
			fun helper(str path) -> bool file.exists(path)
			""").Module;
		var vm = new Interpreter(module, new NativeResolver(StdPipeline.Catalog()));
		KValue path = KValue.Str("outside/no-such-file.txt");
		Assert.Throws<KernPanic>(() => vm.Run("outer", path));
		Assert.False(vm.Run("helper", path).AsBool);
	}

	[Fact]
	public void Async_helpers_inherit_parent_file_scopes()
	{
		const string source = """
			#[needs(fs.read("allowed"))]
			async fun outer(str path) -> bool await helper(path)
			async fun helper(str path) -> bool file.exists(path)
			""";
		Assert.Throws<KernPanic>(() => StdPipeline.RunAsync(source, "outer", KValue.Str("outside/a.txt")));
	}

	private static string QuotePath(string path) => "\"" + path.Replace('\\', '/') + "\"";

	[Fact]
	public void Cli_parses_deny_list_and_rejects_removed_allow()
	{
		string file = Path.Combine(Path.GetTempPath(), "kern-cap-cli-" + Guid.NewGuid().ToString("N") + ".kern");
		File.WriteAllText(file, "fun main() {}");
		try
		{
			var stderr = new StringWriter();
			bool parsed = SourceArguments.TryParse(
				["--deny", "fs.write,net", file],
				"run",
				allowOutput: false,
				allowProgramArguments: false,
				stderr,
				out _,
				out _,
				out _,
				out _,
				out CliOptions options);

			Assert.True(parsed, stderr.ToString());
			Assert.Equal(["fs.write", "net"], options.DenyCapabilities);

			var allowError = new StringWriter();
			bool allowParsed = SourceArguments.TryParse(
				["--allow", "net", file],
				"run",
				allowOutput: false,
				allowProgramArguments: false,
				allowError,
				out _,
				out _,
				out _,
				out _,
				out _);
			Assert.False(allowParsed);
			Assert.Contains("--allow удалён", allowError.ToString());
		}
		finally
		{
			File.Delete(file);
		}
	}
}
