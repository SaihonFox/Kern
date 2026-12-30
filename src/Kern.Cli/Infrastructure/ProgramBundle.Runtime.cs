using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using Kern.Binding.Catalog;
using Kern.Bytecode;
using Kern.Cli.Build;
using Kern.Runtime.Core;
using Microsoft.NET.HostModel.Bundle;

namespace Kern.Cli.Infrastructure;

internal static partial class ProgramBundle
{
	internal static HashSet<string> RuntimeFiles(KbcModule module, IReadOnlyList<Assembly> libraries)
	{
		var program = new CompiledProgram(module, NativeCatalog.Scan([typeof(CoreModule).Assembly, .. libraries]));
		HashSet<string> files = ["Kern.Core", "Kern.Bytecode", "Kern.Vm", "Kern.Binding", "Kern.Runtime"];
		// Внешняя библиотека может напрямую ссылаться на сборки из поставки CLI
		// (например, транспилятор использует Kern.Compiler).
		foreach (Assembly library in libraries)
			foreach (var reference in library.GetReferencedAssemblies())
				if (reference.Name is { } name && File.Exists(Path.Combine(AppContext.BaseDirectory, name + ".dll")) &&
					!name.StartsWith("System.", StringComparison.Ordinal) && !name.StartsWith("Kern.Lib.", StringComparison.Ordinal))
					files.Add(name);

		foreach (var (key, descriptor) in NativeCompiler.UsedDescriptors(program))
		{
			if (key.StartsWith("dotnet:", StringComparison.Ordinal))
			{
				string typeName = key["dotnet:".Length..].Split('|', 2)[0];
				if (DotnetCatalog.FindType(typeName)?.Assembly.GetName().Name is { } assembly &&
					File.Exists(Path.Combine(AppContext.BaseDirectory, assembly + ".dll")))
					files.Add(assembly);
			}
			switch (descriptor?.Method?.DeclaringType?.Namespace)
			{
				case "Kern.Runtime.Image":
					files.UnionWith(["SkiaSharp", "MetadataExtractor", "XmpCore"]);
					break;
				case "Kern.Runtime.Security" or "Kern.Runtime.Crypto":
					files.Add("BouncyCastle.Cryptography");
					break;
				case "Kern.Runtime.Num":
					files.Add("MathNet.Numerics");
					break;
				case "Kern.Runtime.Test" or "Kern.Runtime.Diff":
					files.Add("DiffPlex");
					break;
				case "Kern.Runtime.Schedule":
					files.Add("Cronos");
					break;
				case "Kern.Runtime.Markdown":
					files.Add("Markdig");
					break;
				case "Kern.Runtime.Json" when descriptor.Name is "query" or "patch" or "validate_schema":
					files.UnionWith(["Json.More", "JsonPatch.Net", "JsonPath.Net", "JsonPointer.Net", "JsonSchema.Net", "Humanizer"]);
					break;
			}
		}
		return files;
	}

	private static void BundleRuntime(string staging, string host, HashSet<string> runtime)
	{
		string root = AppContext.BaseDirectory;
		string template = OperatingSystem.IsWindows() ? "kernc.exe" : "kernc";
		string entry = Path.Combine(staging, "Kern.AppHost.dll");
		using (var input = typeof(ProgramBundle).Assembly.GetManifestResourceStream("Kern.AppHost.dll")
			?? throw new BuildException("не найден встроенный хост Kern.AppHost.dll"))
		using (var output = File.Create(entry))
			input.CopyTo(output);
		List<FileSpec> files = [
			new FileSpec(Path.Combine(root, template), host),
			new FileSpec(Path.Combine(root, "kernc.runtimeconfig.json"), "kernc.runtimeconfig.json"),
			new FileSpec(entry, "kernc.dll"),
		];
		if (runtime.Contains("SkiaSharp"))
		{
			string codec = OperatingSystem.IsWindows() ? "libSkiaSharp.dll"
				: OperatingSystem.IsMacOS() ? "libSkiaSharp.dylib" : "libSkiaSharp.so";
			string path = Path.Combine(root, "runtimes", RuntimeInformation.RuntimeIdentifier, "native", codec);
			files.Add(new FileSpec(File.Exists(path) ? path : Path.Combine(root, codec), codec));
			// hostpolicy добавляет каталог распаковки в пути поиска только для
			// нативных зависимостей, объявленных в deps.json.
			string manifest = Path.Combine(staging, "kernc.deps.json");
			File.WriteAllText(manifest, $$"""
				{
					"runtimeTarget": { "name": ".NETCoreApp,Version=v11.0" },
					"targets": {
						".NETCoreApp,Version=v11.0": {
							"kernc/1.0.0": {
								"runtime": { "kernc.dll": {} },
								"native": { "{{codec}}": {} }
							}
						}
					},
					"libraries": { "kernc/1.0.0": { "type": "project", "serviceable": false, "sha512": "" } }
				}
				""");
			files.Add(new FileSpec(manifest, "kernc.deps.json"));
		}
		Bundle(staging, host, files);

		// Обычный apphost .NET не читает сжатые файлы пакета. Вслед за ним
		// записываем отдельный блок Brotli и его длину, далее — обычный хвост .kbc.
		using var file = File.Open(Path.Combine(staging, host), FileMode.Append);
		long start = file.Position;
		using (var brotli = new BrotliStream(file, CompressionLevel.Optimal, leaveOpen: true))
		using (var writer = new BinaryWriter(brotli))
		{
			writer.Write(checked((byte)runtime.Count));
			foreach (string name in runtime)
			{
				using var source = File.OpenRead(Path.Combine(root, name + ".dll"));
				writer.Write(checked((int)source.Length));
				source.CopyTo(brotli);
			}
		}
		using var footer = new BinaryWriter(file);
		footer.Write(checked((int)(file.Position - start)));
	}
}
