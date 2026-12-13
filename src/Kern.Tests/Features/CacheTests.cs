using Kern.Binding.Resolution;
using Kern.Cli.Infrastructure;
using Kern.Runtime.Cache;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class CacheTests
{
	private static CompileResult Compile(string source) =>
		SourceCompiler.Compile(new ProjectSources("app", ".", [("src/main.kern", source)]));

	[Fact]
	public void Typed_cache_supports_units_factories_statistics_and_lru()
	{
		var compilation = Compile("""
			use kern.cache.*
			use kern.units.*
			use kern.tasks.*

			async fun load(i32 id) -> str {
				await tasks.delay(1)
				f"user${id}"
			}

			async fun exercise() -> str {
				var users = cache<i32, str>(capacity: 2, ttl: 5.minutes)
				users.set(1, "Alice")
				users.set(2, "Bob")
				var first = users.get(1) ?: "missing"
				users.set(3, "Carl")
				var absent = users.get_or(2, "missing")
				var third = users.get_or_add(3, fun(i32 id) -> str panic("повторная загрузка"))
				var fourth = await users.get_or_add_async(4, fun(i32 id) -> task<str> load(id))
				var again = users.get_or_add(4, fun(i32 id) -> str panic("повторная загрузка"))
				f"${first} ${absent} ${third} ${fourth} ${again} ${users.hits} ${users.misses} ${users.evictions}"
			}
			""");
		Assert.True(compilation.Success, compilation.FailureMessage ?? string.Join("\n", compilation.ProjectMessages));
		var vm = new Interpreter(compilation.Program!.Module, new NativeResolver(compilation.Program.Catalog));
		KValue result = vm.Run("exercise");
		Assert.Equal("Alice missing Carl user4 user4 3 2 2", (result.Ref is KTask task ? task.Unwrap() : result).AsStr);
	}

	[Fact]
	public void Invalid_key_and_value_are_rejected()
	{
		var result = Compile("use kern.cache.*\nfun main { var users = cache<i32, str>(2)\n users.set(\"key\", 42) }");
		Assert.False(result.Success);
		Assert.Contains(result.ProjectMessages, message => message.Contains("KRN1401"));
	}

	[Fact]
	public void Reading_does_not_extend_ttl_but_replacing_does()
	{
		long now = 0;
		var cache = new KernCache(2, 10, "lru", () => now);
		var one = KValue.I32(1);
		var two = KValue.I32(2);
		cache.Set(one, one);
		cache.Set(two, two);
		now = 9;
		Assert.True(cache.TryGet(one, out _));
		cache.Set(two, one);
		now = 10;
		Assert.False(cache.Has(one));
		Assert.True(cache.Has(two));
		Assert.Equal(1, cache.Count);
		Assert.Equal(1, cache.Expired);
		Assert.Equal(0, cache.Evictions);
		now = 19;
		Assert.Equal(0, cache.Count);
	}

	[Fact]
	public void Lfu_favors_frequent_keys_then_breaks_ties_by_recency()
	{
		var cache = new KernCache(2, null, "lfu");
		var one = KValue.I32(1);
		var two = KValue.I32(2);
		var three = KValue.I32(3);
		cache.Set(one, one);
		cache.Set(two, two);
		cache.Set(three, three);
		Assert.False(cache.Has(one));
		Assert.True(cache.TryGet(two, out _));
		Assert.True(cache.TryGet(two, out _));
		Assert.True(cache.TryGet(three, out _));
		cache.Set(one, one);
		Assert.True(cache.Has(two));
		Assert.False(cache.Has(three));
	}

	[Fact]
	public void Invalidation_blocks_stale_writes_from_pending_loads()
	{
		var cache = new KernCache(1, null, "lru");
		var key = KValue.I32(1);
		var first = cache.BeginLoad(key, out _)!;
		var second = cache.BeginLoad(key, out _)!;
		cache.AbortLoad(key, first);
		cache.FinishLoad(key, second, key);
		Assert.True(cache.Remove(key));
		var pending = cache.BeginLoad(key, out _)!;
		cache.Clear();
		cache.FinishLoad(key, pending, key);
		Assert.False(cache.Has(key));
	}

	[Fact]
	public void Invalid_settings_fail_early()
	{
		Assert.Throws<KernPanic>(() => new KernCache(0, 100, "lru"));
		Assert.Throws<KernPanic>(() => new KernCache(1, 0, "lru"));
		Assert.Throws<KernPanic>(() => new KernCache(1, null, "random"));
	}
}
