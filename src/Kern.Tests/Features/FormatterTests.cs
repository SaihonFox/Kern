using Kern.Compiler.Formatting;
using Kern.Compiler.Syntax;
using Kern.Cli.Commands;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>M11: <c>kernc fmt</c> — табы/CRLF, хвостовые пробелы, идемпотентность и сохранение токенов.</summary>
public sealed class FormatterTests
{
	[Fact]
	public void Format_normalizes_tabs_line_endings_and_trailing_spaces()
	{
		const string source = "fun main {   \n    println(\"ok\")   \n\n\n}\n";
		string formatted = SourceFormatter.Format(source);

		Assert.Contains("\tprintln(\"ok\")\r\n", formatted);
		Assert.DoesNotContain("\n\n\n", formatted);
		Assert.DoesNotContain("   \r\n", formatted);
		Assert.EndsWith("}\r\n", formatted);
		Assert.Equal(formatted, SourceFormatter.Format(formatted));
	}

	[Fact]
	public void Format_preserves_tokens_and_parses_cleanly()
	{
		const string source = "fun f(i32 n) -> i32 {\n    if n > 0 {\n        n * 2\n    } else {\n        0\n    }\n}\n";
		string formatted = SourceFormatter.Format(source);

		Assert.Empty(Parser.Parse(formatted).Diagnostics);
		Assert.Equal("fun f(i32 n) -> i32 {", formatted.Split("\r\n")[0]);
		Assert.DoesNotContain("    ", formatted);
	}

	[Fact]
	public void Format_preserves_multiline_strings_comments_and_raw_macro_arguments()
	{
		const string source = "fun text() -> str {\n/* комментарий  \n  строка   \n*/\nvar text = \"\"\"\nстрока   \n\"\"\"\nidentity!(\n  text  \n)\n}\n";
		string formatted = SourceFormatter.Format(source);
		Assert.StartsWith("fun text() -> str {\r\n\t/* комментарий  \n  строка   \n*/\r\n", formatted);
		Assert.Contains("\tvar text = \"\"\"\nстрока   \n\"\"\"\r\n", formatted);
		Assert.Contains("\tidentity!(\n  text  \n)\r\n", formatted);
		Assert.Equal(formatted, SourceFormatter.Format(formatted));
	}

	[Fact]
	public void Format_recalculates_nested_blocks_continuations_and_lists()
	{
		const string source = "   fun f() -> i32 {\nvar xs = [\n1,\n  2\n    ]\n   if true {\nxs\n.first()! +\n1\n}\nelse {\n 0\n   }\n     }";
		const string expected = "fun f() -> i32 {\r\n\tvar xs = [\r\n\t\t1,\r\n\t\t2\r\n\t]\r\n\tif true {\r\n\t\txs\r\n\t\t\t.first()! +\r\n\t\t\t\t1\r\n\t}\r\n\telse {\r\n\t\t0\r\n\t}\r\n}\r\n";
		Assert.Equal(expected, SourceFormatter.Format(source));
		Assert.Empty(Parser.Parse(expected).Diagnostics);
	}

	[Fact]
	public void Stdout_prints_an_already_formatted_file()
	{
		string path = Path.Combine(Path.GetTempPath(), $"kern-fmt-{Guid.NewGuid():N}.kern");
		const string source = "fun f() -> i32 1\r\n";
		File.WriteAllText(path, source);
		try
		{
			using var output = new StringWriter();
			using var error = new StringWriter();
			Assert.Equal(0, FmtCommand.Run([path, "--stdout"], output, error));
			Assert.Equal(source, output.ToString());
			Assert.Empty(error.ToString());
		}
		finally
		{
			File.Delete(path);
		}
	}

	[Fact]
	public void Format_is_idempotent_for_every_example()
	{
		string root = Path.Combine(RepositoryRoot(), "examples");
		foreach (string path in Directory.EnumerateFiles(root, "*.kern", SearchOption.AllDirectories))
		{
			string source = File.ReadAllText(path);
			string once = SourceFormatter.Format(source);
			string twice = SourceFormatter.Format(once);
			Assert.True(twice == once, $"{path}: форматирование не идемпотентно");
			Assert.True(
				Parser.Parse(once).Diagnostics.All(diagnostic => !diagnostic.IsError),
				$"{path}: после форматирования остались синтаксические ошибки");
		}
	}

	private static string RepositoryRoot()
	{
		string? current = AppContext.BaseDirectory;
		while (current is not null)
		{
			if (File.Exists(Path.Combine(current, "Kern.slnx")))
				return current;
			current = Path.GetDirectoryName(current);
		}

		throw new InvalidOperationException("не найден корень репозитория (Kern.slnx)");
	}
}
