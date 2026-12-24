using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class ReceiverIndexTests
{
	[Fact]
	public void Extensions_index_the_receiver_and_chain_member_access()
	{
		const string source = """
			fun list<T>.head_item() -> T $[0]
			fun list<str>.size_at(i32 i) -> i32 $[i].len
			fun list<i32>.after(i32 i) -> i32 $[i + 1]
			fun dict<str, i32>.port_number() -> i32 $["port"]
			fun str.prefix() -> str $[..2]
			fun run() -> bool {
				var options = <str: i32>["port": 80]
				ret [1, 2].head_item() == 1 && ["abc"].size_at(0) == 3 &&
					[2, 4].after(0) == 4 && options.port_number() == 80 && "abcd".prefix() == "ab"
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Parameter_shadows_parent_for_index_but_not_for_explicit_member_selection()
	{
		const string source = """
			open type base_item {
				fun number() -> i32 20
			}
			type box(i32 value)[base_item] {
				op [](i32 i) -> i32 $value + i
				op []=(i32 i, i32 v) { $value = v + i }
				fun check(i32 base_item) -> i32 {
					$[0] = 10
					$[base_item] + $[base_item]number()
				}
			}
			fun run() -> i32 box(0).check(2)
			""";
		Assert.Equal(KValue.I32(32), StdPipeline.Run(source, "run"));
	}
}
