using Kern.Lib.Transpile.Core;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>Транспилятор Kern → C#/Kotlin (kern.transpile).</summary>
public sealed class TranspileTests
{
	private const string Source = """
		unit Point(f64 x, f64 y)
		fun area(Point a, Point b) -> f64 {
			var w = b.x - a.x
			var h = b.y - a.y
			w * h
		}
		fun divide(i32 a, i32 b) -> result<i32, str> {
			if b == 0 { Err("деление на ноль") } else { Ok(a / b) }
		}
		fun first_or<T>(list<T> items, T fallback) -> T {
			if items.len == 0 { fallback } else { items[0] }
		}
		fun main {
			println(area(Point(1.0, 2.0), Point(4.0, 6.0)))
		}
		""";

	[Fact]
	public void CSharp_target_emits_declarations_and_result()
	{
		TranspileResult result = new Transpiler("csharp").RunText("shapes", Source);
		string text = result.Files["Shapes.cs"];

		Assert.Contains("record struct Point", text);
		Assert.Contains("public static double Area(Point a, Point b)", text);
		Assert.Contains("KResult<int, string>", text);
		Assert.Contains("Console.WriteLine(Area(", text);
		Assert.Contains("KernRuntime", result.Files["KernRuntime.cs"]);
	}

	[Fact]
	public void Kotlin_target_emits_declarations_and_result()
	{
		TranspileResult result = new Transpiler("kotlin").RunText("shapes", Source);
		string text = result.Files["Shapes.kt"];

		Assert.Contains("data class Point(var x: Double, var y: Double)", text);
		Assert.Contains("fun area(", text);
		Assert.Contains("KResult<Int, String>", text);
		Assert.Contains("by kern.runtime.KernSlot<KResult<Int, String>>()", text);
		Assert.Contains("by kern.runtime.KernSlot<T>()", text);
		Assert.DoesNotContain("TODO()", text);
		Assert.Contains("println(area(", text);
		Assert.Contains("class KResult", result.Files["KernRuntime.kt"]);
	}

	[Fact]
	public void Kotlin_parenthesizes_negative_byte_and_short_receivers()
	{
		const string source = """
			fun main {
				i8 byte_value = -128i8
				i16 short_value = -32768i16
				i64 long_value = -9223372036854775808i64
				println(byte_value)
				println(short_value)
				println(long_value)
			}
			""";
		string text = new Transpiler("kotlin").RunText("signed", source).Files["Signed.kt"];
		Assert.Contains("(-128).toByte()", text);
		Assert.Contains("(-32768).toShort()", text);
		Assert.Contains("Long.MIN_VALUE", text);
	}

	[Theory]
	[InlineData("csharp", "Bindings.cs", "int n =", "object")]
	[InlineData("kotlin", "Bindings.kt", "var n: Int =", "Any")]
	public void Pattern_binding_is_assigned_before_the_guard_and_available_after_is(
		string target, string file, string declaration, string unionType)
	{
		const string source = """
			unit width(i32 value)
			unit height(i32 value)
			type dimension = [width, height]

			fun size(dimension d) -> i32 {
				match d {
					width(var n) | height(var n) if n > 4 => n
					_ => 0
				}
			}

			fun measure(bool enabled, dimension d) -> i32 {
				if enabled && d is width(var n) | height(var n) { n } else { 0 }
			}
			""";

		string text = new Transpiler(target).RunText("bindings", source).Files[file];
		string member = target == "csharp" ? ".Value" : ".value";
		string[] functions = text.Split(declaration, StringSplitOptions.None);
		Assert.Equal(3, functions.Length);
		Assert.Contains(unionType, functions[0]);
		Assert.DoesNotContain("KResult<", text);
		Assert.Matches($@"(?s)n = .*?\{member}.*?if \(n > .*?\)", functions[1]);
		Assert.Matches(@"(?s)= enabled.*?if \(t[0-9]+\)", functions[2]);
		Assert.Contains("n = ", functions[2]);
		Assert.DoesNotContain("перенесены без объявления", text);
	}

	[Fact]
	public void Script_mappings_override_calls()
	{
		string path = Path.Combine(Path.GetTempPath(), "kern-map-" + Guid.NewGuid().ToString("N") + ".kern");
		File.WriteAllText(path, """
			fun map_type(str target, str kern_type, list<str> args) -> str? { nil }
			fun map_call(str target, str owner, str name, str receiver, list<str> args) -> str? {
				if owner == "" && name == "println" {
					str joined = args.join(", ")
					ret f"Log.Info(${joined})"
				}
				nil
			}
			fun map_member(str target, str owner, str name, str receiver) -> str? { nil }
			""");
		try
		{
			var transpiler = new Transpiler("csharp");
			transpiler.AddScript(path);
			string text = transpiler.RunText("shapes", Source).Files["Shapes.cs"];
			Assert.Contains("Log.Info(Area(", text);
		}
		finally
		{
			File.Delete(path);
		}
	}
}
