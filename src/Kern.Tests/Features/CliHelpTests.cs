using Kern.Cli;
using Kern.Cli.Commands;
using Xunit;

namespace Kern.Tests.Features;

public sealed class CliHelpTests
{
	[Theory]
	[InlineData(80, true)]
	[InlineData(48, false)]
	public void Overview_fits_terminal_and_lists_each_command_once(int width, bool columns)
	{
		var lines = HelpText.General(width).ReplaceLineEndings("\n").Split('\n');
		Assert.All(lines, line => Assert.True(line.Length <= width, line));
		Assert.Equal(columns, lines.Any(line => line.Contains("Запуск и проверка") && line.Contains("Сборка и публикация")));
		string[] commands = ["new", "run", "check", "test", "repl", "build", "wasm", "dll", "exe", "dist",
			"tasks", "do", "clean", "fmt", "doc", "help", "debug", "expand", "dis", "explain-type", "lsp", "version"];
		foreach (string name in commands)
		{
			Assert.Single(lines, line => line.Contains($"  {name}   "));
			Assert.True(HelpText.TryGet(name, out string? details));
			Assert.Contains($"kernc {name}", details);
		}
	}

	[Theory]
	[InlineData("run", "--help")]
	[InlineData("build", "-h")]
	public void Command_help_matches_topic(string name, string flag)
	{
		var topic = new StringWriter();
		var direct = new StringWriter();
		Assert.Equal(0, KernCli.Run(["help", name], topic, TextWriter.Null));
		Assert.Equal(0, KernCli.Run([name, flag], direct, TextWriter.Null));
		Assert.Equal(topic.ToString(), direct.ToString());
		Assert.Contains("--deny-warnings", direct.ToString());
	}

	[Theory]
	[InlineData("run", "kernc run app.kbc", "без компиляции")]
	[InlineData("exe", "kernc exe app.kbc", "dist/libs/")]
	[InlineData("expand", "kernc expand main.kern", "kernc dis")]
	public void Overview_and_topics_document_bytecode_and_expansion(string command, string example, string detail)
	{
		Assert.Contains(example, HelpText.General(48));
		Assert.True(HelpText.TryGet(command, out string? help));
		Assert.Contains(example, help);
		Assert.Contains(detail, help);
	}

	[Fact]
	public void Unknown_topic_is_a_usage_error()
	{
		var error = new StringWriter();
		Assert.Equal(2, KernCli.Run(["help", "missing"], TextWriter.Null, error));
		Assert.Contains("missing", error.ToString());
	}
}
