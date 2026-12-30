using System.IO.Compression;
using Kern.Binding.Catalog;
using Kern.Bytecode;
using Kern.Cli.Build;
using Kern.Runtime.Core;
using Microsoft.NET.HostModel.Bundle;

namespace Kern.Cli.Infrastructure;

internal static partial class ProgramBundle
{
	// Для внешних сборок, CLR, рефлексии и нативных кодеков нужен полный хост.
	private static HashSet<string>? RuntimeFiles(KbcModule module)
	{
		var program = new CompiledProgram(module, NativeCatalog.Scan(typeof(CoreModule).Assembly));
		HashSet<string> files = ["Kern.Core", "Kern.Bytecode", "Kern.Vm", "Kern.Binding", "Kern.Runtime"];
		foreach (var (_, descriptor) in NativeCompiler.UsedDescriptors(program))
		{
			switch (descriptor?.Method?.DeclaringType?.Namespace)
			{
				case null or "Kern.Runtime.Image" or "Kern.Runtime.Reflection":
					return null;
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
		Bundle(staging, host, [
			new FileSpec(Path.Combine(root, template), host),
			new FileSpec(Path.Combine(root, "kernc.runtimeconfig.json"), "kernc.runtimeconfig.json"),
			new FileSpec(entry, "kernc.dll"),
		]);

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
