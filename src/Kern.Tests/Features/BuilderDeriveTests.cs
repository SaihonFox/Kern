using Kern.Cli.Infrastructure;
using Kern.Tests.Features.Support;
using Kern.Tests.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class BuilderDeriveTests
{
	[Fact]
	public void Builder_handles_required_fields_defaults_validation_and_copy()
	{
		const string source = """
			use kern.derive[derive]
			use kern.derive.protocols[builder]
			#[derive(builder)]
			type request {
				str! url
				#[range(0..=65535, include_start = false)]
				i32 port = 8080
			}

			fun missing() -> bool {
				match request.builder().try_build() {
					Err(msg) => msg.contains("request.url")
					Ok(_) => false
				}
			}
			fun invalid() -> bool {
				match request.builder().url("host").port(0).try_build() {
					Err(msg) => msg.contains("port")
					Ok(_) => false
				}
			}
			fun run() -> bool {
				var first = request.builder().url("host").build()
				var other = first.to_builder().port(443).build()
				missing() && invalid() && first.port == 8080 && other.port == 443 && other.url == first.url
			}
			fun incomplete() -> request request.builder().build()
			""";
		Assert.True(StdSourcePipeline.Run(source, "run").AsBool);
		Assert.Contains("request.url", Assert.Throws<KernPanic>(() => StdSourcePipeline.Run(source, "incomplete")).Message);
	}

	[Fact]
	public void Static_default_and_generic_builder_respect_primary_parameters()
	{
		const string source = """
			use kern.derive[derive]
			use kern.derive.protocols[default, builder]
			#[derive(default, builder)]
			type settings {
				str host = "local"
				i32 port = 8080
			}
			#[derive(builder)]
			unit! pair<T>(T value, i32 index = 2)
			fun run() -> str {
				var current = settings.default()
				var next_settings = current.to_builder().host("remote").build()
				var data = pair.builder<str>().value("ok").build()
				f"${current.host}:${next_settings.host}:${data.value}:${data.index}"
			}
			""";
		Assert.Equal(KValue.Str("local:remote:ok:2"), StdSourcePipeline.Run(source, "run"));
	}

	[Fact]
	public void Default_rejects_missing_primary_arguments()
	{
		var result = SourceCompiler.CompileFiles([("test.kern", "use kern.derive[derive]\nuse kern.derive.protocols[default]\n#[derive(default)]\ntype required_arg(str name)")],
			"app", StdPipeline.Catalog(), CompileOptions.Default);
		Assert.False(result.Success);
		Assert.Contains(result.ProjectMessages, message => message.Contains("derive(default)", StringComparison.Ordinal));
	}
}
