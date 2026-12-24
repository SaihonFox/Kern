using Kern.Binding.Catalog;
using Kern.Binding.Resolution;
using Kern.Cli.Infrastructure;
using Kern.Compiler.Semantics.Attributes;
using Kern.Compiler.Syntax;
using Kern.Runtime.Core;
using Kern.Std;
using Kern.Vm.Execution;

namespace Kern.Cli.Macros;

internal static partial class MacroEngine
{
	// Компилируем только встроенные ресурсы. Проект не может подменить исходники
	// или передать библиотеке свой каталог нативных функций.
	private sealed record MacroExport(Lazy<CompileResult> Program, string Name);
	private static readonly Lazy<Dictionary<string, MacroExport>> Standard = new(() => LoadExports("derive/protocols"));
	private static readonly Lazy<Dictionary<string, MacroExport>> Attributes = new(() => LoadExports("derive"));

	private static Dictionary<string, MacroExport> LoadExports(string folder)
	{
		var result = new Dictionary<string, MacroExport>(StringComparer.Ordinal);
		var assembly = typeof(StdSources).Assembly;
		foreach (string path in assembly.GetManifestResourceNames())
		{
			// Импорт .* не захватывает вложенные пространства имён.
			if (path.LastIndexOf('/') != folder.Length || !path.StartsWith(folder, StringComparison.Ordinal))
				continue;
			using var reader = new StreamReader(assembly.GetManifestResourceStream(path)!);
			string source = reader.ReadToEnd();
			var program = new Lazy<CompileResult>(() => SourceCompiler.CompileFiles(
				[(path, source)], "kern_" + folder.Replace('/', '_'), NativeCatalog.Scan(typeof(CoreModule).Assembly),
				CompileOptions.Default, expandMacros: false));
			foreach (var fn in Parser.Parse(source).Tree.Declarations.OfType<FunctionDeclaration>())
				if (fn.Accessibility == Accessibility.Public && fn.DeclaredAttributes.Any(a => a.Name == "macro"))
					result.Add(fn.Name, new MacroExport(program, fn.Name));
		}
		return result;
	}

	internal static MacroExpansion ExpandStandard(
		IReadOnlyList<(string Path, string Text)> files,
		Action<string, IReadOnlyList<MacroSourceEdit>>? sourceEdits = null) =>
		ExpandImported(files, [], sourceEdits);

	private static MacroExpansion ExpandImported(
		IReadOnlyList<(string Path, string Text)> files,
		Dictionary<string, (MacroDefinition Macro, Interpreter Vm)> project,
		Action<string, IReadOnlyList<MacroSourceEdit>>? sourceEdits)
	{
		if (!files.Any(f => f.Text.Contains("derive", StringComparison.Ordinal)))
			return new(files, []);
		var messages = new List<MacroMessage>();
		var result = new List<(string, string)>();
		var contexts = new Dictionary<CompileResult, (Interpreter Vm, Dictionary<string, MacroDefinition> Macros)>();
		foreach (var (path, text) in files)
		{
			var edits = new List<(int Start, int Length, string Replacement)>();
			var members = new Dictionary<int, List<string>>();
			var tops = new List<string>();
			var declarations = Parser.Parse(text).Tree.Declarations;
			var imports = new Dictionary<string, MacroExport>(StringComparer.Ordinal);
			var attributes = new Dictionary<string, MacroExport>(StringComparer.Ordinal);
			foreach (var use in declarations.OfType<UseDeclaration>().Where(u => u.Path is "kern.derive.protocols" or "kern.derive"))
			{
				if (!ConditionalCompilation.IsIncluded(use)) continue;
				var exports = use.Path == "kern.derive" ? Attributes.Value : Standard.Value;
				var target = use.Path == "kern.derive" ? attributes : imports;
				var (line, column) = LineColumn(text, use.Span.Start);
				void Error(string message) => messages.Add(new(path, line, column, true, message));
				if (!use.IsWildcard && use.ImportItems.Count == 0)
					Error($"Укажите имена в use {use.Path}[...] или используйте use {use.Path}.*");
				foreach (string item in use.IsWildcard ? exports.Keys.AsEnumerable() : use.ImportItems)
				{
					var names = item.Split('=');
					if (!exports.TryGetValue(names[^1], out var exported))
						Error($"В {use.Path} нет экспорта '{names[^1]}'. Доступны {string.Join(", ", exports.Keys.Order())}");
					else if (!target.TryAdd(names[0], exported) && target[names[0]] != exported)
						Error($"Имя '{names[0]}' уже занято другим импортом");
				}
				edits.Add((use.Span.Start, use.Span.Length, ""));
			}
			foreach (var decl in declarations)
			{
				var attrs = ConditionalCompilation.AttributesOf(decl);
				if (!ConditionalCompilation.IsIncluded(attrs) || !attrs.Any(a => attributes.ContainsKey(a.Name))) continue;
				if (decl is not (TypeDeclaration { IsStatic: false, DeclaredUnionVariants.Count: 0 } or UnitDeclaration))
				{
					foreach (var invalid in attrs.Where(a => attributes.ContainsKey(a.Name)))
					{
						var (line, column) = LineColumn(text, invalid.Span.Start);
						messages.Add(new(path, line, column, true, $"KRN2101: #[{invalid.Name}] — атрибут допустим только у type или unit"));
					}
					continue;
				}
				var info = BuildDeclaration(text, decl, instanceOnly: true);
				var seen = new HashSet<string>();
				string[] Run(MacroExport module, string[] arguments, int start)
				{
					var compiled = module.Program.Value;
					if (!compiled.Success)
					{
						var (line, column) = LineColumn(text, start);
						messages.Add(new(path, line, column, true, string.Join("\n", compiled.ProjectMessages.Append(compiled.FailureMessage))));
						return [];
					}
					if (!contexts.TryGetValue(compiled, out var context))
					{
						var program = compiled.Program!;
						context = (new Interpreter(program.Module, new NativeResolver(program.Catalog)), CollectDefinitions(program.Module));
						contexts.Add(compiled, context);
					}
					return Invoke(context.Macros[module.Name], info, arguments, text, path, decl.Span.Start, context.Vm, members, tops, messages);
				}
				foreach (var attr in attrs.Where(a => text.AsSpan(a.Span.Start).StartsWith("#[")))
				{
					int start = attr.Span.Start;
					int end = FindClosing(text, start + 1, '[', ']');
					if (end < 0) continue;
					var kept = new List<string>();
					bool changed = false;
					foreach (string item in SplitArguments(text[(start + 2)..end]))
					{
						string entry = item.Trim();
						int open = entry.IndexOf('(');
						string attributeName = open < 0 ? entry : entry[..open].Trim();
						if (!attributes.TryGetValue(attributeName, out var dispatcher))
						{
							kept.Add(entry);
							continue;
						}
						changed = true;
						string[] args = open >= 0 && entry.EndsWith(')') ? [.. SplitArguments(entry[(open + 1)..^1])] : [];
						foreach (string name in Run(dispatcher, args, start))
						{
							int paren = name.IndexOf('(');
							string protocol = paren < 0 ? name : name[..paren].Trim();
							var (line, column) = LineColumn(text, start);
							imports.TryGetValue(protocol, out var module);
							string key = (module?.Name ?? protocol) + (paren < 0 ? "" : name[paren..]);
							if (!seen.Add(key))
							{
								messages.Add(new(path, line, column, true, $"KRN2106: повтор протокола '{name}'"));
								continue;
							}
							string[] parameters = paren >= 0 && name.EndsWith(')')
								? [.. SplitArguments(name[(paren + 1)..^1]).Select(s => s.Trim())] : [];
							if (project.TryGetValue(protocol, out var local))
								Invoke(local.Macro, info, parameters, text, path, decl.Span.Start, local.Vm, members, tops, messages);
							else if (module is not null)
								Run(module, parameters, start);
							else
								messages.Add(new(path, line, column, true, $"Протокол '{protocol}' не найден. Проверьте use kern.derive.protocols[...] или объявление #[macro]"));
						}
					}
					if (changed)
						edits.Add((start, end - start + 1, kept.Count == 0 ? "" : "#[" + string.Join(", ", kept) + "]"));
				}
				if (members.TryGetValue(decl.Span.Start, out var generated) && generated.Count > 0)
				{
					string body = "\n" + string.Join("\n", generated) + "\n";
					int end = decl.Span.End;
					edits.Add(text[end - 1] == '}' ? (end - 1, 0, body) : (end, 0, " {" + body + "}"));
				}
			}
			if (tops.Count > 0) edits.Add((text.Length, 0, "\n" + string.Join("\n", tops) + "\n"));
			if (edits.Count > 0)
				sourceEdits?.Invoke(path, [.. edits.Select(e => new MacroSourceEdit(e.Start, e.Length, e.Replacement, []))]);
			result.Add((path, Apply(text, edits)));
		}
		return new(result, messages);
	}
}
