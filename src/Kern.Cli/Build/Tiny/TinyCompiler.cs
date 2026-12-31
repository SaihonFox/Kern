using System.Diagnostics;
using System.Runtime.InteropServices;
using Kern.Bytecode;
using Kern.Cli.Infrastructure;

namespace Kern.Cli.Build.Tiny;

/// <summary>Линкует статическую VM и данные программы без CLR. Вход — уже скомпонованный модуль.</summary>
internal static class TinyCompiler
{
	internal static BuildException Unsupported(string feature) =>
		new($"Tiny VM не поддерживает {feature}");

	/// <summary>На целевой платформе Tiny отказ сборки не меняет выбранную VM.</summary>
	internal static string? TryPublish(KbcModule module, string directory, string name, bool external,
		CliOptions options, TextWriter stderr)
	{
		if (options.Full)
			return null;
		if (!OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.X64 ||
			options.TargetRid is not (null or "win-x64"))
		{
			if (options.Tiny)
				throw Unsupported("платформы кроме Windows x64");
			return null;
		}
		try
		{
			if (external || module.Attributes.Any(a => a.Name == LibraryResolver.LibraryAttribute))
				throw Unsupported("внешние библиотеки");
			var links = new TinyStdLinks();
			string image = TinyImage.Generate(module, links);
			return Publish(image, links, directory, name, options, stderr);
		}
		catch (BuildException ex)
		{
			throw new BuildException($"{ex.Message}. Для явного выбора полной VM укажите --full.");
		}
	}

	private static string Publish(string image, TinyStdLinks links, string directory, string name, CliOptions options, TextWriter stderr)
	{
		// Входной .kbc может находиться в пользовательской папке с собственными заголовками C++.
		string output = Path.GetFullPath(Path.Combine(directory, name + ".exe"));
		DirectoryInfo? work = null;
		try
		{
			work = Directory.CreateTempSubdirectory("kern-tiny-");
			string scratch = work.FullName;
			File.WriteAllText(Path.Combine(scratch, "image.h"), image);
			var assembly = typeof(TinyCompiler).Assembly;
			foreach (string resource in assembly.GetManifestResourceNames().Where(n => n.StartsWith("Tiny.", StringComparison.Ordinal)))
			{
				using Stream input = assembly.GetManifestResourceStream(resource)!;
				using Stream file = File.Create(Path.Combine(scratch, resource[5..]));
				input.CopyTo(file);
			}

			Compile(scratch, links.Required);
			if (links.Required)
				links.Publish(scratch, directory, stderr, options.Verbose);
			if (options.Verbose)
				stderr.WriteLine("native: Tiny VM (win-x64)");
			Directory.CreateDirectory(directory);
			File.Copy(Path.Combine(scratch, "app.exe"), output, overwrite: true);
			return output;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
		{
			throw new BuildException($"Tiny VM: ошибка сборки: {ex.Message}");
		}
		finally
		{
			try { work?.Delete(recursive: true); }
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
		}
	}

	private static void Compile(string scratch, bool linkStd)
	{
		string root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
		string vswhere = Path.Combine(root, "Microsoft Visual Studio", "Installer", "vswhere.exe");
		if (!File.Exists(vswhere))
			throw MissingTools();
		var locate = new ProcessStartInfo(vswhere)
		{
			ArgumentList = { "-latest", "-products", "*", "-requires", "Microsoft.VisualStudio.Component.VC.Tools.x86.x64",
				"-property", "installationPath", "-utf8" },
			StandardOutputEncoding = System.Text.Encoding.UTF8,
		};
		string vs = Execute(locate).Trim();
		if (vs.Length == 0)
			throw MissingTools();

		string compiler = Latest(Path.Combine(vs, "VC", "Tools", "MSVC"), "bin/Hostx64/x64/cl.exe");
		string kits = Path.Combine(root, "Windows Kits", "10");
		string sdk = Latest(Path.Combine(kits, "Lib"), "um/x64/kernel32.lib");
		string headers = Path.Combine(kits, "Include", Path.GetFileName(sdk));
		var build = new ProcessStartInfo(Path.Combine(compiler, "bin/Hostx64/x64/cl.exe"))
		{
			WorkingDirectory = scratch,
			ArgumentList = { "/nologo", "/std:c++20", "/utf-8", "/EHsc", "/O1", "/MT", "/Gy", "/Gw",
				"/TP", "vm.h" },
		};
		string[] options = linkStd ? ["/c", "/Fovm.obj"] : ["/Feapp.exe", "/link", "/OPT:REF", "/OPT:ICF", "/STACK:8388608"];
		foreach (string option in options)
			build.ArgumentList.Add(option);
		build.Environment["INCLUDE"] = $@"{compiler}\include;{headers}\ucrt;{headers}\um;{headers}\shared";
		build.Environment["LIB"] = $@"{compiler}\lib\x64;{sdk}\ucrt\x64;{sdk}\um\x64";
		Execute(build);
	}

	private static BuildException MissingTools() => new("--tiny требует Visual Studio Build Tools с MSVC x64 и Windows SDK.");

	private static string Latest(string root, string required) =>
		Directory.Exists(root) ? Directory.EnumerateDirectories(root)
			.Where(path => File.Exists(Path.Combine(path, required)))
			.OrderByDescending(path => Version.TryParse(Path.GetFileName(path), out var version) ? version : null)
			.FirstOrDefault() ?? throw MissingTools() : throw MissingTools();

	internal static string Execute(ProcessStartInfo start)
	{
		start.UseShellExecute = false;
		start.CreateNoWindow = true;
		start.RedirectStandardOutput = start.RedirectStandardError = true;
		using Process process = Process.Start(start) ?? throw MissingTools();
		Task<string> errors = process.StandardError.ReadToEndAsync();
		string output = process.StandardOutput.ReadToEnd();
		process.WaitForExit();
		string diagnostics = errors.GetAwaiter().GetResult();
		if (process.ExitCode != 0)
			throw new BuildException($"--tiny: {Path.GetFileName(start.FileName)}: {output}{diagnostics}");
		return output;
	}
}
