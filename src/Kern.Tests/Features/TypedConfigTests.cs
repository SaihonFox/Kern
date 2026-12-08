using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class TypedConfigTests
{
	private const string Declarations = """
		use kern.config.*

		unit database(str host, i32 port)
		unit settings(database db, bool debug, list<i32> levels, str? label)

		""";

	[Fact]
	public void Loads_fields_in_order_defaults_file_then_environment()
	{
		string prefix = "KERN_CONFIG_" + Guid.NewGuid().ToString("N").ToUpperInvariant() + "_";
		string path = TempConfig(".json", """{"db":{"host":"from-file"},"debug":true,"levels":[1,2],"label":null}""");
		Environment.SetEnvironmentVariable(prefix + "DB__PORT", "5432");
		Environment.SetEnvironmentVariable(prefix + "DEBUG", "false");
		try
		{
			const string source = Declarations + """
				fun probe(str path, str prefix) -> bool {
					var defaults = settings(database("fallback", 80), true, [3], "fallback")
					match config.load<settings>(path, defaults: defaults, env_prefix: prefix) {
						Ok(value) => value.db.host == "from-file" && value.db.port == 5432 &&
							!value.debug && value.levels.len == 2 && value.levels[1] == 2 && value.label == nil
						Err(message) => panic(message)
					}
				}
				""";
			Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "probe", KValue.Str(path), KValue.Str(prefix)));
		}
		finally
		{
			Environment.SetEnvironmentVariable(prefix + "DB__PORT", null);
			Environment.SetEnvironmentVariable(prefix + "DEBUG", null);
			File.Delete(path);
		}
	}

	[Theory]
	[InlineData(".yaml", "db:\n  host: local\n  port: 80\ndebug: true\nlevels: [1, 2]")]
	[InlineData(".env", "db.host=local\ndb.port=80\ndebug=true\nlevels=[1, 2]")]
	[InlineData(".properties", "db.host=local\ndb.port=80\ndebug=true\nlevels=[1, 2]")]
	public void Supports_existing_formats_and_does_not_read_environment_without_prefix(string extension, string content)
	{
		string path = TempConfig(extension, content);
		try
		{
			const string source = Declarations + """
				fun probe(str path) -> bool {
					match config.load<settings>(path) {
						Ok(value) => value.db.host == "local" && value.db.port == 80 &&
							value.debug && value.levels.len == 2 && value.label == nil
						Err(message) => panic(message)
					}
				}

				fun legacy(str path) -> bool {
					match config.load(path) {
						Ok(value) => value.get_or("db.host", "") == "local"
						Err(message) => panic(message)
					}
				}
				""";
			Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "probe", KValue.Str(path)));
			Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "legacy", KValue.Str(path)));
		}
		finally
		{
			File.Delete(path);
		}
	}

	[Theory]
	[InlineData("""{"db":{"host":"local"}}""", "db.port")]
	[InlineData("""{"db":{"host":"local","port":2147483648}}""", "db.port")]
	[InlineData("""{"db":{"host":"local","port":80},"debug":true,"levels":[false]}""", "levels[0]")]
	public void Reports_the_path_of_an_invalid_field(string content, string field)
	{
		string path = TempConfig(".json", content);
		try
		{
			const string source = Declarations + """
				fun error(str path) -> str {
					match config.load<settings>(path) {
						Ok(_) => ""
						Err(message) => message
					}
				}
				""";
			Assert.Contains($"'{field}'", StdPipeline.Run(source, "error", KValue.Str(path)).AsStr);
		}
		finally
		{
			File.Delete(path);
		}
	}

	private static string TempConfig(string extension, string text)
	{
		string path = Path.Combine(Path.GetTempPath(), $"kern-config-{Guid.NewGuid():N}{extension}");
		File.WriteAllText(path, text);
		return path;
	}
}
