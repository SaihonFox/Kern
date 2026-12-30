using System.Runtime.InteropServices;
using Kern.Bytecode;
using Kern.Cli.Build;
using Microsoft.NET.HostModel.Bundle;

namespace Kern.Cli.Infrastructure;

/// <summary>После однофайлового хоста записаны байткод, его длина и сигнатура.</summary>
internal static partial class ProgramBundle
{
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

	public static string Write(string path, string directory, string name, CliOptions options, TextWriter stderr,
		IReadOnlyList<System.Reflection.Assembly>? libraries = null)
	{
		var (module, bytes) = Load(path);
		libraries ??= LibraryResolver.ResolveBytecode(path, module);
		string host = OperatingSystem.IsWindows() ? name + ".exe" : name;
		string destination = Path.Combine(directory, host);
		if (string.IsNullOrEmpty(name) || Path.GetFileName(host) != host || host is "." or "..")
			throw new BuildException($"недопустимое имя приложения: {name}");
		if (Build.Tiny.TinyCompiler.TryPublish(module, directory, name, libraries.Count != 0, options, stderr) is { } tiny)
			return tiny;
		if (NativeCompiler.PreferStandalone(options))
			return NativeCompiler.PublishBytecode(module, bytes, name, directory, libraries, options, stderr);
		if (options.Verbose || !options.Full && !IsSingleFile() && OperatingSystem.IsWindows())
			stderr.WriteLine(IsSingleFile() ? "exe: автономный хост kernc" : "exe: хост для установленной .NET 11");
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
					BundleRuntime(staging, host, RuntimeFiles(module, libraries));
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

	private static void Bundle(string staging, string host, List<FileSpec> files)
	{
		OSPlatform platform = OperatingSystem.IsWindows() ? OSPlatform.Windows :
			OperatingSystem.IsMacOS() ? OSPlatform.OSX : OSPlatform.Linux;
		var bundler = new Bundler(host, staging, BundleOptions.BundleNativeBinaries, platform,
			RuntimeInformation.ProcessArchitecture, new Version(11, 0), false, "kernc", false);
		bundler.GenerateBundle(files);
	}
}
