using System.Text.Json.Nodes;
using Kern.Lsp.Protocol;

namespace Kern.Lsp.Analysis;

/// <summary>Отдельные снимки компилятора для папок редактора.</summary>
internal sealed class WorkspaceSessions
{
	internal sealed record Session(AnalysisService Analysis, DocumentStore Documents);

	private readonly Dictionary<string, Session> _folders = new(StringComparer.Ordinal);
	private readonly Func<AnalysisService> _factory;
	private readonly Session _loose;

	public WorkspaceSessions(AnalysisService? initial, Func<AnalysisService>? factory)
	{
		_factory = factory ?? (() => new AnalysisService());
		_loose = new Session(initial ?? _factory(), new DocumentStore());
		Current = _loose;
	}

	public Session Current { get; set; }
	public IEnumerable<Session> All => _folders.Values.Append(_loose);

	public void Select(string? uri) => Current = uri is not null && Uri.TryCreate(uri, UriKind.Absolute, out var file) && file.IsFile
		? _folders.Values.Where(folder => folder.Documents.ContainsPath(Path.GetFullPath(file.LocalPath)))
			.OrderByDescending(folder => folder.Documents.RootPath!.Length).FirstOrDefault() ?? _loose
		: _loose;

	public void Initialize(JsonNode? folders, string? rootUri)
	{
		if (folders is JsonArray array)
			ChangeFolders(array, null);
		else if (rootUri is not null)
			Add(rootUri);
	}

	public void ChangeFolders(JsonNode? added, JsonNode? removed)
	{
		var documents = All.SelectMany(folder => folder.Documents.Uris
			.Select(uri => (Uri: uri, Text: folder.Documents.Text(uri)!))).ToArray();
		foreach (var uri in FolderUris(removed))
			_folders.Remove(uri);
		foreach (var uri in FolderUris(added))
			Add(uri);
		foreach (var folder in All)
			foreach (var uri in folder.Documents.Uris)
				folder.Documents.Close(uri);
		foreach (var document in documents)
		{
			Select(document.Uri);
			Current.Documents.Open(document.Uri, document.Text);
		}
		Select(null);
	}

	private void Add(string uri)
	{
		if (_folders.ContainsKey(uri) || !Uri.TryCreate(uri, UriKind.Absolute, out var folder) || !folder.IsFile)
			return;
		var documents = new DocumentStore();
		documents.SetRoot(uri);
		var analysis = _factory();
		analysis.SetRoot(documents.RootPath);
		_folders.Add(uri, new Session(analysis, documents));
	}

	private static IEnumerable<string> FolderUris(JsonNode? folders) => folders is JsonArray array
		? array.Select(folder => folder?["uri"]?.GetValue<string>()).OfType<string>()
		: [];
}
