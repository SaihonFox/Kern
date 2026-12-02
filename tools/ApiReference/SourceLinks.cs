using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

namespace Kern.Tools.ApiReference;

internal sealed class SourceLinks(string assemblyPath, string destination) : IDisposable
{
	private readonly MetadataReaderProvider? _symbols = Open(Path.ChangeExtension(assemblyPath, ".pdb"));
	private readonly string _root = Directory.GetCurrentDirectory();

	public string? ForMethod(MethodInfo? method)
	{
		if (_symbols is null || method is null)
			return null;

		var reader = _symbols.GetMetadataReader();
		int row = MetadataTokens.GetRowNumber(MetadataTokens.EntityHandle(method.MetadataToken));
		var info = reader.GetMethodDebugInformation(MetadataTokens.MethodDebugInformationHandle(row));
		foreach (var point in info.GetSequencePoints())
		{
			if (point.IsHidden)
				continue;
			var document = point.Document.IsNil ? info.Document : point.Document;
			if (document.IsNil)
				continue;

			string path = reader.GetString(reader.GetDocument(document).Name);
			if (!Path.IsPathFullyQualified(path) || !File.Exists(path) ||
				Path.GetRelativePath(_root, path).StartsWith("..", StringComparison.Ordinal))
				continue;

			string relative = Path.GetRelativePath(destination, path).Replace(Path.DirectorySeparatorChar, '/');
			string target = string.Join('/', relative.Split('/').Select(Uri.EscapeDataString));
			return $"[Реализация]({target}#L{point.StartLine})";
		}
		return null;
	}

	private static MetadataReaderProvider? Open(string path) => File.Exists(path)
		? MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(path))
		: null;

	public void Dispose() => _symbols?.Dispose();
}
