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
	private sealed record DeriveModule(Lazy<CompileResult> Program, string Name);
	private static readonly Lazy<Dictionary<string, DeriveModule>> Standard = new(LoadDerives);

	private static Dictionary<string, DeriveModule> LoadDerives()
	{
		var result = new Dictionary<string, DeriveModule>(StringComparer.Ordinal);
		var assembly = typeof(StdSources).Assembly;
		foreach (string path in assembly.GetManifestResourceNames().Where(p => p.StartsWith("derive/", StringComparison.Ordinal)))
		{
			using var reader = new StreamReader(assembly.GetManifestResourceStream(path)!);
			string source = reader.ReadToEnd();
			var program = new Lazy<CompileResult>(() => SourceCompiler.CompileFiles(
				[(path, source)], "kern_derive", NativeCatalog.Scan(typeof(CoreModule).Assembly),
				CompileOptions.Default, expandMacros: false));
			foreach (var fn in Parser.Parse(source).Tree.Declarations.OfType<FunctionDeclaration>())
				if (fn.Accessibility == Accessibility.Public && fn.DeclaredAttributes.Any(a => a.Name == "macro"))
					result.Add(fn.Name, new DeriveModule(program, fn.Name));
		}
		return result;
	}

	internal static MacroExpansion ExpandStandard(
		IReadOnlyList<(string Path, string Text)> files,
		Action<string, IReadOnlyList<MacroSourceEdit>>? sourceEdits = null)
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
			var imports = new Dictionary<string, DeriveModule>(StringComparer.Ordinal);
			foreach (var use in declarations.OfType<UseDeclaration>().Where(u => u.Path == "kern.derive"))
			{
				if (!ConditionalCompilation.IsIncluded(use)) continue;
				var (line, column) = LineColumn(text, use.Span.Start);
				void Error(string message) => messages.Add(new(path, line, column, true, message));
				if (!use.IsWildcard && use.ImportItems.Count == 0)
					Error("Укажите протоколы в use kern.derive[...] или используйте use kern.derive.*");
				foreach (string item in use.IsWildcard ? Standard.Value.Keys.AsEnumerable() : use.ImportItems)
				{
					var names = item.Split('=');
					if (!Standard.Value.TryGetValue(names[^1], out var exported))
						Error($"В kern.derive нет протокола '{names[^1]}'. Доступны {string.Join(", ", Standard.Value.Keys.Order())}");
					else if (!imports.TryAdd(names[0], exported) && imports[names[0]] != exported)
						Error($"Имя '{names[0]}' уже занято другим протоколом");
				}
				edits.Add((use.Span.Start, use.Span.Length, ""));
			}
			foreach (var decl in declarations)
			{
				IReadOnlyList<AttributeNode> attrs = decl switch
				{
					TypeDeclaration { IsStatic: false, DeclaredUnionVariants.Count: 0 } type => type.DeclaredAttributes,
					UnitDeclaration unit => unit.DeclaredAttributes,
					_ => []
				};
				if (!ConditionalCompilation.IsIncluded(attrs) || !attrs.Any(a => a.Name == "derive")) continue;
				var info = BuildDeclaration(text, decl, instanceOnly: true);
				var seen = new HashSet<string>();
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
						if (open < 0 || !entry.EndsWith(')') || string.IsNullOrWhiteSpace(entry[(open + 1)..^1]) || entry[..open].Trim() != "derive")
						{
							kept.Add(entry);
							continue;
						}
						var remaining = new List<string>();
						foreach (string raw in SplitArguments(entry[(open + 1)..^1]))
						{
							string name = raw.Trim();
							int paren = name.IndexOf('(');
							string protocol = paren < 0 ? name : name[..paren].Trim();
							if (!imports.TryGetValue(protocol, out var module) ||
								(paren >= 0 && !name.EndsWith(')')))
							{
								remaining.Add(name);
								continue;
							}
							changed = true;
							var compiled = module.Program.Value;
							if (!compiled.Success || !seen.Add(module.Name + (paren < 0 ? "" : name[paren..])))
							{
								var (line, column) = LineColumn(text, start);
								string error = compiled.Success ? $"KRN2106: повтор протокола '{name}'" :
									string.Join("\n", compiled.ProjectMessages.Append(compiled.FailureMessage));
								messages.Add(new(path, line, column, true, error));
								continue;
							}
							var program = compiled.Program!;
							if (!contexts.TryGetValue(compiled, out var context))
							{
								context = (new Interpreter(program.Module, new NativeResolver(program.Catalog)),
									CollectDefinitions(program.Module));
								contexts.Add(compiled, context);
							}
							Invoke(context.Macros[module.Name], info,
								paren < 0 ? [] : SplitArguments(name[(paren + 1)..^1]).Select(s => s.Trim()).ToArray(),
								text, path, decl.Span.Start, context.Vm, members, tops, messages);
						}
						if (remaining.Count > 0) kept.Add("derive(" + string.Join(", ", remaining) + ")");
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
