using System.Text;
using Kern.Cli;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>CLI <c>kernc test</c>: запуск <c>#[test]</c>-функций файла и проекта.</summary>
[Collection("timing")]
public sealed class TestCommandTests : IDisposable
{
	private readonly List<string> _roots = [];

	[Fact]
	public void Test_command_runs_marked_functions()
	{
		string root = Create(
			("src/main.kern", """
				fun add(i32 a, i32 b) -> i32 a + b

				#[test]
				fun adds() { assert_eq(4, add(2, 2)) }

				fun main { }
				"""));

		var (code, stdout, stderr) = Run("test", root);

		Assert.Equal(0, code);
		Assert.Equal(string.Empty, stderr);
		Assert.Contains("тест adds: ок", stdout, StringComparison.Ordinal);
		Assert.Contains("тестов: 1, успешно: 1, ошибок: 0", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Test_command_runs_parameterized_cases()
	{
		string root = Create(
			("src/main.kern", """
				#[test]
				#[test_case(1, 2, 3)]
				#[test_case(4, 5, 9)]
				#[test_case(10, 20, 30)]
				#[test_case(-3, 4, 1)]
				fun adds(i32 a, i32 b, i32 expected) {
					assert_eq(a + b, expected)
				}

				#[test]
				#[test_case("abc", 3)]
				fun string_len(str text, i32 expected) {
					assert_eq(text.len, expected)
				}

				fun main { }
				"""));

		var (code, stdout, stderr) = Run("test", root);

		Assert.Equal(0, code);
		Assert.Equal(string.Empty, stderr);
		Assert.Contains("тест adds[test_case 1]: ок", stdout, StringComparison.Ordinal);
		Assert.Contains("тест adds[test_case 2]: ок", stdout, StringComparison.Ordinal);
		Assert.Contains("тест adds[test_case 3]: ок", stdout, StringComparison.Ordinal);
		Assert.Contains("тест adds[test_case 4]: ок", stdout, StringComparison.Ordinal);
		Assert.Contains("тест string_len[test_case 1]: ок", stdout, StringComparison.Ordinal);
		Assert.Contains("тестов: 5, успешно: 5, ошибок: 0", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Test_command_reports_missing_or_invalid_case_data()
	{
		string root = Create(
			("src/main.kern", """
				#[test]
				#[test_case("not an int")]
				fun wrong_type(i32 value) {
					assert_eq(value, 1)
				}

				#[test]
				#[test_case(1, 2)]
				fun wrong_arity(i32 value) {
					assert_eq(value, 1)
				}

				fun main { }
				"""));

		var (code, stdout, _) = Run("test", root);

		Assert.Equal(1, code);
		Assert.Contains("не подходит для параметра типа 'i32'", stdout, StringComparison.Ordinal);
		Assert.Contains("#[test_case]: передано значений — 2", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Test_cases_use_fresh_receivers_and_continue_after_overflow()
	{
		string root = Create(("src/main.kern", """
			type suite {
				i32 value = 0
				#[test]
				#[test_case(256)]
				#[test_case(1)]
				#[test_case(2)]
				fun verify(u8 number) {
					assert_eq(0, value)
					value = 1
				}
			}
			fun main { }
			"""));
		var (code, stdout, _) = Run("test", root);
		Assert.Equal(1, code);
		Assert.Contains("вне диапазона", stdout);
		Assert.Contains("тестов: 3, успешно: 2, ошибок: 1", stdout);
	}

	[Fact]
	public void Test_command_reports_a_failing_test()
	{
		string root = Create(
			("src/main.kern", """
				#[test]
				fun fails() { assert_eq(5, 4) }

				fun main { }
				"""));

		var (code, stdout, _) = Run("test", root);

		Assert.Equal(1, code);
		Assert.Contains("тест fails: ошибка:", stdout, StringComparison.Ordinal);
		Assert.Contains("ошибок: 1", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Test_command_runs_a_test_method_with_implicit_receiver()
	{
		string root = Create(
			("src/main.kern", """
				type counter {
					i32 value
					ctor() { value = 7 }

					#[test]
					fun keeps_receiver() { assert_eq(7, value) }
				}

				fun main { }
				"""));

		var (code, stdout, stderr) = Run("test", root);

		Assert.Equal(0, code);
		Assert.Equal(string.Empty, stderr);
		Assert.Contains("тест counter.keeps_receiver: ок", stdout, StringComparison.Ordinal);
		Assert.Contains("тестов: 1, успешно: 1, ошибок: 0", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Test_command_runs_a_single_file()
	{
		string root = Create(
			("check.kern", """
				#[test]
				fun ok() { assert_eq(2, 1 + 1) }
				"""));

		var (code, stdout, stderr) = Run("test", Path.Combine(root, "check.kern"));

		Assert.Equal(0, code);
		Assert.Equal(string.Empty, stderr);
		Assert.Contains("тест ok: ок", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Test_command_runs_generic_cases_with_concrete_types()
	{
		string root = Create(("sample.kern", """
			#[test(i32)]
			#[test(list<str>)]
			fun concrete<T>() { assert_ne(typeof<T>(), typeof<object>()) }

			type suite<A> {
				#[test(str, i32)]
				#fun static_verify<B>() { assert_eq(typeof<B>(), typeof<i32>()) }

				#[test(str, i32)]
				fun verify<B>() {
					assert_eq(typeof<A>(), typeof<str>())
					assert_eq(typeof<B>(), typeof<i32>())
				}
			}
			"""));
		var (code, stdout, stderr) = Run("test", Path.Combine(root, "sample.kern"));
		Assert.True(code == 0, stdout + stderr);
		Assert.Contains("тестов: 4, успешно: 4", stdout, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("#[test]")]
	[InlineData("#[test(i32, str)]")]
	[InlineData("#[test(unknown_type)]")]
	public void Test_command_reports_invalid_type_arguments(string attribute)
	{
		string root = Create(("sample.kern", attribute + "\nfun check<T>() { }"));
		var (code, _, stderr) = Run("test", Path.Combine(root, "sample.kern"));
		Assert.Equal(1, code);
		Assert.Contains("KRN", stderr, StringComparison.Ordinal);
	}

	private string Create(params (string Path, string Text)[] files)
	{
		string root = Path.Combine(Path.GetTempPath(), "kern-test-command", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(root);
		_roots.Add(root);
		foreach (var (path, text) in files)
		{
			string full = Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(full)!);
			File.WriteAllText(full, text, new UTF8Encoding(false));
		}

		return root;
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
		{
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
}
