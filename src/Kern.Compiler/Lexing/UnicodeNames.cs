using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Kern.Compiler.Lexing;

/// <summary>Имена символов Unicode 17.0.0, см. tools/generate-unicode-names.mjs и UnicodeLicense.txt.</summary>
internal static class UnicodeNames
{
	// Индексируем строки единого буфера при первом \N, не создавая отдельные строки для всех имён.
	private static readonly byte[] Table;
	private static readonly int[] Offsets;

	static UnicodeNames()
	{
		using var source = typeof(UnicodeNames).Assembly.GetManifestResourceStream("UnicodeNames.br")!;
		using var decoder = new BrotliStream(source, CompressionMode.Decompress);
		using var data = new MemoryStream();
		decoder.CopyTo(data);
		Table = data.ToArray();
		List<int> offsets = [0];
		for (int i = 0; i < Table.Length; i++)
			if (Table[i] == '\n')
				offsets.Add(i + 1);
		Offsets = [.. offsets];
	}

	public static string? Lookup(string name)
	{
		var key = Encoding.UTF8.GetBytes(name);
		int low = 0, high = Offsets.Length - 2;
		while (low <= high)
		{
			int mid = (low + high) / 2;
			var row = Table.AsSpan(Offsets[mid], Offsets[mid + 1] - Offsets[mid] - 1);
			int separator = row.IndexOf((byte)'\t');
			int comparison = row[..separator].SequenceCompareTo(key);
			if (comparison == 0)
				return char.ConvertFromUtf32(int.Parse(row[(separator + 1)..], NumberStyles.HexNumber, CultureInfo.InvariantCulture));
			if (comparison < 0)
				low = mid + 1;
			else
				high = mid - 1;
		}
		return null;
	}
}
