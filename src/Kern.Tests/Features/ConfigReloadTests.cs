using Kern.Binding.Resolution;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class ConfigReloadTests
{
	[Fact]
	public void Reload_replaces_removed_keys_and_keeps_last_valid_snapshot_on_error()
	{
		var program = StdPipeline.Compile("""
			use kern.config.*
			fun poll(str path, config current) -> str {
				match config.reload_if_changed(path, current) {
					Ok(changed) => if changed { "changed" } else { "same" }
					Err(_) => "error"
				}
			}
			fun create() -> config config.empty()
			fun read(config current) -> str current.get_or("key", "missing")
			""");
		var vm = new Interpreter(program.Module, new NativeResolver(StdPipeline.Catalog()));
		var config = vm.Run("create");
		string path = Path.Combine(Path.GetTempPath(), $"kern-reload-{Guid.NewGuid():N}.json");
		string Reload(string text)
		{
			File.WriteAllText(path, text);
			return vm.Run("poll", KValue.Str(path), config).AsStr;
		}

		try
		{
			Assert.Equal("changed", Reload("""{"key":1,"values":[1,2]}"""));
			Assert.Equal("same", Reload("""{ "key":1, "values":[1,2] }"""));
			Assert.Equal("changed", Reload("""{"key":1,"values":[2,1]}"""));
			Assert.Equal("error", Reload("{"));
			Assert.Equal("1", vm.Run("read", config).AsStr);
			Assert.Equal("changed", Reload("{}"));
			Assert.Equal("missing", vm.Run("read", config).AsStr);
		}
		finally
		{
			File.Delete(path);
		}
	}

	[Fact]
	public void Reload_checks_the_read_scope_each_time()
	{
		var panic = Assert.Throws<KernPanic>(() => StdPipeline.Run("""
			#[needs(fs.read("allowed"))]
			fun probe(str path) { config.reload_if_changed(path, config.empty()) }
			""", "probe", KValue.Str("outside/app.json")));
		Assert.Contains("fs.read", panic.Message);
	}
}
