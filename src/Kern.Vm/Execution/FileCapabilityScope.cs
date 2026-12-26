using Kern.Bytecode;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

internal static class FileCapabilityScope
{
	public static void Check(FunctionDef native, FunctionDef? caller, KValue[] arguments, string root,
		IReadOnlyList<AttributeUse> requirements)
	{
		if (caller is null || requirements.Count == 0)
			return;

		var declarations = caller.Attributes.Where(attribute => attribute.Name == "needs").ToArray();
		if (declarations.Length == 0)
			return;

		bool copy = native.Name == "copy";
		bool move = native.Name == "move";
		foreach (AttributeUse requirement in requirements)
		{
			if (requirement.Name != "kern.capability" || requirement.Args.Count == 0)
				continue;

			string capability = requirement.Args[0].AsStr;
			if (capability is not ("fs.read" or "fs.write"))
				continue;
			if (requirement.Args.Count > 1)
			{
				for (int i = 1; i < requirement.Args.Count; i++)
				{
					var position = requirement.Args[i];
					if (position.Kind != KConstKind.I64 || (ulong)position.AsI64 >= (ulong)arguments.Length ||
						arguments[(int)position.AsI64].Kind != ValueKind.Str)
						throw new KernPanic($"неверный аргумент пути для {capability} в '{native.Name}'");
					int index = (int)position.AsI64;
					if (capability == "fs.write" && native.NativeKey?.StartsWith("compress|gzip_file|", StringComparison.Ordinal) == true && arguments.Length == 1)
						CheckPath(declarations, "write", caller, [KValue.Str(arguments[index].AsStr + ".gz")], 0, root);
					else
						CheckPath(declarations, capability[3..], caller, arguments, index, root);
				}
				continue;
			}

			// Старые модули .kbc хранят только название разрешения для file.*.
			if (native.NativeKey?.StartsWith("file|", StringComparison.Ordinal) != true)
				continue;
			switch (capability)
			{
				case "fs.read":
					CheckPath(declarations, "read", caller, arguments, 0, root);
					break;
				case "fs.write":
					if (move)
						CheckPath(declarations, "write", caller, arguments, 0, root);
					CheckPath(declarations, "write", caller, arguments, copy || move ? 1 : 0, root);
					break;
			}
		}
	}

	private static void CheckPath(
		IEnumerable<AttributeUse> declarations, string operation, FunctionDef caller,
		KValue[] arguments, int index, string root)
	{
		var scopes = new List<string>();
		foreach (AttributeUse declaration in declarations)
		{
			var tokens = declaration.Args;
			for (int i = 0; i + 2 < tokens.Count; i++)
			{
				if (!Is(tokens[i], "fs") || !Is(tokens[i + 1], ".") || !Is(tokens[i + 2], operation))
					continue;
				i += 2;
				if (i + 3 >= tokens.Count || !Is(tokens[i + 1], "("))
					return; // Объявление без пути разрешает любой путь для этой операции.
				scopes.Add(tokens[i + 2].AsStr);
				i += 3;
			}
		}
		if (scopes.Count == 0)
			throw new KernPanic($"функция '{caller.Name}' не объявила fs.{operation} в #[needs]");

		string path = arguments[index].AsStr;
		try
		{
			string fullPath = Path.GetFullPath(path, root);
			string realPath = Resolve(fullPath);
			foreach (string scope in scopes)
			{
				string directory = Path.GetFullPath(scope == "*" ? "." : scope, root);
				if (Contains(directory, fullPath) && Contains(Resolve(directory), realPath))
				{
					arguments[index] = KValue.Str(fullPath);
					return;
				}
			}
		}
		catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
		{
			throw new KernPanic($"не удалось проверить путь '{path}' для fs.{operation} в функции '{caller.Name}'");
		}
		throw new KernPanic($"путь '{path}' выходит за пределы fs.{operation} функции '{caller.Name}'");
	}

	private static bool Is(KConst token, string text) =>
		token.Kind == KConstKind.Str && token.AsStr == text;

	private static bool Contains(string directory, string path)
	{
		directory = Path.TrimEndingDirectorySeparator(directory);
		string prefix = Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar;
		// Сравнение с учётом регистра также защищает каталоги Windows с включённой чувствительностью к регистру.
		return string.Equals(directory, Path.TrimEndingDirectorySeparator(path), StringComparison.Ordinal) ||
			path.StartsWith(prefix, StringComparison.Ordinal);
	}

	private static string Resolve(string fullPath, int depth = 0)
	{
		if (depth >= 40)
			throw new IOException("слишком длинная цепочка символических ссылок");

		string current = Path.GetPathRoot(fullPath)!;
		foreach (string part in fullPath[current.Length..].Split(
			Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
		{
			current = Path.Combine(current, part);
			var entry = new FileInfo(current);
			if (entry.LinkTarget is { } target)
				current = Resolve(Path.GetFullPath(target, Path.GetDirectoryName(current)!), depth + 1);
		}
		return current;
	}
}
