using Kern.Lib.Di;
using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class DiFactoryTests
{
	[Theory]
	[InlineData("fun() 42")]
	[InlineData("fun() { item(42) }")]
	[InlineData("fun(i32 n) item(n)")]
	public void Factories_must_match_the_registration(string factory)
	{
		string source = $$"""
			use kern.di[container]
			type item(i32 number)
			fun run() {
				var c = container()
				c.singleton<item>({{factory}})
			}
			""";
		var outcome = StdPipeline.CompileWithDiagnostics(source, StdPipeline.Catalog(typeof(KernContainer).Assembly));
		Assert.Contains(outcome.Diagnostics, diagnostic => diagnostic.IsError);
	}

	[Fact]
	public void Expression_factories_get_the_registered_type()
	{
		const string source = """
			use kern.di[container]
			type item(i32 number)
			fun run() -> i32 {
				var c = container()
				c.singleton<item>(fun() item(7))
				c.transient<item>(fun(container k) item(k.get<item>().number + 1), "second")
				c.scoped<item>(fun() item(9), "third")
				c.get<item>().number + c.get<item>("second").number + c.get<item>("third").number
			}
			""";
		Assert.Equal(KValue.I32(24), StdPipeline.RunWithLibraries(source, "run", [typeof(KernContainer).Assembly]));
	}
}
