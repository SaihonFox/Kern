using System.Text.Json.Nodes;

namespace Kern.Lsp;

public sealed partial class LspServer
{
	private object? SymbolAction(string method, JsonNode? parameters)
	{
		string uri = RequireUri(parameters);
		string path = _documents.RelativePath(uri);
		int offset = Offset(parameters, RequireText(parameters));
		string Resolve(string source) => ResolvePath(source, uri);
		var references = _analysis.References;
		return method switch
		{
			"textDocument/references" => references?.References(path, offset,
				(bool?)parameters?["context"]?["includeDeclaration"] ?? false, Resolve) ?? [],
			"textDocument/prepareRename" => references?.Prepare(path, offset),
			_ => references?.Rename(path, offset, (string?)parameters?["newName"] ?? "", Resolve)
				?? throw new LspException(-32602, "семантический анализ недоступен"),
		};
	}
}
