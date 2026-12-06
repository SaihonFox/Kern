namespace Kern.Lsp.Analysis;

/// <summary>Находит ближайший проект для открытого файла внутри рабочей папки.</summary>
public static class ProjectFolders
{
	public static string Find(string root, string relativePath)
	{
		foreach (string directory in Ancestors(root, relativePath))
			if (File.Exists(Path.Combine(directory, "build.kern")) ||
				File.Exists(Path.Combine(directory, "main.kern")) || File.Exists(Path.Combine(directory, "src", "main.kern")))
				return directory;
		return root;
	}

	public static string? FindBuild(string root, string relativePath, Func<string, bool> hasOpenBuild) =>
		Ancestors(root, relativePath).FirstOrDefault(directory =>
		{
			string script = Path.Combine(directory, "build.kern");
			return hasOpenBuild(script) || File.Exists(script);
		});

	private static IEnumerable<string> Ancestors(string root, string relativePath)
	{
		string file = Path.GetFullPath(relativePath, root);
		for (var directory = Path.GetDirectoryName(file); directory is not null && IsBelow(root, directory);
			directory = Path.GetDirectoryName(directory))
			yield return directory;
	}

	private static bool IsBelow(string root, string directory)
	{
		string relative = Path.GetRelativePath(root, directory);
		return relative != ".." && !Path.IsPathRooted(relative) &&
			!relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
	}
}
