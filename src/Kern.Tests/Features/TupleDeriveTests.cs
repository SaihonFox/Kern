using Kern.Cli.Infrastructure;
using Kern.Tests.Features.Support;
using Kern.Tests.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class TupleDeriveTests
{
	[Fact]
	public void Named_tuple_round_trips_and_class_deconstructs()
	{
		const string source = """
			use kern.derive[derive]
			use kern.derive.protocols[to_tuple, from_tuple, deconstruct]
			#[derive(to_tuple, from_tuple, deconstruct)]
			type person(str name, i32 age)

			fun run() -> str {
				var anna = person.from_tuple(("Anna", 18))
				var pair = anna.to_tuple()
				var (name, age) = person.from_tuple(pair)
				f"${name}:${age}:${pair.name}:${pair.age}"
			}
			""";
		Assert.Equal(KValue.Str("Anna:18:Anna:18"), StdSourcePipeline.Run(source, "run"));
	}

	[Fact]
	public void Generic_unit_and_declared_fields_keep_their_types_and_order()
	{
		const string source = """
			use kern.derive[derive]
			use kern.derive.protocols[to_tuple, from_tuple]
			#[derive(to_tuple, from_tuple)]
			unit pair<T>(T a, T b)

			#[derive(to_tuple, from_tuple)]
			type entry {
				i32 id
				str title
				i32 doubled => id * 2
			}

			fun run() -> i32 {
				var e = entry.from_tuple((id = 7, title = "abc"))
				var p = pair.from_tuple((e.to_tuple().id, e.doubled))
				var fields = p.to_tuple()
				fields.a + fields.b
			}
			""";
		Assert.Equal(KValue.I32(21), StdSourcePipeline.Run(source, "run"));
	}

	[Fact]
	public void User_deconstructor_runs_once_even_with_discard()
	{
		const string source = """
			type item {
				i32 reads = 0
				fun deconstruct() -> (i32, i32) {
					reads += 1
					(reads, 2)
				}
			}

			fun run() -> i32 {
				var value = item()
				var (_, second) = value
				value.reads + second
			}
			""";
		Assert.Equal(KValue.I32(3), StdSourcePipeline.Run(source, "run"));
	}

	[Fact]
	public void Missing_tuple_shape_has_a_macro_diagnostic()
	{
		var result = SourceCompiler.CompileFiles(
			[("main.kern", "use kern.derive[derive]\nuse kern.derive.protocols[to_tuple]\n#[derive(to_tuple)]\ntype single(i32 x)\nfun main {}")],
			"app", StdPipeline.Catalog(), CompileOptions.Default);
		Assert.False(result.Success);
		Assert.Contains(result.ProjectMessages, message => message.Contains("не менее двух полей"));
	}
}
