using Kern.Embedding;
using Kern.Runtime.Color;
using Xunit;

namespace Kern.Tests.Features;

public sealed class EmbeddingTests
{
	[Fact]
	public void Plugins_share_callbacks_but_isolate_variables()
	{
		int calls = 0;
		var host = new KernHost()
			.Variable("score", 10)
			.Bind("bonus", (Func<int, int>)(n => { calls++; return n * 2; }));
		const string source = """
			fun hit(i32 n) -> i32 {
				set_score(get_score() + bonus(n))
				get_score()
			}
			""";
		var first = host.Compile(source);
		var second = host.Compile(source);
		first.Set("score", 40);
		Assert.Equal(42, first.Call<int>("hit", 1));
		Assert.Equal(42, first.Get<int>("score"));
		Assert.Equal(14, second.Call<int>("hit", 2));
		Assert.Equal(2, calls);
		Assert.Throws<ArgumentException>(() => second.Set("score", "42"));
	}

	[Fact]
	public void Only_registered_types_and_modules_are_available()
	{
		const string source = "fun red() -> i32 rgb(42, 0, 0).r";
		var host = new KernHost();
		Assert.Throws<KernCompilationException>(() => host.Compile(source));
		host.Register(typeof(Rgba)).Register(typeof(ColorMembers)).Register(typeof(ColorApi));
		Assert.Equal(42, host.Compile(source).Call<int>("red"));
		Assert.Throws<KernCompilationException>(() => host.Compile("fun run() { exit(0) }"));
		Assert.Throws<ArgumentException>(() => host.Register(typeof(Environment)));
	}

	[Fact]
	public void Limits_abort_execution_and_retire_the_vm()
	{
		const string source = "fun spin() { loop {} }";
		foreach (var limits in new[]
		{
			new KernLimits(Instructions: 100),
			new KernLimits(AllocationBytes: 1),
			new KernLimits(Timeout: TimeSpan.FromMilliseconds(10)),
		})
		{
			var script = new KernHost().Compile(source, limits);
			Assert.Throws<KernLimitException>(() => script.Call("spin"));
			Assert.Throws<InvalidOperationException>(() => script.Call("spin"));
		}
	}

	[Fact]
	public void Budget_resets_between_successful_calls()
	{
		var script = new KernHost().Compile("fun plus(i32 n) -> i32 n + 1", new KernLimits(Instructions: 20));
		Assert.Throws<ArgumentException>(() => script.Call("plus", "42"));
		for (int i = 0; i < 50; i++)
			Assert.Equal(i + 1, script.Call<int>("plus", i));
	}
}
