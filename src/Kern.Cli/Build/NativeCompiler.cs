using System.Diagnostics;
using Kern.Binding.Catalog;
using Kern.Bytecode;
using Kern.Cli.Infrastructure;

namespace Kern.Cli.Build;

/// <summary>
/// <c>kern build --native [--target &lt;rid&gt;]</c>: собирает программу в один исполняемый
/// файл, которому не нужен установленный .NET. Байткод встраивается ресурсом
/// <c>program.kbc</c> в самодостаточный однофайловый хост (VM + std), поэтому программа
/// запускается на Windows/Linux/macOS без SDK и без соседних файлов.
/// </summary>
internal static class NativeCompiler
{
	public static string BuildFile(string source, string? output, CliOptions options, TextWriter stderr)
	{
		CompileResult compiled = SourceCompiler.Compile(source, options.Apply(CompileOptions.Default));
		SourceCompiler.Report(compiled, stderr);
		if (!compiled.Success)
			throw new BuildException("программа не скомпилировалась");

		string name = Path.GetFileNameWithoutExtension(source);
		string temporary = Path.Combine(Path.GetTempPath(), $"kern-native-{Guid.NewGuid():N}", name + ".kbc");
		Directory.CreateDirectory(Path.GetDirectoryName(temporary)!);
		File.WriteAllBytes(temporary, KbcWriter.Write(compiled.Program!.Module));
		try
		{
			string location = output ??
				Path.Combine(Path.GetDirectoryName(Path.GetFullPath(source))!, "dist", "native");
			bool aot = AotCompatible(compiled.Program!, target: null, options, out string? aotReason);
			if (!aot && aotReason is not null)
				stderr.WriteLine($"native: {aotReason}; используется single-file host");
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

	/// <summary>Собрать выбранную app-цель в указанный каталог одним исполняемым файлом.</summary>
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
			bool aot = AotCompatible(result.Compile.Program!, target, options, out string? aotReason);
			if (!aot && aotReason is not null)
				stderr.WriteLine($"native: {aotReason}; используется single-file host");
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

	private static string Publish(
		string bytecode,
		string programName,
		string? output,
		CliOptions options,
		TextWriter stderr,
		CompiledProgram program,
		bool aot)
	{
		string project = FindProject()
			?? throw new BuildException(
				"--native требует исходники kernc (src/Kern.Cli/Kern.Cli.csproj): из установленного архива используйте kernc exe");
		string rid = options.TargetRid ?? CurrentRid();
		string directory = output ??
			Path.Combine(Path.GetDirectoryName(bytecode)!, "native");
		Directory.CreateDirectory(directory);

		string scratch = Path.GetDirectoryName(bytecode)!;
		string publish = Path.Combine(scratch, aot ? "aot" : "single");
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
		if (aot)
		{
			if (WriteRoots(program, scratch) is { } roots)
				start.ArgumentList.Add($"-p:KernAotRoots={roots}");
			start.ArgumentList.Add("-p:PublishAot=true");
			start.ArgumentList.Add("-p:TrimMode=full");
			start.ArgumentList.Add("-p:DebugType=None");
			start.ArgumentList.Add("-p:DebugSymbols=false");
			start.ArgumentList.Add("-p:StripSymbols=true");
		}
		else
		{
			start.ArgumentList.Add("-p:PublishSingleFile=true");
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
				stderr.WriteLine("native: NativeAOT не удался, используем single-file host");
				return Publish(bytecode, programName, output, options, stderr, program, aot: false);
			}

			stderr.WriteLine(stdout.Result);
			stderr.WriteLine(errorText.Result);
			throw new BuildException($"dotnet publish завершился с кодом {process.ExitCode}");
		}

		bool windows = rid.StartsWith("win-", StringComparison.OrdinalIgnoreCase);
		string published = Path.Combine(publish, windows ? "kernc.exe" : "kernc");
		if (!File.Exists(published))
			throw new BuildException($"после публикации не найден хост: {published}");
		string host = Path.Combine(directory, windows ? programName + ".exe" : programName);
		File.Copy(published, host, overwrite: true);
		if (options.Verbose)
			stderr.WriteLine(aot ? "native: NativeAOT" : "native: single-file");
		return host;
	}

	/// <summary>
	/// Можно ли использовать NativeAOT: только текущий RID, без внешних DLL
	/// и generic-нативов (NativeAOT не умеет MakeGenericMethod).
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
		if (target is { Libs.Count: > 0 } || target is { LibPaths.Count: > 0 })
		{
			reason = "NativeAOT не поддерживает внешние Kern.Lib.* DLL";
			return false;
		}

		foreach (var (key, descriptor) in UsedDescriptors(program))
		{
			if (key.StartsWith("dotnet:", StringComparison.Ordinal))
			{
				var member = (System.Reflection.MethodBase?)descriptor?.Method ?? descriptor?.Constructor;
				string? problem = member?.DeclaringType is null ? "нет описания CLR"
					: member.ContainsGenericParameters || descriptor?.SelfClrType?.ContainsGenericParameters == true ? "generic-метод или тип"
					: member.GetParameters().Any(p => typeof(Delegate).IsAssignableFrom(p.ParameterType)) ? "параметр-делегат"
					: null;
				if (problem is not null)
				{
					reason = $"NativeAOT: член use dotnet '{Kern.Vm.Native.NativeKey.Describe(key)}' требует динамического разрешения ({problem})";
					return false;
				}
				continue;
			}
			if (key.StartsWith("kern.reflection", StringComparison.Ordinal) ||
				key.StartsWith("type|", StringComparison.Ordinal))
			{
				reason = "NativeAOT не поддерживает kern.reflection/type";
				return false;
			}
			if (descriptor?.Method?.IsGenericMethodDefinition == true)
			{
				reason = $"NativeAOT не поддерживает generic-натив '{Kern.Vm.Native.NativeKey.Describe(key)}'";
				return false;
			}
		}

		return true;
	}

	private static IEnumerable<(string Key, NativeFunctionDescriptor? Descriptor)> UsedDescriptors(CompiledProgram program)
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

	/// <summary>Индексы нативных функций, реально вызываемых из кода модуля.</summary>
	internal static IEnumerable<int> UsedNativeFunctions(KbcModule module)
	{
		var used = new HashSet<int>();
		foreach (FunctionDef function in module.FunctionPool)
		{
			if ((function.Flags & MemberFlags.Native) != 0 || function.Code.Length == 0)
				continue;
			var offset = 0;
			while (offset < function.Code.Length)
			{
				var op = (OpCode)function.Code[offset];
				int count = OpCodeInfo.OperandCount(op);
				if (op is OpCode.Call or OpCode.CallVirtual or OpCode.CallBase or OpCode.TailCall
					or OpCode.CallGeneric or OpCode.CallVirtualGeneric or OpCode.MakeFunc or OpCode.MakeClosure)
					used.Add(function.Code[offset + 1]);
				offset += 1 + count;
			}
		}

		return used;
	}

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

	/// <summary>Репозиторий разработки: ищем Kern.Cli.csproj от текущего каталога вверх.</summary>
	private static string? FindProject()
	{
		string? directory = AppContext.BaseDirectory;
		while (!string.IsNullOrEmpty(directory))
		{
			string candidate = Path.Combine(directory, "src", "Kern.Cli", "Kern.Cli.csproj");
			if (File.Exists(candidate))
				return candidate;
			directory = Path.GetDirectoryName(directory);
		}

		directory = Environment.CurrentDirectory;
		while (!string.IsNullOrEmpty(directory))
		{
			string candidate = Path.Combine(directory, "src", "Kern.Cli", "Kern.Cli.csproj");
			if (File.Exists(candidate))
				return candidate;
			directory = Path.GetDirectoryName(directory);
		}

		return null;
	}
}
