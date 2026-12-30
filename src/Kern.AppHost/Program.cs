using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Kern.Cli.Infrastructure;

namespace Kern.AppHost;

internal static class Program
{
	private static int Main(string[] args)
	{
		ConsoleSetup.UseUtf8();
		try
		{
#if !KERN_EMBEDDED_HOST
			LoadRuntime();
#endif
			return Run(args);
		}
		catch (Exception ex) when (ex is IOException or InvalidDataException or BadImageFormatException)
		{
			Console.Error.WriteLine($"ошибка загрузки приложения: {ex.Message}");
			return 1;
		}
	}

	// До загрузки сборок VM JIT не должен разрешать ссылки на их типы.
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Run(string[] args) => EmbeddedProgram.Run(args, Console.Error);

#if !KERN_EMBEDDED_HOST
	private static void LoadRuntime()
	{
		using var file = File.OpenRead(Environment.ProcessPath!);
		long end = file.Length - ProgramBundle.Marker.Length - 2 * sizeof(int) - ProgramBundle.PayloadLength;
		if (!ProgramBundle.HasPayload || end <= 0)
			throw new InvalidDataException("нет встроенного байткода");
		file.Position = end;
		using var footer = new BinaryReader(file);
		int length = footer.ReadInt32();
		if (length <= 0 || length > end)
			throw new InvalidDataException("повреждён блок среды выполнения");
		file.Position = end - length;
		using var brotli = new BrotliStream(file, CompressionMode.Decompress);
		using var reader = new BinaryReader(brotli);
		int count = reader.ReadByte();
		for (int i = 0; i < count; i++)
		{
			int size = reader.ReadInt32();
			if (size <= 0 || size > 64 * 1024 * 1024)
				throw new InvalidDataException("недопустимая длина сборки");
			using var assembly = new MemoryStream(reader.ReadBytes(size));
			AssemblyLoadContext.Default.LoadFromStream(assembly);
		}
	}
#endif
}
