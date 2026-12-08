using System.Text;
using Kern.Cli.Repl;

namespace Kern.Cli.Commands;

/// <summary>
/// <c>kernc repl</c> (spec §16, раунд 6): построчный ввод, <c>:quit</c> — выход.
/// Каждая строка компилируется заново, объявления и присваивания повторяются.
/// </summary>
internal static class ReplCommand
{
	public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
	{
		if (args.Length > 0)
		{
			stderr.WriteLine("ошибка: kernc repl не принимает аргументов");
			return 2;
		}

		return RunSession(Console.In, stdout, stderr);
	}

	internal static int RunSession(TextReader input, TextWriter stdout, TextWriter stderr)
	{
		var session = new ReplSession();
		var pending = new StringBuilder();
		stdout.WriteLine("Kern REPL: вводите выражения или объявления. :help — справка");
		while (true)
		{
			stdout.Write(pending.Length == 0 ? "kern> " : "...> ");
			stdout.Flush();
			string? line = input.ReadLine();
			if (line is null)
				return pending.Length == 0 || session.Evaluate(pending.ToString(), stdout, stderr) ? 0 : 1;
			if (line.Trim() is ":quit" or ":q" or ":exit")
				return 0;
			if (line.Trim() is ":cancel")
			{
				pending.Clear();
				continue;
			}
			if (line.Trim() is ":help")
			{
				stdout.WriteLine("незавершённый ввод продолжается на следующей строке. :cancel — сбросить ввод, :quit — выход");
				continue;
			}

			if (pending.Length > 0)
				pending.Append('\n');
			pending.Append(line);
			string source = pending.ToString();
			if (ReplInput.NeedsMore(source))
				continue;

			_ = session.Evaluate(source, stdout, stderr);
			pending.Clear();
		}
	}
}
