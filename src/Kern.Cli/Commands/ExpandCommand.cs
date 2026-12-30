using Kern.Cli.Build;
using Kern.Cli.Infrastructure;

namespace Kern.Cli.Commands;

internal static class ExpandCommand
{
	public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
	{
		if (!SourceArguments.TryParse(args, "expand", false, false, stderr,
			out string path, out SourceKind kind, out _, out _, out CliOptions options))
			return 2;
		if (kind == SourceKind.Bytecode)
			return DisCommand.Run([path], stdout, stderr);

		if (kind == SourceKind.Project && File.Exists(Path.Combine(path, BuildSession.ScriptName)))
		{
			try
			{
				string root = Path.GetFullPath(path);
				int code = PrebuildRunner.Run(root, stderr);
				if (code != 0)
					return code;
				BuildSession session = BuildSession.Open(root);
				session.ProfileName = options.Profile;
				session.OptimizeOverride = options.Optimize;
				foreach (BuildTargetResult result in BuildTargetCompiler.BuildAllCheck(session))
				{
					if (!Print(result.Compile, stdout, stderr, result.Target.Name))
						return 1;
				}
				return 0;
			}
			catch (BuildException exception)
			{
				stderr.WriteLine($"ошибка: {exception.Message}");
				return 1;
			}
		}

		CompileResult compiled = SourceCompiler.Compile(path, kind, options.Apply(CompileOptions.Default));
		return Print(compiled, stdout, stderr) ? 0 : 1;
	}

	private static bool Print(CompileResult result, TextWriter stdout, TextWriter stderr, string? target = null)
	{
		SourceCompiler.Report(result, stderr);
		if (!result.Success)
			return false;
		var files = result.ExpandedFiles ?? [];
		foreach (var (path, text) in files)
		{
			if (target is not null || files.Count > 1)
				stdout.WriteLine(target is null ? $"// {path}" : $"// {target}: {path}");
			stdout.WriteLine(text);
		}
		return true;
	}
}
