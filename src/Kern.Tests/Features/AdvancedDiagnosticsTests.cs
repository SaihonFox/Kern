using System.Text;
using Kern.Cli;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Продвинутая диагностика (spec §7/§11): связанные места («объявлено здесь»),
/// <c>#[allow(CODE)]</c> на объявлении и флаг <c>--deny-warnings</c>.
/// </summary>
public sealed partial class AdvancedDiagnosticsTests : IDisposable
{
	private readonly List<string> _roots = [];

	[Fact]
	public void Duplicate_function_reports_the_first_declaration()
	{
		var (code, _, error) = Run("check", File("fun f() -> i32 1\nfun f() -> i32 2\n"));

		Assert.Equal(1, code);
		Assert.Contains("KRN1400", error, StringComparison.Ordinal);
		Assert.Contains("примечание: первое объявление здесь", error, StringComparison.Ordinal);
	}

	[Fact]
	public void Allow_suppresses_a_warning_inside_the_declaration()
	{
		const string source = """
			#[must_use] fun f() -> i32 1

			#[allow(KRN2305)]
			fun g() {
				f()
			}

			fun main() { g() }
			""";

		var (code, _, error) = Run("check", File(source));

		Assert.Equal(0, code);
		Assert.DoesNotContain("KRN2305", error, StringComparison.Ordinal);
	}

	[Fact]
	public void Deny_warnings_turns_a_warning_into_a_failure()
	{
		const string source = """
			#[must_use] fun f() -> i32 1
			fun main() { f() }
			""";
		string path = File(source);

		var (allowed, _, allowedError) = Run("check", path);
		Assert.Equal(0, allowed);
		Assert.Contains("KRN2305", allowedError, StringComparison.Ordinal);

		var (denied, _, deniedError) = Run("check", "--deny-warnings", path);
		Assert.Equal(1, denied);
		Assert.Contains("warnings_as_errors", deniedError, StringComparison.Ordinal);
	}

	[Fact]
	public void Lint_is_opt_in_and_respects_warning_policy()
	{
		string path = File("""
			fun main {
				var name = "Alex"
				var xs = [1, 2]
				var age = 18
				if age < 18 && age >= 18 {}
				println("${name}")
				loop var item in xs {
					xs.add(item)
				}
				println(age == 10 || age != 10)
				loop var x in xs {}
			}
			""");
		var (code, output, error) = Run("lint", path);
		Assert.Equal(0, code);
		Assert.Empty(output);
		Assert.Equal(2, error.Split("KRN2601").Length - 1);
		Assert.Equal(1, error.Split("KRN2602").Length - 1);
		Assert.Equal(1, error.Split("KRN2603").Length - 1);
		Assert.Equal(2, error.Split("KRN2604").Length - 1);
		Assert.Contains("всегда истинно", error);
		Assert.Contains("всегда ложно", error);
		Assert.DoesNotContain("KRN26", Run("check", path).Stderr);
		Assert.Equal(1, Run("lint", "--deny-warnings", path).Code);
		Assert.Contains("KRN2603", Run("lint", Path.GetDirectoryName(path)!).Stderr);
	}

	[Fact]
	public void Lint_skips_comments_other_lists_raw_strings_and_possible_conditions()
	{
		string path = File("""
			fun main {
				var age = 18
				var xs = [1, 2]
				var ys = [3]
				if age < 18 || age > 18 { // намеренно
				}
				if age >= 18 && age <= 18 { println(age) }
				loop var item in xs { ys.add(item) }
				println(r"${age}")
				println(f"${age}")
				println("${missing}")
			}
			""");
		var (code, _, error) = Run("lint", path);
		Assert.Equal(0, code);
		Assert.DoesNotContain("KRN26", error);
	}

	[Fact]
	public void Lint_respects_allow_and_reports_compilation_errors()
	{
		var suppressed = Run("lint", "--deny-warnings", File("#[allow(KRN2601)]\nfun main { if true {} }"));
		Assert.Equal(0, suppressed.Code);
		Assert.DoesNotContain("KRN2601", suppressed.Stderr);
		Assert.Equal(1, Run("lint", File("fun main { println(missing) }")).Code);
	}

	[Fact]
	public void Lint_Values_and_aliases()
	{
		string path = File("""
			use kern.threading[thread]
			fun resize(i32 width, i32 height) { println(width) }
			fun classify(u8 n) -> str match n {
				0..128 => "a"
				128..=255 => "b"
			}
			fun items(list<i32> xs) -> str match xs {
				[] => "empty"
				[_, ..] => "items"
			}
			fun main {
				var width = 3
				var height = 4
				resize(height, width)
				var numbers = [1,2]
				println(numbers[3])
				var name = 1
				var nаme = 2
				var x = 1
				x = 2
				println(x == x)
				var dict1 = [2 + 2: 1, 4: 2]
				var z = x ** 2
				var y = x ** 2
				var alias = numbers
				loop var item in numbers { alias.add(item) }
				str? text = nil
				println(text!)
				var worker1 = thread.spawn(fun -> i32 {
					numbers.add(3)
					1
				})
			}
			""");
		var (code, _, error) = Run("lint", path);
		Assert.True(code == 0, error);
		Assert.DoesNotContain("KRN2110", error);
		Assert.Contains("KRN2602", error);
		Assert.Contains("KRN2605", error);
		Assert.Contains("KRN2606", error);
		Assert.Contains("KRN2607", error);
		Assert.Contains("KRN2608", error);
		Assert.Contains("KRN2609", error);
		Assert.Contains("KRN2610", error);
		Assert.Contains("KRN2611", error);
		Assert.Contains("KRN2612", error);
		Assert.Contains("KRN2613", error);
	}

	[Fact]
	public void Lint_Flow_and_match()
	{
		string path = File("""
			fun test(str? x) {
				if x != nil { ret }
				println(x!)
			}
			fun classify(u8 n) -> str match n {
				0..128 => "a"
				120..=255 => "b"
			}
			fun both(bool x, bool y) -> i32 match (x, y) {
				(true, true) => 1
				(true, false) => 2
				(false, true) => 3
				(false, false) => 4
			}
			fun main {
				var n = 1
				println("${n + 1}")
				println(n > 5 && n < 100 && n == 4)
			}
			""");
		var (code, _, error) = Run("lint", path);
		Assert.True(code == 0, error);
		Assert.DoesNotContain("KRN2110", error);
		Assert.Contains("KRN2603", error);
		Assert.Contains("KRN2604", error);
		Assert.Contains("KRN2612", error);
		Assert.Contains("KRN2614", error);
	}

	[Fact]
	public void Lint_Safety()
	{
		string path = File("""
			use kern.io[streamwriter]
			use kern.threading[mutex, thread]
			fun bad(i32 n) -> i32 bad(n)
			fun main {
				var x = 2147483647 + 1
				var y = (5 / 2):>f64
				var items = [1,2]
				var copy = items[0..1][..]
				loop var item in items { println(items.reverse()) }
				var sw = streamwriter("demo.txt")
				sw.close()
				sw.write("bad")
				var gate = mutex()
				var worker1 = thread.spawn(fun -> i32 1)
				use var lock1 = gate.guard()
				var result = worker1.join()
				var unclosed = streamwriter("demo.txt")
				unclosed.write("x")
			}
			""");
		var (code, _, error) = Run("lint", path);
		Assert.True(code == 0, error);
		Assert.DoesNotContain("KRN2110", error);
		Assert.Contains("KRN2615", error);
		Assert.Contains("KRN2616", error);
		Assert.Contains("KRN2617", error);
		Assert.Contains("KRN2618", error);
		Assert.Contains("KRN2619", error);
		Assert.Contains("KRN2620", error);
		Assert.Contains("KRN2621", error);
		Assert.Contains("KRN2622", error);
	}

	[Fact]
	public void Lint_Negative_cases()
	{
		string path = File("""
			fun resize(i32 width, i32 height) { println(width) }
			fun show(str? s) {
				if s == nil { ret }
				println(s!)
			}
			fun main {
				var width = 4
				var height = 3
				resize(width: height, height: width)
				var xs = [1,2]
				xs.add(3)
				println(xs[2])
				var v = 1.0
				println(v == v)
				println(width >= 1 && width < 18)
			}
			""");
		var (code, _, error) = Run("lint", path);
		Assert.True(code == 0, error);
		Assert.DoesNotContain("KRN2110", error);
		Assert.DoesNotContain("KRN26", error);
	}

	[Theory]
	[InlineData("fun gap(u8 n) -> i32 match n { 0..127 => 1; 128..=255 => 2 }")]
	[InlineData("fun guarded(u8 n, bool ready) -> i32 match n { 0..128 if ready => 1; 128..=255 => 2 }")]
	[InlineData("fun restricted(list<i32> xs) -> i32 match xs { [] => 1; [0, ..] => 2 }")]
	[InlineData("fun missing(bool a, bool b) -> i32 match (a, b) { (true, _) => 1; (false, true) => 2 }")]
	public void Lint_does_not_hide_uncovered_cases(string source)
	{
		var (code, _, error) = Run("lint", File(source + "\nfun main { println(0) }"));
		Assert.True(code == 0, error);
		Assert.Contains("KRN2110", error);
	}

	[Theory]
	[InlineData("var d = [2 ** 3: 1, 16 / 2: 3]")]
	[InlineData("var d = [10 % 3: 1, 1: 2]")]
	[InlineData("var host = 2; dict<str, i32> d = [host, \"host\": 3]")]
	[InlineData("var d = [\"a\" + \"b\": 1, \"ab\": 2]")]
	public void Duplicate_keys_point_to_previous_entry(string body)
	{
		var (code, _, error) = Run("lint", File("fun main { " + body + " }"));
		Assert.True(code == 0, error);
		Assert.Contains("KRN2605", error);
		Assert.Contains("предыдущая запись здесь", error);
	}

	[Theory]
	[InlineData("x / 2")]
	[InlineData("x % 3")]
	[InlineData("(x + 1) ** 2")]
	[InlineData("text + text")]
	[InlineData("text[0..2]")]
	public void Repeated_calculations_use_the_same_operands(string expression)
	{
		var (code, _, error) = Run("lint", File($"fun test(i32 x, str text) {{ var a = {expression}; var b = {expression} }}"));
		Assert.True(code == 0, error);
		Assert.Contains("KRN2611", error);
		Assert.Contains("первое вычисление здесь", error);
	}

	[Fact]
	public void Lint_skips_conditional_keys_and_effectful_or_changed_operands()
	{
		var (code, _, error) = Run("lint", File("""
			fun get_value() -> i32 3
			fun check(bool ok) {
				var d = [1: 2 if ok, 1: 3 if !ok]
				var x = 3
				var a = x / 2
				x = 5
				var b = x / 2
				var c = get_value() ** 2
				var e = get_value() ** 2
				var f = ok && x / 2 > 0
				var g = ok && x / 2 > 0
			}
			"""));
		Assert.True(code == 0, error);
		Assert.DoesNotContain("KRN2605", error);
		Assert.DoesNotContain("KRN2611", error);
	}

	[Theory]
	[InlineData("nаme", "0430")]
	[InlineData("nαme", "03B1")]
	[InlineData("nａme", "FF41")]
	public void Confusable_local_and_parameter_show_the_exact_code_point(string name, string point)
	{
		var (code, _, error) = Run("lint", File($"fun test(i32 name) {{ if name > 0 {{ var {name} = 2 }} }}"));
		Assert.True(code == 0, error);
		Assert.Contains("KRN2610", error);
		Assert.Contains($"U+{point} вместо U+0061", error);
	}

	[Fact]
	public void Iteration_tracks_aliases_through_nested_blocks_and_helper_calls()
	{
		var (code, _, error) = Run("lint", File("""
			fun append(list<i32> xs) { xs.add(1) }
			fun forward(list<i32> xs) { var copy = xs; append(copy) }
			fun main {
				var numbers = [1, 2]
				var other = [3]
				var alias = numbers
				loop var item in alias {
					var inner = numbers
					if item > 1 { forward(inner) }
					append(other)
				}
				append(numbers)
			}
			"""));
		Assert.True(code == 0, error);
		Assert.Equal(1, error.Split("KRN2602").Length - 1);
		Assert.Contains("'forward'", error);
	}

	private string File(string source)
	{
		string root = Path.Combine(Path.GetTempPath(), "kern-diag", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(root);
		_roots.Add(root);
		string path = Path.Combine(root, "main.kern");
		System.IO.File.WriteAllText(path, source, new UTF8Encoding(false));
		return path;
	}

	private static (int Code, string Stdout, string Stderr) Run(params string[] args)
	{
		var stdout = new StringWriter();
		var stderr = new StringWriter();
		int code = KernCli.Run(args, stdout, stderr);
		return (code, stdout.ToString(), stderr.ToString());
	}

	public void Dispose()
	{
		foreach (string root in _roots)
			try
			{
				if (Directory.Exists(root))
					Directory.Delete(root, recursive: true);
			}
			catch (IOException)
			{
			}
	}
}
