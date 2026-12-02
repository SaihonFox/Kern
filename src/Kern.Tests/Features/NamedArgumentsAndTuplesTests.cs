using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Сокращённые именованные аргументы <c>f(host:)</c> (spec §6) и именованные литералы
/// кортежей <c>(lo = 1, hi = 10)</c> (spec §3).
/// </summary>
public sealed class NamedArgumentsAndTuplesTests
{
	[Fact]
	public void Named_argument_shorthand_uses_the_local_value()
	{
		const string source = """
			fun connect(str host, i32 port) -> str {
				host + ":" + port.to_str()
			}

			fun shorthand() -> str {
				var host = "localhost"
				var port = 8080
				connect(host:, port:)
			}
			""";

		Assert.Equal(KValue.Str("localhost:8080"), StdPipeline.Run(source, "shorthand"));
	}

	[Fact]
	public void Named_argument_shorthand_mixes_with_positional_arguments()
	{
		const string source = """
			fun connect(str host, i32 port) -> str {
				host + ":" + port.to_str()
			}

			fun mixed() -> str {
				var port = 5432
				connect("db", port:)
			}
			""";

		Assert.Equal(KValue.Str("db:5432"), StdPipeline.Run(source, "mixed"));
	}

	[Fact]
	public void Named_argument_shorthand_works_in_constructors()
	{
		const string source = """
			type point {
				i32 x
				i32 y

				ctor(i32 x, i32 y) {
					$x = x
					$y = y
				}
			}

			fun build() -> i32 {
				var x = 3
				var y = 4
				var p = point(x:, y:)
				p.x + p.y
			}
			""";

		Assert.Equal(KValue.I32(7), StdPipeline.Run(source, "build"));
	}

	[Fact]
	public void Unresolved_shorthand_points_at_the_shorthand()
	{
		const string source = """
			fun connect(str host) -> str { host }

			fun broken() -> str {
				connect(host:)
			}
			""";

		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		var diagnostic = Assert.Single(diagnostics, item => item.Code == "KRN2103");
		Assert.Equal(source.IndexOf("host:", StringComparison.Ordinal), diagnostic.Span.Start);
		Assert.Equal("host:".Length, diagnostic.Span.Length);
	}

	[Fact]
	public void Named_tuple_literal_exposes_named_members()
	{
		const string source = """
			fun span() -> i32 {
				var bounds = (lo = 1, hi = 10)
				bounds.hi - bounds.lo
			}
			""";

		Assert.Equal(KValue.I32(9), StdPipeline.Run(source, "span"));
	}

	[Fact]
	public void Named_tuple_literal_matches_declared_type_names()
	{
		const string source = """
			fun point_sum() -> i32 {
				(i32 x, i32 y) p = (x = 3, y = 4)
				p.x + p.y
			}
			""";

		Assert.Equal(KValue.I32(7), StdPipeline.Run(source, "point_sum"));
	}

	[Fact]
	public void Named_tuple_literal_rejects_a_different_name()
	{
		const string source = """
			fun point() -> i32 {
				(i32 x, i32 y) p = (left = 3, y = 4)
				p.x + p.y
			}
			""";

		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Contains(diagnostics, item => item.Code == "KRN2102");
	}

	[Fact]
	public void Duplicate_named_tuple_elements_are_rejected()
	{
		const string source = """
			fun duplicate() -> i32 {
				var pair = (x = 1, x = 2)
				pair.x
			}
			""";

		Assert.Null(StdPipeline.CompileOrNull(source, out var diagnostics));
		Assert.Contains(diagnostics, item => item.Code == "KRN2101");
	}

	[Fact]
	public void Single_named_tuple_element_needs_a_comma()
	{
		const string ok = """
			fun single() -> i32 {
				var one = (x = 7,)
				one.x
			}
			""";
		Assert.Equal(KValue.I32(7), StdPipeline.Run(ok, "single"));

		const string bad = """
			fun single() -> i32 {
				var one = (x = 7)
				one.x
			}
			""";
		Assert.Null(StdPipeline.CompileOrNull(bad, out var diagnostics));
		Assert.Contains(diagnostics, item => item.Code == "PAR021");
	}

	[Fact]
	public void Named_tuple_literals_nest()
	{
		const string source = """
			fun nested() -> i32 {
				var outer = (a = 1, inner = (b = 2, c = 3))
				outer.a + outer.inner.c
			}
			""";

		Assert.Equal(KValue.I32(4), StdPipeline.Run(source, "nested"));
	}

	[Fact]
	public void Named_tuple_literal_converts_to_parameter_types()
	{
		const string source = """
			fun width((i32 lo, i32 hi) r) -> i32 {
				r.hi - r.lo
			}

			fun total((i32, i32) r) -> i32 {
				(i32 a, i32 b) = r
				a + b
			}

			fun named_parameter() -> i32 {
				width((lo = 1, hi = 5))
			}

			fun unnamed_parameter() -> i32 {
				total((lo = 1, hi = 5))
			}
			""";

		Assert.Equal(KValue.I32(4), StdPipeline.Run(source, "named_parameter"));
		Assert.Equal(KValue.I32(6), StdPipeline.Run(source, "unnamed_parameter"));
	}

	[Fact]
	public void Named_tuple_literal_destructures()
	{
		const string source = """
			fun destructure() -> i32 {
				(i32 a, i32 b) = (lo = 1, hi = 2)
				a + b
			}
			""";

		Assert.Equal(KValue.I32(3), StdPipeline.Run(source, "destructure"));
	}
}
