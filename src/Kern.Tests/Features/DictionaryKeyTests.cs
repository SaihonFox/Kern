using Kern.Compiler.Compilation;
using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class DictionaryKeyTests
{
	[Fact]
	public void Inherited_generic_method_uses_the_constructed_base_type()
	{
		const string source = """
			type base<T> {
				pub fun read -> str typeof<T>().name
			}
			type middle<U>[base<U>]
			type derived[middle<i32>]
			fun check -> str derived().read()
			""";
		Assert.Equal(KValue.Str("i32"), StdPipeline.Run(source, "check"));
	}

	[Fact]
	public void Generic_methods_bind_owner_types_and_check_erased_dictionary_results()
	{
		const string source = """
			type box<T>(T value) {
				fun make -> dict<T, i32> []
				pub fun erase -> object make()
				fun read -> T { T copy = value; copy }
				pub fun check<U>(U ignored) -> bool {
					_ = erase()
					_ = read()
					typeof<T>().name == "i32" && typeof<U>().name == "str"
				}
			}
			fun hide<T>(box<T> source) -> object source.erase()
			fun valid -> bool box<i32>(7).check("text")
			fun invalid { _ = hide(box<list<i32>>([1])) }
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "valid"));
		Assert.Contains("не хэшируем", StdPipeline.RunPanics(source, "invalid").Message);
	}

	[Theory]
	[InlineData("fun bad(dict<list<i32>, str> value) {}")]
	[InlineData("fun bad { dict<object, str> value = none }")]
	[InlineData("fun bad -> list<dict<array<i32>, str>> []")]
	[InlineData("fun bad(dict<box<list<i32>>, str> value) {}\nunit box<T>(T value)")]
	[InlineData("unit key { list<i32> values { get; set } }\nfun bad(dict<key, str> value) {}")]
	[InlineData("fun bad { var value = [(1, 2): 3] }")]
	[InlineData("fun make<K> -> dict<K, i32> []\nfun bad { var value = make<list<i32>>() }")]
	public void Rejects_unhashable_keys(string source)
	{
		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Contains(diagnostics, diagnostic =>
			diagnostic.Code == "KRN2101" && diagnostic.Message.Contains("не хэшируем", StringComparison.Ordinal));
	}

	[Fact]
	public void Checks_key_fields_after_collecting_both_sides_of_an_import_cycle()
	{
		var result = ProjectCompiler.Compile(
			[
				new("types.kern", "use consumer[accept]\npub unit key(list<i32> values)"),
				new("consumer.kern", "use types[key]\npub fun accept(dict<key, str> value) {}"),
			],
			"cycle",
			StdPipeline.Catalog());

		Assert.False(result.Success);
		Assert.Contains(result.Diagnostics, item =>
			item.Path == "consumer.kern" && item.Diagnostic.Code == "KRN2101" &&
			item.Diagnostic.Message.Contains("не хэшируем", StringComparison.Ordinal));
	}

	[Fact]
	public void Generic_dictionary_uses_the_concrete_key_and_value_types()
	{
		const string source = """
			unit box<T>(T value)
			fun make<K, V>(K key, V value) -> V {
				dict<K, V> entries = []
				entries[key] = value
				entries[key]
			}
			fun check -> str make(box<i32>(7), "семь")
			""";

		Assert.Equal(KValue.Str("семь"), StdPipeline.Run(source, "check"));
	}

	[Fact]
	public void Rejects_an_unhashable_reified_key_even_when_the_return_type_is_object()
	{
		const string source = """
			fun make<K> -> object {
				dict<K, i32> entries = []
				entries
			}
			unit box<T>(T value)
			fun invalid_list { _ = make<list<i32>>() }
			fun invalid_unit { _ = make<box<list<i32>>>() }
			""";

		var list = StdPipeline.RunPanics(source, "invalid_list").Message;
		Assert.Contains("list<i32>", list);
		Assert.Contains("не хэшируем", list);
		var unit = StdPipeline.RunPanics(source, "invalid_unit").Message;
		Assert.Contains("box<list<i32>>", unit);
		Assert.Contains("не хэшируем", unit);
	}

	[Fact]
	public void Async_and_generator_calls_keep_dictionary_type_arguments()
	{
		const string source = """
			async fun async_size<K> -> i32 {
				await delay(1)
				dict<K, i32> entries = []
				entries.len
			}
			fun generate<K> -> seq<i32> {
				dict<K, i32> entries = []
				yield entries.len
			}
			async fun check -> i32 {
				var sizes = generate<str>()
				await async_size<str>() + sizes.len
			}
			""";

		Assert.Equal(KValue.I32(1), StdPipeline.RunAsync(source, "check"));
	}

	[Fact]
	public void Returned_closure_checks_the_keys_of_its_captured_generic_type()
	{
		const string source = """
			fun factory<K> -> fun -> object
				fun -> object {
					dict<K, i32> entries = []
					entries
				}
			fun check {
				var create = factory<list<i32>>()
				_ = create()
			}
			""";

		var error = StdPipeline.RunPanics(source, "check").Message;
		Assert.Contains("list<i32>", error);
		Assert.Contains("не хэшируем", error);
	}
}
