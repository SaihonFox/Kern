using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class PropertyAttributeTests
{
	[Fact]
	public void Observable_emits_old_and_new_values_only_on_actual_changes()
	{
		const string source = """
			type Counter {
				#[observable] i32 count { get; set } = 2
			}
			fun run() -> str {
				var c = Counter()
				list<str> seen = []
				c.count_changed += fun((i32 old_value, i32 new_value) change) {
					seen.add(f"${change.old_value}:${change.new_value}")
				}
				c.count = 2
				c.count = 4
				c.count = 4
				c.count += 1
				f"${seen.len}/${seen[0]}/${seen[1]}/${c.count}"
			}
			""";
		Assert.Equal(KValue.Str("2/2:4/4:5/5"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Constructor_writes_do_not_notify_even_after_subscribing()
	{
		const string source = """
			type Counter {
				#[observable] i32 count { get; set } = 1
				ctor(list<i32> seen) {
					count_changed += fun((i32 old_value, i32 new_value) change) { seen.add(change.new_value) }
					$count = 2
				}
			}
			fun run() -> str {
				list<i32> seen = []
				var c = Counter(seen)
				c.count = 3
				f"${seen.len}/${seen[0]}"
			}
			""";
		Assert.Equal(KValue.Str("1/3"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Memo_recomputes_on_dependency_changes_and_is_per_instance()
	{
		const string source = """
			type Rect(i32 width) {
				i32 height { get; set } = 2
				i32 calls = 0
				#[memo(width, height)]
				i32 area {
					get {
						calls += 1
						ret width * height
					}
				}
				#[memo] i32 initial => width
			}
			fun run() -> str {
				var r = Rect(3)
				var s = Rect(4)
				var a = f"${r.initial}/${r.area}/${r.area}/${r.calls}/${s.area}/${s.calls}"
				r.width = 4
				var b = f"${r.initial}/${r.area}/${r.calls}"
				r.height = 3
				f"${a}/${b}/${r.area}/${r.calls}"
			}
			""";
		Assert.Equal(KValue.Str("3/6/6/1/8/1/3/8/2/12/3"), StdPipeline.Run(source, "run"));
	}

	[Theory]
	[InlineData("#[memo(missing)] i32 area => width")]
	[InlineData("#[memo(width, width)] i32 area => width")]
	[InlineData("#[memo(area)] i32 area => width")]
	[InlineData("#[memo(other)] i32 area => width; #[memo(area)] i32 other => width")]
	[InlineData("#[memo] i32 area { get; set }")]
	[InlineData("#[observable] i32 area => width")]
	[InlineData("#[observable] i32 area { get; set } = 0; i32 area_changed = 0")]
	public void Rejects_invalid_property_attributes(string member)
	{
		string source = $"type Rect(i32 width) {{ {member} }}";
		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Contains(diagnostics, d => d.IsError);
	}
}
