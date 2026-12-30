using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text.Json;
using Kern.Bytecode;
using Kern.Cli.Build;
using Microsoft.NET.HostModel.Bundle;

namespace Kern.Cli.Infrastructure;

/// <summary>После однофайлового хоста записаны байткод, его длина и сигнатура.</summary>
internal static class ProgramBundle
{
	private static ReadOnlySpan<byte> Marker => "KERN-KBC-END"u8;
	private static readonly int PayloadLength = FindPayload();
	public static bool HasPayload => PayloadLength > 0;

	private static int FindPayload()
	{
		if (Environment.ProcessPath is not { } path)
			return 0;
		using var file = File.OpenRead(path);
		Span<byte> tail = stackalloc byte[sizeof(int) + Marker.Length];
		if (file.Length < tail.Length)
			return 0;
		file.Seek(-tail.Length, SeekOrigin.End);
		file.ReadExactly(tail);
		int length = BinaryPrimitives.ReadInt32LittleEndian(tail);
		return tail[sizeof(int)..].SequenceEqual(Marker) && length <= file.Length - tail.Length ? length : 0;
	}

	public static byte[]? ReadPayload()
	{
		if (!HasPayload)
			return null;
		using var file = File.OpenRead(Environment.ProcessPath!);
		file.Seek(-(long)PayloadLength - sizeof(int) - Marker.Length, SeekOrigin.End);
		byte[] bytes = new byte[PayloadLength];
		file.ReadExactly(bytes);
		return bytes;
	}

	public static (KbcModule Module, byte[] Bytes) Load(string path)
	{
		try
		{
			byte[] bytes = File.ReadAllBytes(path);
			KbcModule module = KbcReader.Read(bytes);
			if (module.EntryPoint < 0)
				throw new BuildException($"в {path} нет точки входа main");
			return (module, bytes);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or KbcFormatException)
		{
			throw new BuildException($"не удалось прочитать {path}: {ex.Message}");
		}
	}

	public static string Write(string path, string directory, string name, IReadOnlyList<System.Reflection.Assembly>? libraries = null)
	{
		var (module, bytes) = Load(path);
		libraries ??= LibraryResolver.ResolveBytecode(path, module);
		string host = OperatingSystem.IsWindows() ? name + ".exe" : name;
		string destination = Path.Combine(directory, host);
		if (string.IsNullOrEmpty(name) || Path.GetFileName(host) != host || host is "." or "..")
			throw new BuildException($"недопустимое имя приложения: {name}");
		try
		{
			Directory.CreateDirectory(directory);
			string staging = Path.Combine(directory, $".kern-{Guid.NewGuid():N}");
			Directory.CreateDirectory(staging);
			try
			{
				string file = Path.Combine(staging, host);
				if (IsSingleFile())
					File.Copy(Environment.ProcessPath!, file);
				else
					BundleDevelopmentHost(staging, host);
				using (var writer = new BinaryWriter(File.Open(file, FileMode.Append)))
				{
					writer.Write(bytes);
					writer.Write(bytes.Length);
					writer.Write(Marker);
				}
				ExeCompiler.CopyLibraries(libraries, directory, bundled: true);
				File.Move(file, destination, overwrite: true);
				return destination;
			}
			finally
			{
				Directory.Delete(staging, recursive: true);
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
		{
			throw new BuildException($"не удалось собрать {destination}: {ex.Message}");
		}
	}

	[System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("SingleFile", "IL3000", Justification = "Определение однофайлового хоста.")]
	private static bool IsSingleFile() => typeof(ProgramBundle).Assembly.Location.Length == 0;

	// В сборке из исходников apphost и управляемые зависимости ещё не объединены.
	private static void BundleDevelopmentHost(string staging, string host)
	{
		string root = AppContext.BaseDirectory;
		string template = OperatingSystem.IsWindows() ? "kernc.exe" : "kernc";
		var files = new List<FileSpec> { new(Path.Combine(root, template), host) };
		var names = new HashSet<string> { "kernc.deps.json", "kernc.runtimeconfig.json" };
		using var deps = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root, "kernc.deps.json")));
		string target = deps.RootElement.GetProperty("runtimeTarget").GetProperty("name").GetString()!;
		foreach (var library in deps.RootElement.GetProperty("targets").GetProperty(target).EnumerateObject())
			if (library.Value.TryGetProperty("runtime", out JsonElement runtime))
				foreach (var asset in runtime.EnumerateObject())
					names.Add(Path.GetFileName(asset.Name));
		foreach (string name in names)
			files.Add(new FileSpec(Path.Combine(root, name), name));
		string native = Path.Combine(root, "runtimes", RuntimeInformation.RuntimeIdentifier, "native");
		if (Directory.Exists(native))
			foreach (string file in Directory.EnumerateFiles(native))
				if (Path.GetExtension(file) is ".dll" or ".so" or ".dylib")
					files.Add(new FileSpec(file, Path.GetFileName(file)));
		OSPlatform platform = OperatingSystem.IsWindows() ? OSPlatform.Windows :
			OperatingSystem.IsMacOS() ? OSPlatform.OSX : OSPlatform.Linux;
		var bundler = new Bundler(host, staging, BundleOptions.BundleNativeBinaries, platform,
			RuntimeInformation.ProcessArchitecture, new Version(11, 0), false, "kernc", false);
		bundler.GenerateBundle(files);
	}
}
