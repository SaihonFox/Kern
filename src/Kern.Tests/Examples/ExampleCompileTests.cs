using Kern.Cli;
using Xunit;

namespace Kern.Tests.Examples;

/// <summary>
/// M12: каждый пример обязан проходить <c>kernc check</c>, включая примеры без
/// <c>expected.out</c> (сеть, тесты, внешние библиотеки).
/// Запуск примеров с эталоном проверяет <see cref="ExampleGoldenTests"/>.
/// </summary>
[Collection("timing")]
public sealed class ExampleCompileTests
{
	[Theory]
	[MemberData(nameof(Examples))]
	public void Example_checks(string example)
	{
		string directory = Path.Combine(RepositoryRoot(), "examples", example);
		var stdout = new StringWriter();
		var stderr = new StringWriter();

		int code = KernCli.Run(["check", directory], stdout, stderr);

		Assert.True(code == 0, stderr.ToString());
		Assert.Equal(string.Empty, stderr.ToString());
	}

	public static TheoryData<string> Examples()
	{
		var data = new TheoryData<string>();
		string root = Path.Combine(RepositoryRoot(), "examples");
		data.Add("31_kbc/mathx");
		foreach (string directory in Directory.EnumerateDirectories(root).OrderBy(path => path, StringComparer.Ordinal))
		{
			string name = Path.GetFileName(directory);
			// 19_gui требует `kern.ui` (второй этап, библиотеки ещё нет).
			if (name == "19_gui")
				continue;
			if (!File.Exists(Path.Combine(directory, "build.kern")) &&
				!File.Exists(Path.Combine(directory, "src", "main.kern")))
				continue;
			data.Add(name);
		}

		return data;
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
