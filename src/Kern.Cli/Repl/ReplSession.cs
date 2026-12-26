using System.Text;
using Kern.Binding.Catalog;
using Kern.Binding.Formatting;
using Kern.Binding.Resolution;
using Kern.Cli.Infrastructure;
using Kern.Cli.Macros;
using Kern.Compiler.Syntax;
using Kern.Runtime.Core;
using Kern.Vm.Execution;

namespace Kern.Cli.Repl;

/// <summary>Объявления и присваивания воспроизводятся перед очередным вводом.</summary>
internal sealed class ReplSession
{
	private const string MainPath = "repl.kern";
	private const string ExpressionHeader = "fun __repl() -> object {";
	private const string StatementHeader = "fun __repl() {";

	private readonly NativeCatalog _catalog = NativeCatalog.Scan(typeof(CoreModule).Assembly);
	private readonly List<string> _declarations = [];
	private readonly List<string> _imports = [];
	private readonly List<string> _macros = [];
	private readonly List<string> _state = [];

	public bool Evaluate(string line, TextWriter output, TextWriter error)
	{
		ArgumentNullException.ThrowIfNull(line);
		string text = line.Trim();
		if (text.Length == 0)
			return true;

		var parsed = Parser.Parse(text);
		if (!parsed.Diagnostics.Any(diagnostic => diagnostic.IsError))
		{
			if (parsed.Tree.Declarations.OfType<FunctionDeclaration>().Any(function =>
				function.DeclaredAttributes.Any(attribute => attribute.Name == "macro")))
				return Add(_macros, text, error);
			if (parsed.Tree.Declarations is { Count: > 0 } declarations &&
				declarations.All(declaration => declaration is UseDeclaration))
				return Add(_imports, text, error);
			if (parsed.Tree.Project is not null || parsed.Tree.Declarations.Any(declaration => declaration is not GlobalFieldDeclaration))
				return Add(_declarations, text, error);
		}

		string statement = StatementHeader + "\n" + text + "\n}";
		var syntax = Parser.Parse(statement);
		var entry = syntax.Tree.Declarations.OfType<FunctionDeclaration>().FirstOrDefault();
		if (!syntax.Diagnostics.Any(diagnostic => diagnostic.IsError) &&
			entry?.Body.Statements is { Count: > 0 } inputStatements &&
			inputStatements.All(statement => statement is LocalDeclarationStatement or AssignmentStatement or TupleDeclarationStatement))
			return Add(_state, text, error, execute: true);

		// В теле функции самостоятельный loop разбирается как оператор. Скобки
		// дают сначала попробовать форму выражения, сохраняя обычный запасной путь.
		bool loop = entry?.Body.Statements is [LoopStatement { Source.Kind: LoopExpressionKind.Iteration }];
		MacroExpansion expanded = Expand(loop ? $"({text}\n)" : text);
		if (!ReportExpansion(expanded, error))
			return false;

		CompileResult expression = Compile(expanded.Files);
		if (expression.Success)
			return Run(expression.Program!, output, error, printValue: true);

		if (loop)
			expanded = Expand(text);
		var files = expanded.Files.Select(file => file.Path == MainPath
			? (file.Path, StatementVersion(file.Text)) : file).ToArray();
		CompileResult statements = Compile(files);
		if (statements.Success)
			return Run(statements.Program!, output, error, printValue: false);

		SourceCompiler.Report(expression, error);
		return false;
	}

	private bool Add(List<string> destination, string text, TextWriter error, bool execute = false)
	{
		destination.Add(text);
		bool success = false;
		try
		{
			MacroExpansion expanded = Expand("0");
			if (!ReportExpansion(expanded, error))
				return false;
			CompileResult compiled = Compile(expanded.Files);
			if (!compiled.Success)
			{
				SourceCompiler.Report(compiled, error);
				return false;
			}
			success = !execute || Run(compiled.Program!, TextWriter.Null, error, printValue: false);
			return success;
		}
		finally
		{
			if (!success)
				destination.RemoveAt(destination.Count - 1);
		}
	}

	private MacroExpansion Expand(string body)
	{
		var program = new StringBuilder();
		foreach (string import in _imports)
			program.AppendLine(import);
		foreach (string declaration in _declarations)
			program.AppendLine(declaration);
		program.AppendLine(ExpressionHeader);
		foreach (string state in _state)
			program.AppendLine(state);
		program.AppendLine(body).AppendLine("}");

		var files = new List<(string Path, string Text)> { (MainPath, program.ToString()) };
		if (_macros.Count > 0)
			files.Add(("repl_macros.kern", string.Join("\n", _imports.Concat(_macros))));
		return MacroEngine.Expand(files, "repl",
			sources => SourceCompiler.CompileFiles(sources, "repl_macros", _catalog, CompileOptions.Default,
				expandMacros: false));
	}

	private CompileResult Compile(IReadOnlyList<(string Path, string Text)> files) =>
		SourceCompiler.CompileFiles(files, "repl", _catalog, CompileOptions.Default, expandMacros: false);

	private static string StatementVersion(string source)
	{
		var entry = Parser.Parse(source).Tree.Declarations.OfType<FunctionDeclaration>()
			.LastOrDefault(function => function.Name == "__repl");
		if (entry is null || !source.AsSpan(entry.Span.Start).StartsWith(ExpressionHeader, StringComparison.Ordinal))
			return source;

		int position = entry.Span.Start;
		return string.Concat(source.AsSpan(0, position), StatementHeader, source.AsSpan(position + ExpressionHeader.Length));
	}

	private static bool ReportExpansion(MacroExpansion expansion, TextWriter error)
	{
		foreach (MacroMessage message in expansion.Messages)
		{
			string severity = message.IsError ? "ошибка KRN1502" : "предупреждение KRN1503";
			error.WriteLine($"{message.Path}:{message.Line}:{message.Column}: {severity}: {message.Text}");
		}
		return !expansion.Messages.Any(message => message.IsError);
	}

	private static bool Run(CompiledProgram compiled, TextWriter output, TextWriter error, bool printValue)
	{
		try
		{
			var interpreter = new Interpreter(compiled.Module, new NativeResolver(compiled.Catalog));
			var value = interpreter.Run("__repl", []);
			if (printValue)
				output.WriteLine(KernFormat.Value(value));
			return true;
		}
		catch (KernPanic failure)
		{
			error.WriteLine($"ошибка выполнения: {failure.Message}");
			return false;
		}
	}
}
