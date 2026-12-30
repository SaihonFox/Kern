using Kern.Binding.Catalog;
using Kern.Bytecode;
using Kern.Compiler.CodeGen;
using Kern.Compiler.Compilation;
using Kern.Cli.Macros;
using Kern.Core.Diagnostics;
using Kern.Core.Text;
using Kern.Runtime.Core;
using Kern.Std;

namespace Kern.Cli.Infrastructure;

/// <summary>
/// Общий шаг компиляции <c>kernc run</c>, <c>build</c> и <c>check</c>: lexer → parser → таблица
/// символов → декларации → импорт нативов → binder → codegen → проверка модуля.
/// Один файл — отдельный модуль с именем файла без расширения; папка проекта — один модуль
/// с именем папки, склеенный из всех файлов через <see cref="SourceBundle"/>.
/// </summary>
internal static class SourceCompiler
{
	public static CompileResult Compile(string path, CompileOptions? options = null)
	{
		string text;
		try
		{
			text = File.ReadAllText(path);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			return new CompileResult { FailureMessage = $"не удалось прочитать {path}: {ex.Message}" };
		}

		// Одиночный файл идёт тем же путём, что и проект: макросы, автоподключение
		// `Kern.Std` и `use dotnet` должны работать одинаково.
		NativeCatalog catalog = NativeCatalog.Scan(typeof(CoreModule).Assembly);
		return CompileFiles([(path, text)], ModuleName(path), catalog, options ?? CompileOptions.Default);
	}

	/// <summary>Компилирует проект по соглашению (см. <see cref="ProjectSources"/>).</summary>
	public static CompileResult Compile(ProjectSources project, CompileOptions? options = null)
	{
		ArgumentNullException.ThrowIfNull(project);

		NativeCatalog catalog = NativeCatalog.Scan(typeof(CoreModule).Assembly);
		return CompileFiles(
			[.. project.Files.Select(file => (file.Path, file.Text))],
			project.Name,
			catalog,
			options ?? CompileOptions.Default);
	}

	/// <summary>
	/// Компилирует произвольный набор файлов как один проект: используется и проектом по
	/// соглашению, и целями <c>build.kern</c> (там набор файлов задаёт цель, а не папка).
	/// <paramref name="moduleName"/> становится именем модуля <c>.kbc</c>.
	/// </summary>
	public static CompileResult CompileFiles(
		IReadOnlyList<(string Path, string Text)> files,
		string moduleName,
		NativeCatalog catalog,
		CompileOptions options,
		IReadOnlyList<KbcModule>? libraries = null,
		bool expandMacros = true,
		IReadOnlyDictionary<string, PackageProvenance>? packages = null)
	{
		ArgumentNullException.ThrowIfNull(files);
		ArgumentNullException.ThrowIfNull(catalog);
		ArgumentNullException.ThrowIfNull(options);

		var macroMessages = new List<string>();
		if (expandMacros)
		{
			MacroExpansion expansion = MacroEngine.Expand(
				files,
				moduleName,
				macroFiles => CompileFiles(macroFiles, moduleName + "_macros", catalog, options, libraries: null, expandMacros: false));
			macroMessages.AddRange(expansion.Messages.Select(message =>
				$"{message.Path}:{message.Line}:{message.Column}: {(message.IsError ? "ошибка KRN1502" : "предупреждение KRN1503")}: {message.Text}"));
			if (expansion.Messages.Any(message => message.IsError))
			{
				return new CompileResult
				{
					ProjectMessages = macroMessages,
					FailureMessage = "макрос завершился ошибкой",
				};
			}

			files = expansion.Files;
		}

		var expandedFiles = files;
		int lintCount = options.Lint ? files.Count : 0;
		files = StdSources.Include(files);

		var projectFiles = files
			.Select((file, index) => new ProjectSourceFile(file.Path, file.Text)
			{
				Lint = index < lintCount,
				Package = packages?.GetValueOrDefault(file.Path),
			})
			.ToList();
		catalog = DotnetImport.Apply(catalog, files.Select(file => file.Text));
		ProjectCompileResult result = ProjectCompiler.Compile(projectFiles, moduleName, catalog);
		var texts = new Dictionary<string, SourceText>(StringComparer.Ordinal);
		foreach (var (path, text) in files)
			texts[path] = new SourceText(text, path);

		var messages = new List<string>();
		messages.AddRange(macroMessages);
		if (options.Verbose)
		{
			foreach (var type in catalog.Types.Where(t => t.SkippedMembers.Count > 0))
			{
				messages.Add($"use dotnet {type.ClrType.FullName}: пропущено сигнатур — {type.SkippedMembers.Count}");
				foreach (var member in type.SkippedMembers)
					messages.Add("  " + member.Description);
			}
		}
		foreach (var diagnostic in result.Diagnostics)
		{
			texts.TryGetValue(diagnostic.Path, out var fileSource);
			messages.AddRange(FormatLines(fileSource, diagnostic.Diagnostic));
		}

		if (result.NativeProblems.Count > 0 || !result.Success || result.Module is null)
		{
			return new CompileResult
			{
				Sources = result.Bundle,
				ProjectMessages = messages,
				ProjectDiagnostics = result.Diagnostics,
				NativeProblems = result.NativeProblems,
			};
		}

		var generated = new CodeGenerator { OptimizeLoops = options.Optimize >= 2 }
			.Generate(result.Module, result.Bundle, result.PackageSources);
		foreach (var diagnostic in generated.Diagnostics)
			messages.AddRange(FormatLines(null, diagnostic));
		if (generated.Diagnostics.Any(diagnostic => diagnostic.IsError))
			return new CompileResult
			{
				Sources = result.Bundle,
				ProjectMessages = messages,
				ProjectDiagnostics = result.Diagnostics,
			};

		if (options.WarningsAsErrors && messages.Any(message => message.Contains("предупреждение", StringComparison.Ordinal)))
			return new CompileResult
			{
				Sources = result.Bundle,
				ProjectMessages = messages,
				ProjectDiagnostics = result.Diagnostics,
				FailureMessage = "включён режим warnings_as_errors: есть предупреждения",
			};

		KbcModule module = generated.Module;
		try
		{
			if (libraries is { Count: > 0 })
				Kern.Cli.Kbc.KbcLinker.Link(module, libraries);
			module = OptimizationPass.Apply(module, options.Optimize, out _);
			ApplyDebugInfo(module, options);
			KbcModuleValidator.Validate(module);
		}
		catch (Exception ex) when (ex is KbcFormatException or InvalidOperationException)
		{
			return new CompileResult
			{
				Sources = result.Bundle,
				ProjectMessages = messages,
				FailureMessage = $"внутренняя ошибка компилятора: {ex.Message}",
			};
		}

		return new CompileResult
		{
			Sources = result.Bundle,
			ExpandedFiles = expandedFiles,
			ProjectMessages = messages,
			Program = new CompiledProgram(module, catalog),
		};
	}

	/// <summary>Компилирует вход команды: файл как есть или проект по соглашению.</summary>
	public static CompileResult Compile(string path, SourceKind kind, CompileOptions? options = null)
	{
		if (kind != SourceKind.Project)
			return Compile(path, options);

		if (!ProjectSources.TryLoad(path, out ProjectSources? project, out string? error))
			return new CompileResult { FailureMessage = error };

		return Compile(project!, options);
	}

	/// <summary>Печатает все диагностики (и предупреждения) в stderr в формате <c>путь:строка:колонка</c>.</summary>
	public static void Report(CompileResult result, TextWriter stderr)
	{
		ArgumentNullException.ThrowIfNull(result);
		ArgumentNullException.ThrowIfNull(stderr);

		if (result.FailureMessage is { } failure)
			stderr.WriteLine($"ошибка: {failure}");

		foreach (string message in result.ProjectMessages)
			stderr.WriteLine(message);

		foreach (Diagnostic diagnostic in result.Diagnostics)
		{
			if (result.Sources is { } bundle)
			{
				foreach (string line in DiagnosticText.FormatLines(diagnostic, bundle))
					stderr.WriteLine(line);
			}
			else
			{
				foreach (string line in FormatLines(result.Source, diagnostic))
					stderr.WriteLine(line);
			}
		}

		foreach (string problem in result.NativeProblems)
			stderr.WriteLine($"ошибка: {problem}");
	}

	private static IReadOnlyList<string> FormatLines(SourceText? source, Diagnostic diagnostic)
	{
		string kind = diagnostic.IsError ? "ошибка" : "предупреждение";
		if (source is null)
		{
			List<string> bare = [$"{kind} {diagnostic.Code}: {diagnostic.Message}"];
			bare.AddRange(diagnostic.Related.Select(note => $"примечание: {note.Message}"));
			return bare;
		}

		(int line, int column) = source.GetLineColumn(diagnostic.Span.Start);
		List<string> lines = [$"{source.Path}:{line}:{column}: {kind} {diagnostic.Code}: {diagnostic.Message}"];
		foreach (DiagnosticNote note in diagnostic.Related)
		{
			(int noteLine, int noteColumn) = source.GetLineColumn(note.Span.Start);
			lines.Add($"{source.Path}:{noteLine}:{noteColumn}: примечание: {note.Message}");
		}
		return lines;
	}

	/// <summary>Без <c>debug_info</c> таблицы строк не попадают в байткод (§7a).</summary>
	private static void ApplyDebugInfo(KbcModule module, CompileOptions options)
	{
		if (options.DebugInfo)
			return;
		foreach (FunctionDef function in module.FunctionPool)
		{
			function.LineTable.Clear();
			function.SourceFile = null;
		}
	}

	/// <summary>Имя модуля для одного файла: имя файла без расширения (пустое — «main»).</summary>
	private static string ModuleName(string path)
	{
		string name = Path.GetFileNameWithoutExtension(path);
		return string.IsNullOrWhiteSpace(name) ? "main" : name;
	}
}
