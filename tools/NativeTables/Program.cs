using Kern.Binding.Catalog;
using Kern.Binding.Generation;
using Kern.Runtime.Core;

namespace Kern.Tools.NativeTables;

internal static class Program
{
	private static int Main(string[] args)
	{
		Console.OutputEncoding = System.Text.Encoding.UTF8;
		if (args is not [var output])
		{
			Console.Error.WriteLine("Укажите каталог для таблиц.");
			return 2;
		}

		NativeCatalog catalog = NativeCatalog.Scan(typeof(CoreModule).Assembly);
		var files = StaticNativeTableGenerator.RuntimeTables(catalog);
		string[] errors = [.. catalog.Diagnostics, .. files.Values.SelectMany(file => file.Diagnostics)];
		if (errors.Length != 0)
		{
			foreach (string error in errors)
				Console.Error.WriteLine(error);
			return 1;
		}

		Directory.CreateDirectory(output);
		foreach (var (name, file) in files)
		{
			File.WriteAllText(Path.Combine(output, name + ".g.cs"), file.Source.ReplaceLineEndings("\r\n"));
			Console.WriteLine($"{name}: {file.Keys.Count} привязок");
		}

		return 0;
	}
}
