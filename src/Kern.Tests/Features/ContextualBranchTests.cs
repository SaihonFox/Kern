using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class ContextualBranchTests
{
	[Fact]
	public void Expression_bodied_properties_use_the_declared_type()
	{
		const string source = """
			type values {
				pub dict<str, i64> items => ["a": 1]
				pub array<i32> empty => []
				pub u8 count => 7
			}
			fun check -> bool {
				var item = values()
				item.items["a"] == 1i64 && item.empty.len == 0 && item.count == 7b
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "check"));
	}

	[Fact]
	public void Branches_and_blocks_bind_literals_in_the_expected_context()
	{
		const string source = """
			fun array_branch(bool condition) -> array<i32> {
				if condition { <i32>[1] } else { [] }
			}
			fun dict_branch(bool condition) -> dict<str, i64> {
				match condition {
					true => { ["ключ": 2] }
					false => []
				}
			}
			fun block_value -> u8 {
				u8 result = if true {
					match true {
						true => { 7 }
						false => 8
					}
				} else { 9 }
				result
			}
			fun scalar_branch(bool condition) -> u8
				if condition { 7 } else { 8 }
			fun check -> bool {
				array_branch(true)[0] == 1 && array_branch(false).len == 0 &&
				dict_branch(true)["ключ"] == 2i64 && dict_branch(false).len == 0 &&
				block_value() == 7b && scalar_branch(false) == 8b
			}
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "check"));
	}

	[Fact]
	public void Branches_cannot_convert_non_literal_numbers_by_narrowing()
	{
		const string source = """
			fun check(i32 value) -> u8 if value > 0 { value } else { 1 }
			""";

		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Contains(diagnostics, diagnostic => diagnostic.Code == "KRN2102");
	}
}
