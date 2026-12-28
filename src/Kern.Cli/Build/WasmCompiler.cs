using System.Diagnostics;
using System.Security.Cryptography;
using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli.Infrastructure;
using Kern.Compiler.Semantics.Attributes;
using Kern.Runtime.Core;

namespace Kern.Cli.Build;

internal static class WasmCompiler
{
	public static string Build(string path, SourceKind kind, string? output, CliOptions options, TextWriter stderr)
	{
		var module = ConditionalCompilation.ForWasm(() => Compile(path, kind, options, stderr));
		bool browser = options.TargetRid == "browser";
		if (browser)
			LowerBrowserSleep(module);
		CheckProfile(module, browser);
		string destination = Path.GetFullPath(output ?? DefaultOutput(path, kind, browser));
		if (browser && Directory.Exists(destination) && Directory.EnumerateFileSystemEntries(destination).Any()
			&& !File.Exists(Path.Combine(destination, "Kern.WasmHost.mjs")))
			throw new BuildException($"для browser выберите пустой каталог: {destination}");
		byte[] payload = KbcWriter.Write(module, compress: false);
		string cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"Kern", "wasm", typeof(WasmCompiler).Module.ModuleVersionId.ToString("N"),
			browser ? "browser-module" : "wasi", Convert.ToHexString(SHA256.HashData(payload)));
		if (!Directory.Exists(cache))
		{
			stderr.WriteLine("wasm: публикация через NetWasm, первая сборка может занять несколько минут…");
			string temporary = Directory.CreateTempSubdirectory("kern-wasm-").FullName;
			try
			{
				string project = ExtractHost(temporary, payload);
				string published = Publish(project, temporary, browser, UsesJsonTools(module), stderr);
				Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
				string staging = cache + "." + Guid.NewGuid().ToString("N");
				try
				{
					CopyOutput(published, staging, browser);
					try { Directory.Move(staging, cache); }
					catch (IOException) when (Directory.Exists(cache)) { }
				}
				finally { if (Directory.Exists(staging)) Delete(staging); }
			}
			finally { Delete(temporary); }
		}

		if (browser)
			CopyOutput(cache, destination, true);
		else
		{
			Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
			File.Copy(Path.Combine(cache, Artifact), destination, overwrite: true);
		}
		return destination;
	}

	private const string Artifact = "Kern.WasmHost.wasm";

	private static void CopyOutput(string source, string destination, bool browser)
	{
		Directory.CreateDirectory(destination);
		if (!browser)
		{
			File.Copy(Path.Combine(source, Artifact), Path.Combine(destination, Artifact));
			return;
		}
		foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
		{
			string target = Path.Combine(destination, Path.GetRelativePath(source, file));
			Directory.CreateDirectory(Path.GetDirectoryName(target)!);
			File.Copy(file, target, overwrite: true);
		}
	}

	internal static string ExtractHost(string temporary, byte[] payload)
	{
		var assembly = typeof(WasmCompiler).Assembly;
		foreach (string resource in assembly.GetManifestResourceNames())
		{
			string name = resource.Replace('\\', '/');
			const string prefix = "wasm/../";
			if (!name.StartsWith(prefix, StringComparison.Ordinal))
				continue;
			string file = Path.Combine(temporary, name[prefix.Length..]);
			Directory.CreateDirectory(Path.GetDirectoryName(file)!);
			using var stream = File.Create(file);
			assembly.GetManifestResourceStream(resource)!.CopyTo(stream);
		}
		string host = Path.Combine(temporary, "Kern.WasmHost");
		File.WriteAllText(Path.Combine(host, "WasmProgram.g.cs"),
			"namespace Kern.WasmHost; internal static class WasmProgram { public static byte[] Read() => " +
			$"Convert.FromBase64String(\"{Convert.ToBase64String(payload)}\"); }}");
		return Path.Combine(host, "Kern.WasmHost.csproj");
	}

	// Вкладка не может блокировать поток на Thread.Sleep. Сохраняем сигнатуру
	// sleep и индекс функции (в том числе для ссылок), но приостанавливаем
	// текущую корутину на таймере до возврата из функции.
	internal static void LowerBrowserSleep(KbcModule module)
	{
		var functions = module.FunctionPool;
		var sleeps = functions.FindAll(f => f.NativeKey == "kern.time|sleep|m|1|i32");
		if (sleeps.Count == 0) return;

		const string key = "kern.core|delay|m|1|i32";
		int delay = functions.FindIndex(f => f.NativeKey == key);
		if (delay < 0)
		{
			delay = functions.Count;
			functions.Add(new FunctionDef
			{
				Name = "delay", NativeKey = key, Flags = MemberFlags.Native,
				ParamTypes = [TypeSig.I32], ReturnType = TypeSig.Object,
			});
		}
		foreach (var sleep in sleeps)
		{
			sleep.Flags &= ~MemberFlags.Native;
			sleep.NativeKey = null;
			sleep.LocalCount = sleep.MaxStack = 1;
			sleep.Code = [(int)OpCode.LoadLocal, 0, (int)OpCode.Call, delay, 1, (int)OpCode.Await, (int)OpCode.Ret];
		}
	}

	internal static void CheckProfile(KbcModule module, bool browser = false)
	{
		if (module.EntryPoint < 0)
			throw new BuildException("для wasm нужна точка входа fun main");
		KbcModuleValidator.Validate(module);
		var table = CoreNativeTable.Create();
		table.AddRange(StdNativeTable.Create());
		if (browser)
		{
			Kern.Runtime.Http.BrowserHttp.Bind(table);
			Kern.Runtime.Js.JsApi.Bind(table, (_, _) => throw new NotSupportedException(), (_, _, _) => throw new NotSupportedException());
		}
		else
			table.AddRange(WasiFileTable.Create());
		var keys = NativeCompiler.UsedNativeFunctions(module)
			.Select(index => module.FunctionPool[index].NativeKey).OfType<string>();
		var issues = NativeLinkPolicy.Check(keys, null, table, NativeLinkTarget.Wasm);
		if (issues.Count > 0)
			throw new BuildException(string.Join(Environment.NewLine, issues.Select(issue => issue.Message)));
	}

	private static KbcModule Compile(string path, SourceKind kind, CliOptions options, TextWriter stderr)
	{
		CompileResult result;
		if (kind == SourceKind.File)
			result = SourceCompiler.Compile(path, options.Apply(CompileOptions.Default));
		else
		{
			BuildSession session = BuildSession.Open(path);
			session.OptimizeOverride = options.Optimize;
			session.ProfileName = options.Profile;
			session.Verbose = options.Verbose;
			session.WarningsAsErrorsOverride = options.DenyWarnings ? true : null;
			result = BuildTargetCompiler.CompileApp(session).Compile;
		}
		SourceCompiler.Report(result, stderr);
		if (!result.Success)
			throw new BuildException("программа не скомпилировалась");
		return result.Program!.Module;
	}

	internal static bool UsesJsonTools(KbcModule module)
	{
		var tools = JsonToolsTable.Create();
		return NativeCompiler.UsedNativeFunctions(module)
			.Any(index => module.FunctionPool[index].NativeKey is string key && tools.TryGet(key, out _));
	}

	private static string Publish(string project, string temporary, bool browser, bool jsonTools, TextWriter stderr)
	{
		string directory = Path.Combine(temporary, "publish");
		var start = new ProcessStartInfo("dotnet")
		{
			WorkingDirectory = temporary,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
		};
		start.ArgumentList.Add("publish");
		start.ArgumentList.Add(project);
		start.ArgumentList.Add("-c");
		start.ArgumentList.Add("Release");
		start.ArgumentList.Add("-o");
		start.ArgumentList.Add(directory);
		if (browser)
			start.ArgumentList.Add("-p:KernWasmJs=true");
		if (jsonTools)
			start.ArgumentList.Add("-p:KernJsonTools=true");

		using Process process = Process.Start(start)
			?? throw new BuildException("не удалось запустить dotnet publish");
		Task<string> stdout = process.StandardOutput.ReadToEndAsync();
		Task<string> errors = process.StandardError.ReadToEndAsync();
		process.WaitForExit();
		if (process.ExitCode != 0)
		{
			stderr.WriteLine(stdout.GetAwaiter().GetResult());
			stderr.WriteLine(errors.GetAwaiter().GetResult());
			throw new BuildException($"dotnet publish завершился с кодом {process.ExitCode}");
		}

		if (browser)
		{
			directory = Path.Combine(directory, "browser");
			string host = Path.GetDirectoryName(project)!;
			File.Copy(Path.Combine(host, "fetch.mjs"), Path.Combine(directory, "fetch.mjs"));
			File.Copy(Path.Combine(host, "index.html"), Path.Combine(directory, "index.html"));
			// Сохраняем прежний одноразовый вызов run наряду с open и Run.
			AddRunAdapter(host, directory, ".mjs");
			AddRunAdapter(host, directory, ".d.mts");
		}
		if (!Directory.Exists(directory) || !Directory.EnumerateFiles(directory, "*.wasm", SearchOption.AllDirectories).Any())
			throw new BuildException($"после публикации не найден WASM в {directory}");
		return directory;
	}

	private static void AddRunAdapter(string host, string directory, string extension)
	{
		string module = Path.Combine(directory, "Kern.WasmHost" + extension);
		if (!File.Exists(module))
			throw new BuildException($"NetWasm не создал файл {module}");
		File.Move(module, Path.Combine(directory, "Kern.Guest" + extension));
		File.Copy(Path.Combine(host, "run" + extension), module);
	}

	private static string DefaultOutput(string path, SourceKind kind, bool browser)
	{
		string full = Path.GetFullPath(path);
		string directory = kind == SourceKind.Project ? full : Path.GetDirectoryName(full)!;
		string name = kind == SourceKind.Project ? new DirectoryInfo(full).Name : Path.GetFileNameWithoutExtension(full);
		return Path.Combine(directory, "dist", "wasm", browser ? name : name + ".wasm");
	}

	private static void Delete(string directory)
	{
		try
		{
			Directory.Delete(directory, recursive: true);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
		}
	}
}
