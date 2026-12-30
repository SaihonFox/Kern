using Kern.Cli.Build;
using Kern.Cli.Infrastructure;

namespace Kern.Cli.Commands;

/// <summary>Упаковать проект или готовый байткод в исполняемый файл.</summary>
internal static class ExeCommand
{
	public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
	{
		if (!SourceArguments.TryParse(
			args, "exe", allowOutput: false, allowProgramArguments: false, stderr,
			out string path, out SourceKind kind, out _, out _, out CliOptions options))
			return 2;
		if (kind == SourceKind.File)
		{
			stderr.WriteLine("ошибка: kernc exe принимает папку проекта или файл .kbc");
			return 2;
		}

		try
		{
			if (kind == SourceKind.Bytecode)
			{
				string directory = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "dist");
				stdout.WriteLine(ProgramBundle.Write(path, directory, Path.GetFileNameWithoutExtension(path), options, stderr));
				return 0;
			}

			BuildSession session = BuildSession.Open(path);
			session.OptimizeOverride = options.Optimize;
			session.ProfileName = options.Profile;
			session.Verbose = options.Verbose;
			session.WarningsAsErrorsOverride = options.DenyWarnings ? true : null;
			stdout.WriteLine(ExeCompiler.Build(session, target: null, options, stderr));
			return 0;
		}
		catch (BuildException exception)
		{
			stderr.WriteLine($"ошибка: {exception.Message}");
			return 1;
		}
	}
}
