using System.IO.Compression;
using System.Net.Http.Headers;
using Kern.Lib.Backend.Http;

namespace Kern.Lib.Backend.Routing;

internal static class StaticCompression
{
	internal static string? Encode(KernRes response, string? header)
	{
		if (string.IsNullOrWhiteSpace(header)) return null;
		var weights = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
		foreach (string item in header.Split(','))
			if (StringWithQualityHeaderValue.TryParse(item.Trim(), out var parsed))
				weights[parsed.Value] = parsed.Quality ?? 1;

		double Quality(string encoding) => weights.GetValueOrDefault(encoding, weights.GetValueOrDefault("*"));
		string name = Quality("br") >= Quality("gzip") ? "br" : "gzip";
		if (Quality(name) <= 0 || Quality(name) < weights.GetValueOrDefault("identity")) return null;

		using var output = new MemoryStream();
		using (Stream encoder = name == "br"
			? new BrotliStream(output, CompressionLevel.Fastest, true)
			: new GZipStream(output, CompressionLevel.Fastest, true))
			encoder.Write(response.Bytes);
		response.Bytes = output.ToArray();
		response.WithHeader("Content-Encoding", name);
		return name;
	}
}
