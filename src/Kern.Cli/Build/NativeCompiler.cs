using System.Diagnostics;
using Kern.Binding.Catalog;
using Kern.Bytecode;
using Kern.Cli.Infrastructure;
using Kern.Compiler.Optimization;

namespace Kern.Cli.Build;

/// <summary>
/// Самодостаточный хост VM со встроенным байткодом. Для NativeAOT с
/// <c>kern.image</c> рядом с программой размещается нативный кодек Skia.
/// </summary>
internal static partial class NativeCompiler
{
	public static string BuildFile(string source, string? output, CliOptions options, TextWriter stderr)
	{
		CompileOptions compileOptions = options.Apply(CompileOptions.Default);
		CompileResult compiled = SourceCompiler.Compile(source, compileOptions);
		SourceCompiler.Report(compiled, stderr);
		if (!compiled.Success)
			throw new BuildException("программа не скомпилировалась");
		if (compileOptions.DebugInfo)
			BuildTargetCompiler.AddDebugSources(compiled.Program!.Module, [(source, Path.GetFullPath(source))]);

		string name = Path.GetFileNameWithoutExtension(source);
		string temporary = Path.Combine(Path.GetTempPath(), $"kern-native-{Guid.NewGuid():N}", name + ".kbc");
		Directory.CreateDirectory(Path.GetDirectoryName(temporary)!);
		File.WriteAllBytes(temporary, ApplicationBytecode.Write(compiled.Program!));
		try
		{
			string location = output ??
				Path.Combine(Path.GetDirectoryName(Path.GetFullPath(source))!, "dist", "native");
			if (Tiny.TinyCompiler.TryPublish(compiled.Program!.Module, location, name, false, options, stderr) is { } tiny)
				return tiny;
			bool aot = AotCompatible(compiled.Program!, target: null, options, out string? aotReason);
			if (!aot && aotReason is not null)
				stderr.WriteLine($"native: {name} ({options.TargetRid ?? CurrentRid()}): {aotReason}; используется single-file host");
			return Publish(temporary, name, location, options, stderr, compiled.Program!, aot);
		}
		finally
		{
			try
			{
				Directory.Delete(Path.GetDirectoryName(temporary)!, recursive: true);
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
			}
		}
	}

	public static string BuildProject(BuildSession session, string? output, CliOptions options, TextWriter stderr)
	{
		ArgumentNullException.ThrowIfNull(session);
		TargetModel target = session.Workspace.DefaultAppTarget()
			?? throw new BuildException("в build.kern нет app-цели для --native");
		string directory = output is null
			? Path.Combine(session.Root, "dist", "native")
			: Path.GetFullPath(output);
		return BuildProjectInto(session, target, directory, options, stderr);
	}

	/// <summary>Собрать выбранную app-цель в указанный каталог.</summary>
	public static string BuildProjectInto(
		BuildSession session,
		TargetModel target,
		string directory,
		CliOptions options,
		TextWriter stderr)
	{
		ArgumentNullException.ThrowIfNull(session);
		ArgumentNullException.ThrowIfNull(target);
		if (target.IsLibrary)
			throw new BuildException($"цель '{target.Name}' — библиотека; --native требует app-цель");

		string temporary = Path.Combine(Path.GetTempPath(), $"kern-native-{Guid.NewGuid():N}", target.Name + ".kbc");
		Directory.CreateDirectory(Path.GetDirectoryName(temporary)!);
		BuildTargetResult result = BuildTargetCompiler.Compile(session, target, temporary, write: true);
		SourceCompiler.Report(result.Compile, stderr);
		if (!result.Compile.Success)
			throw new BuildException($"цель '{target.Name}' не скомпилировалась");
		try
		{
			if (Tiny.TinyCompiler.TryPublish(result.Compile.Program!.Module, directory, target.Name,
				target.Libs.Count != 0, options, stderr) is { } tiny)
				return tiny;
			bool aot = AotCompatible(result.Compile.Program!, target, options, out string? aotReason);
			if (!aot && aotReason is not null)
				stderr.WriteLine($"native: {target.Name} ({options.TargetRid ?? CurrentRid()}): {aotReason}; используется single-file host");
			return Publish(temporary, target.Name, Path.GetFullPath(directory), options, stderr, result.Compile.Program!, aot);
		}
		finally
		{
			try
			{
				Directory.Delete(Path.GetDirectoryName(temporary)!, recursive: true);
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
			}
		}
	}

	// Готовый .kbc не требует перекомпиляции исходников. Генератору привязок нужен только каталог.
	internal static string PublishBytecode(KbcModule module, byte[] bytes, string name, string directory,
		IReadOnlyList<System.Reflection.Assembly> libraries, CliOptions options, TextWriter stderr)
	{
		var program = new CompiledProgram(module, EmbeddedProgram.RuntimeCatalog(module, libraries));
		var scratch = Directory.CreateTempSubdirectory("kern-native-");
		try
		{
			string path = Path.Combine(scratch.FullName, "program.kbc");
			File.WriteAllBytes(path, bytes);
			bool aot = AotCompatible(program, null, options, out string? reason);
			if (!aot && reason is not null)
				stderr.WriteLine($"native: {reason}. Используется single-file host.");
			return Publish(path, name, directory, options, stderr, program, aot);
		}
		finally
		{
			scratch.Delete(recursive: true);
		}
	}

	private static string Publish(
		string bytecode,
		string programName,
		string? output,
		CliOptions options,
		TextWriter stderr,
		CompiledProgram program,
		bool aot,
		bool tryStaticHost = true)
	{
		string project = FindProject()
			?? throw new BuildException(
				"--native требует исходники kernc (src/Kern.AppHost/Kern.AppHost.csproj): из установленного архива используйте kernc exe");
		string rid = options.TargetRid ?? CurrentRid();
		string directory = output ??
			Path.Combine(Path.GetDirectoryName(bytecode)!, "native");
		Directory.CreateDirectory(directory);

		string scratch = Path.GetDirectoryName(bytecode)!;
		string? direct = aot && tryStaticHost ? StaticHostBindings(program) : null;
		string publish = Path.Combine(scratch, direct is not null ? "static" : aot ? "aot" : "single");
		var start = new ProcessStartInfo("dotnet")
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
		};
		start.ArgumentList.Add("publish");
		start.ArgumentList.Add(project);
		start.ArgumentList.Add("-c");
		start.ArgumentList.Add("Release");
		start.ArgumentList.Add("-r");
		start.ArgumentList.Add(rid);
		start.ArgumentList.Add("--self-contained");
		start.ArgumentList.Add("true");
		start.ArgumentList.Add("-p:PublishTrimmed=true");
		if (WriteReferences(program, scratch) is { } references)
			start.ArgumentList.Add($"-p:KernLinkedLibraries={references}");
		if (WriteRoots(program, scratch) is { } roots)
			start.ArgumentList.Add($"-p:KernAotRoots={roots}");
		if (aot)
		{
			if (direct is not null)
			{
				start.ArgumentList.Add("-p:KernStaticHost=true");
				string file = Path.Combine(scratch, "KernDirectBindings.g.cs");
				File.WriteAllText(file, direct);
				start.ArgumentList.Add($"-p:KernDirectBindings={file}");
			}
			else if (WriteBindings(program, scratch) is { } bindings)
				start.ArgumentList.Add($"-p:KernDirectBindings={bindings}");
			start.ArgumentList.Add("-p:PublishAot=true");
			start.ArgumentList.Add("-p:OptimizationPreference=Size");
			start.ArgumentList.Add("-p:TrimMode=full");
			start.ArgumentList.Add("-p:DebugType=None");
			start.ArgumentList.Add("-p:DebugSymbols=false");
			start.ArgumentList.Add("-p:StripSymbols=true");
		}
		else
		{
			start.ArgumentList.Add("-p:PublishSingleFile=true");
			start.ArgumentList.Add("-p:EnableCompressionInSingleFile=true");
			start.ArgumentList.Add("-p:IncludeNativeLibrariesForSelfExtract=true");
		}
		start.ArgumentList.Add($"-p:KernEmbedProgram={bytecode}");
		start.ArgumentList.Add("-o");
		start.ArgumentList.Add(publish);

		using var process = Process.Start(start)
			?? throw new BuildException("не удалось запустить dotnet publish");
		var stdout = process.StandardOutput.ReadToEndAsync();
		var errorText = process.StandardError.ReadToEndAsync();
		process.WaitForExit();
		Task.WaitAll(stdout, errorText);
		if (process.ExitCode != 0)
		{
			if (aot)
			{
				if (options.Verbose)
				{
					stderr.WriteLine(stdout.Result);
					stderr.WriteLine(errorText.Result);
				}
				if (direct is not null && TryGenerateBindings(program, out _, out _))
				{
					stderr.WriteLine($"native: {programName} ({rid}): компактный хост не собран, повторяем с полным NativeAOT");
					return Publish(bytecode, programName, output, options, stderr, program, aot: true, tryStaticHost: false);
				}
				stderr.WriteLine($"native: {programName} ({rid}): NativeAOT не удался (код {process.ExitCode}), используем single-file host");
				return Publish(bytecode, programName, output, options, stderr, program, aot: false);
			}

			stderr.WriteLine(stdout.Result);
			stderr.WriteLine(errorText.Result);
			throw new BuildException($"dotnet publish завершился с кодом {process.ExitCode}");
		}

		bool windows = rid.StartsWith("win-", StringComparison.OrdinalIgnoreCase);
		string published = Path.Combine(publish, windows ? "Kern.AppHost.exe" : "Kern.AppHost");
		if (!File.Exists(published))
			throw new BuildException($"после публикации не найден хост: {published}");
		string host = Path.Combine(directory, windows ? programName + ".exe" : programName);
		// Берём именно актив текущего RID из результата publish, без привязки к кешу NuGet.
		if (aot && UsesSkia(program))
		{
			string codec = windows ? "libSkiaSharp.dll" : rid.StartsWith("osx-", StringComparison.OrdinalIgnoreCase)
				? "libSkiaSharp.dylib" : "libSkiaSharp.so";
			string library = Path.Combine(publish, codec);
			if (!File.Exists(library))
			{
				stderr.WriteLine($"native: {programName} ({rid}): для kern.image не найден {codec}, используем single-file host");
				return Publish(bytecode, programName, output, options, stderr, program, aot: false);
			}
			File.Copy(library, Path.Combine(directory, codec), overwrite: true);
			if (options.Verbose)
				stderr.WriteLine($"native: kern.image ({rid}): распространяйте {codec} рядом с программой");
		}
		File.Copy(published, host, overwrite: true);
		if (options.Verbose)
			stderr.WriteLine(direct is not null ? "native: NativeAOT (компактный хост)" : aot ? "native: NativeAOT" : "native: single-file");
		return host;
	}

	/// <summary>
	/// Для текущего RID связываем известные специализации до запуска NativeAOT.
	/// Обычные нативные вызовы в AOT идут через интерпретируемые expression-делегаты.
	/// </summary>
	internal static bool AotCompatible(CompiledProgram program, TargetModel? target, CliOptions options, out string? reason)
	{
		ArgumentNullException.ThrowIfNull(program);
		reason = null;
		if (options.TargetRid is { Length: > 0 } rid &&
			!string.Equals(rid, CurrentRid(), StringComparison.OrdinalIgnoreCase))
		{
			reason = $"NativeAOT доступен только для текущей платформы ({CurrentRid()})";
			return false;
		}
		if (target is { Libs.Count: > 0 } && LinkedAssemblies(program).Length == 0)
		{
			reason = "NativeAOT: внешние DLL не разрешены при сборке";
			return false;
		}

		return StaticHostBindings(program) is not null || TryGenerateBindings(program, out _, out reason);
	}

	internal static bool UsesSkia(CompiledProgram program) =>
		UsedDescriptors(program).Any(pair => pair.Descriptor?.Owner is "kern.image" or "bitmap");

	internal static IEnumerable<(string Key, NativeFunctionDescriptor? Descriptor)> UsedDescriptors(CompiledProgram program)
	{
		var descriptors = new Dictionary<string, NativeFunctionDescriptor>(StringComparer.Ordinal);
		foreach (var descriptor in program.Catalog.Functions)
			if (descriptor.NativeKey is { } key)
				descriptors[key] = descriptor;
		foreach (int index in UsedNativeFunctions(program.Module))
			if (program.Module.FunctionPool[index].NativeKey is { } key)
				yield return (key, descriptors.GetValueOrDefault(key));
	}

	/// <summary>Сохраняем метаданные используемых CLR-типов для поиска по ключу из байткода.</summary>
	private static string? WriteRoots(CompiledProgram program, string scratch)
	{
		var types = new HashSet<Type>();
		foreach (var (key, descriptor) in UsedDescriptors(program))
		{
			if (descriptor is null || !key.StartsWith("dotnet:", StringComparison.Ordinal))
				continue;
			if ((descriptor.Method?.DeclaringType ?? descriptor.Constructor?.DeclaringType) is { } owner)
				types.Add(owner);
			if (descriptor.SelfClrType is { } receiver)
				types.Add(receiver);
		}
		if (types.Count == 0)
			return null;

		var code = new System.Text.StringBuilder("""
			using System.Diagnostics.CodeAnalysis;
			using System.Runtime.CompilerServices;
			internal static class KernAotRoots
			{
			""");
		code.AppendLine();
		foreach (Type type in types)
		{
			string name = System.Text.Json.JsonEncodedText.Encode(type.FullName!).ToString();
			string assembly = System.Text.Json.JsonEncodedText.Encode(type.Assembly.GetName().Name!).ToString();
			code.AppendLine("[DynamicDependency(DynamicallyAccessedMemberTypes.PublicMethods | " +
				"DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicConstructors, " +
				$"\"{name}\", \"{assembly}\")]");
		}
		code.AppendLine("[ModuleInitializer] internal static void Initialize() {} }");
		string path = Path.Combine(scratch, "KernAotRoots.g.cs");
		File.WriteAllText(path, code.ToString());
		return path;
	}

	internal static IEnumerable<int> UsedNativeFunctions(KbcModule module) =>
		DeadFunctionEliminator.ReferencedFunctions(module);

	/// <summary>RID текущей платформы (без вызова `dotnet --info`).</summary>
	private static string CurrentRid()
	{
		string os = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
		string architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture switch
		{
			System.Runtime.InteropServices.Architecture.X64 => "x64",
			System.Runtime.InteropServices.Architecture.X86 => "x86",
			System.Runtime.InteropServices.Architecture.Arm64 => "arm64",
			System.Runtime.InteropServices.Architecture.Arm => "arm",
			_ => "x64",
		};
		return $"{os}-{architecture}";
	}

	/// <summary>Публикация из дерева разработки или явно выбранного каталога репозитория.</summary>
	private static string? FindProject() => FindLocalHost() ?? FindHostIn(Environment.CurrentDirectory);

	// Автовыбор не должен запускать произвольный проект MSBuild из текущего каталога.
	internal static bool PreferStandalone(CliOptions options) =>
		options.Native || (!options.Full && OperatingSystem.IsWindows() && FindLocalHost() is not null);

	internal static string? FindLocalHost() => FindHostIn(AppContext.BaseDirectory);

	private static string? FindHostIn(string? directory)
	{
		while (!string.IsNullOrEmpty(directory))
		{
			string candidate = Path.Combine(directory, "src", "Kern.AppHost", "Kern.AppHost.csproj");
			if (File.Exists(candidate))
				return candidate;
			directory = Path.GetDirectoryName(directory);
		}

		return null;
	}
}
