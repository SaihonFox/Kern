using Kern.Cli.Infrastructure;

namespace Kern.Cli.Build;

/// <summary>
/// <c>kernc dist</c> и задача <c>&lt;цель&gt;:dist</c>: собрать готовый к переносу каталог
/// <c>dist/&lt;имя&gt;/</c>. По умолчанию байткод встроен. С <c>--full</c> без
/// <c>--native</c> сохраняется развёрнутый каталог с отдельным program.kbc.
/// </summary>
internal static class DistCompiler
{
	public static string Build(BuildSession session, TargetModel? target, CliOptions options, TextWriter stderr)
	{
		ArgumentNullException.ThrowIfNull(session);
		TargetModel selected = target ?? session.Workspace.DefaultAppTarget()
			?? throw new BuildException("в build.kern нет app-цели для dist");
		if (selected.IsLibrary)
			throw new BuildException($"цель '{selected.Name}' — библиотека; dist требует app-цель");

		string directory = Path.Combine(session.Root, "dist", selected.Name);
		if (options.Native)
			return NativeCompiler.BuildProjectInto(session, selected, directory, options, stderr);
		return options.Full
			? ExeCompiler.BuildInto(session, selected, directory)
			: ExeCompiler.Build(session, selected, options, stderr, directory);
	}
}
