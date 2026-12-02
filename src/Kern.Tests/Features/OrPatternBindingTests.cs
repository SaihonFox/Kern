using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Связывания в or-паттернах (spec §11): каждая альтернатива связывает одинаковые имена
/// с одинаковыми типами, а guard и тело видят одно значение выбранной альтернативы.
/// </summary>
public sealed class OrPatternBindingTests
{
	[Fact]
	public void Constructor_alternatives_share_the_binding()
	{
		const string source = """
			unit width(i32 value)
			unit height(i32 value)
			type dimension = [width, height]

			fun size(dimension d) -> i32 {
				match d {
					width(var n) | height(var n) => n
				}
			}

			fun wide() -> i32 { size(width(3)) }
			fun tall() -> i32 { size(height(5)) }
			""";

		Assert.Equal(KValue.I32(3), StdPipeline.Run(source, "wide"));
		Assert.Equal(KValue.I32(5), StdPipeline.Run(source, "tall"));
	}

	[Fact]
	public void Guard_sees_the_shared_binding()
	{
		const string source = """
			unit width(i32 value)
			unit height(i32 value)
			type dimension = [width, height]

			fun size(dimension d) -> str {
				match d {
					width(var n) | height(var n) if n > 4 => "big"
					_ => "small"
				}
			}

			fun wide_small() -> str { size(width(3)) }
			fun tall_big() -> str { size(height(9)) }
			""";

		Assert.Equal(KValue.Str("small"), StdPipeline.Run(source, "wide_small"));
		Assert.Equal(KValue.Str("big"), StdPipeline.Run(source, "tall_big"));
	}

	[Fact]
	public void Structural_alternatives_share_the_binding()
	{
		const string source = """
			unit Point(i32 x, i32 y)

			fun first(Point p) -> i32 {
				match p {
					Point { x: var a, y: 0 } | Point { x: 0, y: var a } => a
				}
			}

			fun horizontal() -> i32 { first(Point(5, 0)) }
			fun vertical() -> i32 { first(Point(0, 5)) }
			""";

		Assert.Equal(KValue.I32(5), StdPipeline.Run(source, "horizontal"));
		Assert.Equal(KValue.I32(5), StdPipeline.Run(source, "vertical"));
	}

	[Fact]
	public void Is_pattern_shares_the_binding()
	{
		const string source = """
			unit width(i32 value)
			unit height(i32 value)
			type dimension = [width, height]

			fun measure(dimension d) -> i32 {
				if true && d is width(var n) | height(var n) {
					n * 2
				} else {
					0
				}
			}

			fun wide() -> i32 { measure(width(3)) }
			fun tall() -> i32 { measure(height(4)) }
			""";

		Assert.Equal(KValue.I32(6), StdPipeline.Run(source, "wide"));
		Assert.Equal(KValue.I32(8), StdPipeline.Run(source, "tall"));
	}

	[Fact]
	public void Plain_or_pattern_without_bindings_still_works()
	{
		const string source = """
			fun two() -> i32 {
				match 2 { 1 | 2 => 10; _ => 20 }
			}

			fun four() -> i32 {
				match 4 { 1..=3 | 5 => 10; _ => 20 }
			}
			""";

		Assert.Equal(KValue.I32(10), StdPipeline.Run(source, "two"));
		Assert.Equal(KValue.I32(20), StdPipeline.Run(source, "four"));
	}

	[Fact]
	public void Different_binding_names_report_KRN2115()
	{
		const string source = """
			unit width(i32 value)
			unit height(i32 value)
			type dimension = [width, height]

			fun size(dimension d) -> i32 {
				match d {
					width(var a) | height(var b) => a
				}
			}
			""";

		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Contains(diagnostics, diagnostic => diagnostic.Code == "KRN2115" && diagnostic.IsError);
	}

	[Fact]
	public void Different_binding_types_report_KRN2115()
	{
		const string source = """
			unit width(i32 value)
			unit height(str value)
			type dimension = [width, height]

			fun size(dimension d) -> i32 {
				match d {
					width(var n) | height(var n) => 1
				}
			}
			""";

		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Contains(diagnostics, diagnostic => diagnostic.Code == "KRN2115" && diagnostic.IsError);
	}

	[Fact]
	public void Binding_and_non_binding_alternatives_report_KRN2115()
	{
		const string source = """
			fun classify(i32 x) -> i32 {
				match x {
					1 | var n => n
					_ => 0
				}
			}
			""";

		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Contains(diagnostics, diagnostic => diagnostic.Code == "KRN2115" && diagnostic.IsError);
	}

	[Fact]
	public void Duplicate_binding_in_a_later_alternative_reports_KRN2106()
	{
		const string source = """
			unit pair(i32 a, i32 b)
			fun size(pair p) -> i32 {
				match p {
					pair(var n, _) | pair(var n, var n) => n
					_ => 0
				}
			}
			""";

		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Contains(diagnostics, diagnostic => diagnostic.Code == "KRN2106" && diagnostic.IsError);
	}
}
