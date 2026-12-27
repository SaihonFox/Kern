using Kern.Binding.Catalog;
using Kern.Compiler.Semantics.Modules;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using Kern.Compiler.Compilation;
using Kern.Compiler.Lexing;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;
using Kern.Lsp.Protocol;
using Kern.Lsp.Features;

namespace Kern.Lsp.Analysis;

/// <summary>Ссылки на символы проекта по результатам привязки отдельных модулей.</summary>
public sealed partial class SourceReferences
{
	private sealed record Occurrence(string Path, TextSpan Span, object Symbol, bool Declaration);
	private sealed record Local(FunctionSymbol Function, int Slot);
	private readonly record struct GeneratedSite(string Path, int Anchor, int Token, bool Declaration);
	private readonly Dictionary<string, Document> _files;
	private readonly IReadOnlyList<ProjectSourceFile> _sources;
	private readonly NativeCatalog _catalog;
	private readonly IReadOnlyDictionary<string, SourceOrigins>? _origins;
	private readonly Func<IReadOnlyList<ProjectSourceFile>, NativeCatalog, ExpandedSources>? _expandSources;
	private readonly List<(GeneratedSite Site, object Symbol)> _generatedUses = [];
	private readonly HashSet<object> _ambiguousSymbols = new(ReferenceEqualityComparer.Instance);
	private readonly HashSet<(string Path, int Start)> _ambiguousLocations = [];
	private readonly Dictionary<string, Document> _moduleDocuments = [];
	private readonly Dictionary<(string Path, int Start), Occurrence> _locations = [];
	private readonly Dictionary<Local, string> _variableDetails = [];
	private readonly Dictionary<string, ModuleSymbol> _modules = [];
	private readonly Dictionary<object, PropertySymbol> _accessors = new(ReferenceEqualityComparer.Instance);
	private readonly List<(Document File, UseDeclaration Use)> _imports = [];
	private bool _importsResolved;

	public SourceReferences(IReadOnlyList<ProjectSourceFile> files, NativeCatalog catalog,
		IReadOnlyDictionary<string, SourceOrigins>? origins = null, IReadOnlyList<ProjectSourceFile>? originals = null,
		Func<IReadOnlyList<ProjectSourceFile>, NativeCatalog, ExpandedSources>? expandSources = null)
	{
		_sources = originals ?? files;
		_catalog = catalog;
		_origins = origins;
		_expandSources = expandSources;
		var originalTexts = originals?.ToDictionary(file => file.RelativePath, file => file.Text);
		_files = files.Where(file => Path.GetFileName(file.RelativePath) != "build_prelude.kern" &&
			!file.RelativePath.StartsWith(".kern-lsp-kbc/", StringComparison.Ordinal))
			.ToDictionary(file => file.RelativePath, file => new Document(file,
				originalTexts?.GetValueOrDefault(file.RelativePath), origins?.GetValueOrDefault(file.RelativePath)));
	}

	public void AddModule(string path, BoundModule module)
	{
		if (!_files.TryGetValue(path, out Document? file))
			return;
		_modules[module.Symbol.Name] = module.Symbol;
		_moduleDocuments[module.Symbol.Name] = file;
		_imports.AddRange(module.Symbol.Uses.Select(use => (file, use)));
		foreach (var field in module.Symbol.Globals.Values)
			DeclareField(field);
		foreach (var type in module.Symbol.Types.Values.Where(type => type.Declaration is not null))
		{
			Add(file, type, type.Name, type.Declaration!.Span, true);
			foreach (var field in type.Members.Fields.Where(field => !field.IsBackingField))
				DeclareField(field);
			foreach (var property in type.Members.Properties)
				DeclareProperty(property);
		}
		foreach (var group in module.Symbol.Extensions.Values)
			foreach (var property in group.Properties)
				DeclareProperty(property);

		foreach (var function in module.Functions)
		{
			if (function.Symbol.Declaration is FunctionDeclaration declaration)
				Add(file, function.Symbol, function.Symbol.Name, declaration.Span, true,
					min: declaration.ExtensionReceiver?.Span.End ?? declaration.Span.Start);
			VisitFunction(file, function, []);
		}

		void DeclareField(FieldSymbol field)
		{
			if (field.Declaration is { } decl)
				Add(file, field, field.Name, decl.Span, true, min: decl is FieldMemberNode f ? f.Type.Span.End : decl.Span.Start);
		}

		void DeclareProperty(PropertySymbol property)
		{
			if (property.Declaration is not { } decl)
				return;
			Add(file, property, property.Name, decl.Span, true);
			foreach (object? accessor in new object?[] { property.Getter, property.Setter, property.Init, property.BackingField })
				if (accessor is not null)
					_accessors[accessor] = property;
		}
	}

	private void VisitFunction(Document file, BoundFunction function, IReadOnlyList<(object? Key, string Name)> captures)
	{
		var parameterFields = new Dictionary<int, FieldSymbol>();
		foreach (var parameter in function.Parameters)
		{
			var local = new Local(function.Symbol, parameter.Slot);
			_variableDetails[local] = $"{parameter.Symbol.Type} {parameter.Symbol.Name}";
			object symbol = local;
			if (parameter.Symbol.Field is { Declaration: null } field)
			{
				parameterFields.Add(parameter.Slot, field);
				symbol = field;
			}
			Add(file, symbol, parameter.Symbol.Name, parameter.Symbol.Span, true);
		}
		var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
		Walk(function.Body);
		foreach (var field in function.Initializers)
			Walk(field.Value);
		Walk(function.Chain);
		foreach (var call in function.BaseCalls)
			Walk(call);

		void Walk(object? node)
		{
			if (node is null || !visited.Add(node))
				return;
			switch (node)
			{
				case BoundObjectCreationExpression creation: Member(creation.TypeSymbol, creation.TypeSymbol.Name, creation.Span); break;
				case BoundLambdaExpression lambda:
					var nested = lambda.Captures.Select(capture => (capture.Source switch
					{
						BoundCellReferenceExpression cell => LocalSymbol(cell.Slot),
						BoundVariableExpression variable => LocalSymbol(variable.Slot),
						BoundCaptureExpression outer when outer.Index < captures.Count => captures[outer.Index].Key,
						_ => null
					}, capture.Name)).ToList();
					VisitFunction(file, lambda.Function, nested);
					return;
				case BoundLocalDeclaration local:
					DeclareLocal(local.Slot, local.Name, local.Type, local.Span);
					foreach (var binding in local.DeclaredBindings)
						DeclareLocal(binding.Slot, binding.Name, local.Type, local.Span);
					break;
				case BoundStringCapture item when item.Name != "_":
					DeclareLocal(item.Slot, item.Name, item.Value.Type is NullableType parsed ? parsed.Underlying : item.Value.Type, item.Value.Span);
					break;
				case BoundBindingPattern pattern: LocalUse(pattern.Slot, pattern.Name, pattern.Span, true); break;
				case BoundVariableExpression variable: LocalUse(variable.Slot, variable.Name, variable.Span); break;
				case BoundAssignment write: LocalUse(write.Slot, write.Name, write.Span); break;
				case BoundUseStatement use: DeclareLocal(use.Slot, use.Name, use.Type, use.Span); break;
				case BoundLocalStoreRoot root: LocalUse(root.Slot, root.Name, root.Span); break;
				case BoundCaptureExpression capture: CaptureUse(capture.Index, capture.Span); break;
				case BoundCapturedAssignment write: CaptureUse(write.CaptureIndex, write.Span); break;
				case BoundCallExpression call:
					Member(call.Function, call.Function.Name, call.Span, call.Receiver?.Span.End);
					break;
				case BoundFunctionReferenceExpression reference: Member(reference.Symbol, reference.Symbol.Name, reference.Span); break;
				case BoundWithAssignment update:
					for (int i = 0; i < update.Path.Count; i++)
					{
						var token = update.Names[i];
						// В сокращении name: переход ведёт к переменной, задающей значение.
						if (token.Span == update.Value.Span)
							continue;
						var part = update.Path[i];
						Member((object?)part.Property ?? part.Field!, token.Text, token.Span);
					}
					break;
				case BoundFieldExpression field: Member(field.Field, field.Field.Name, field.Span, field.Receiver?.Span.End); break;
				case BoundFieldAssignment field: Member(field.Field, field.Field.Name, field.Span, field.Receiver?.Span.End); break;
				case BoundStaticFieldStoreRoot field: Member(field.Field, field.Field.Name, field.Span); break;
				case BoundFieldStoreLink field: Member(field.Field, field.Field.Name, field.Span, last: true); break;
				case BoundPropertyStoreLink property: Member(property.Property, property.MemberName, property.Span, last: true); break;
				case BoundStaticPropertyStoreRoot property: Member(property.Property, property.Property.Name, property.Span); break;
			}
			foreach (var child in Children(node))
				Walk(child);
		}

		object LocalSymbol(int slot) =>
			parameterFields.TryGetValue(slot, out var field) ? field : new Local(function.Symbol, slot);

		void DeclareLocal(int slot, string name, KernType type, TextSpan span)
		{
			if (type is not ErrorType && !name.StartsWith('#'))
				_variableDetails[new Local(function.Symbol, slot)] = $"{type} {name}";
			LocalUse(slot, name, span, true);
		}

		void LocalUse(int slot, string name, TextSpan span, bool declaration = false) =>
			Add(file, LocalSymbol(slot), name, span, declaration);

		void CaptureUse(int index, TextSpan span)
		{
			if (index < captures.Count && captures[index].Key is { } key)
				Add(file, key, captures[index].Name, span);
		}

		void Member(object symbol, string name, TextSpan span, int? start = null, bool last = false)
		{
			if (_accessors.TryGetValue(symbol, out var property))
			{
				symbol = property;
				name = property.Name;
			}
			Add(file, symbol, name, span, min: start, last: last);
		}
	}

	private static readonly ConcurrentDictionary<Type, PropertyInfo[]> ChildProperties = new();

	private static IEnumerable<object> Children(object node)
	{
		// Только узлы привязанного дерева и их контейнеры. Символы образуют циклический граф.
		foreach (var property in ChildProperties.GetOrAdd(node.GetType(), type => type.GetProperties()
			.Where(property =>
			{
				var child = property.PropertyType;
				if (child.IsGenericType && typeof(IEnumerable).IsAssignableFrom(child))
					child = child.GetGenericArguments()[0];
				return child.Namespace == type.Namespace && child != typeof(string);
			}).ToArray()))
		{
			if (property.GetValue(node) is IEnumerable list)
			{
				foreach (object item in list)
					yield return item;
			}
			else if (property.GetValue(node) is { } item)
				yield return item;
		}
	}

	private void Add(Document file, object symbol, string name, TextSpan span, bool declaration = false,
		int? min = null, bool last = false)
	{
		Token? selected = null;
		foreach (var token in file.TokensIn(span, min))
		{
			if (token.Kind != TokenKind.Identifier || token.Text != name)
				continue;
			selected = token;
			if (!last)
				break;
		}
		if (selected is { } found)
		{
			var spanInSource = found.Span;
			var generated = file.GeneratedAt(found.Span.Start);
			if (generated is { } site)
				_generatedUses.Add((new GeneratedSite(file.Path, site.Anchor, site.Token, declaration), symbol));

			if (_origins?.GetValueOrDefault(file.Path) is { } map)
			{
				if (!map.IsOriginal(found.Span))
					return;
				spanInSource = map.Map(found.Span);
			}

			var key = (file.Path, spanInSource.Start);
			var location = new Occurrence(file.Path, spanInSource, symbol, declaration);
			if (!_locations.TryAdd(key, location) && generated is not null &&
				_locations.TryGetValue(key, out Occurrence? previous) && !Same(previous.Symbol, symbol))
			{
				_ambiguousSymbols.Add(previous.Symbol);
				_ambiguousSymbols.Add(symbol);
				_ambiguousLocations.Add(key);
			}
		}
	}

	private Occurrence? At(string path, int offset)
	{
		if (!_importsResolved)
		{
			_importsResolved = true;
			var (scopes, _) = ModuleResolver.Resolve([.. _modules.Values]);
			foreach (var (module, file) in _moduleDocuments)
			{
				var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
				VisitTypeUses(Parser.Parse(file.Text).Tree);
				void VisitTypeUses(object syntax)
				{
					if (!seen.Add(syntax))
						return;
					if (syntax is NamedTypeSyntax named && scopes[module].FindType(named.Name) is { Declaration: not null } type)
						Add(file, type, named.Name, named.Span);
					foreach (object child in Children(syntax))
						VisitTypeUses(child);
				}
			}
			foreach (var (file, use) in _imports)
			{
				if (!_modules.TryGetValue(use.Path, out var module))
					continue;
				var open = file.TokensIn(use.Span).FirstOrDefault(token => token.Kind == TokenKind.LeftBracket);
				foreach (string name in use.ImportItems)
				{
					object? symbol = (object?)module.FindType(name) ?? module.FindGlobal(name);
					var functions = module.GetFunctions(name);
					if (functions.Count == 1)
						symbol = functions[0];
					if (symbol is not null)
						Add(file, symbol, name, use.Span, min: open.Span.End);
				}
			}
		}
		if (!_files.TryGetValue(path, out var document))
			return null;
		var token = document.TokenAt(offset);
		if (_origins?.ContainsKey(path) != true)
			return token is { } found ? _locations.GetValueOrDefault((path, found.Span.Start)) : null;
		var occurrence = _locations.Values.FirstOrDefault(item => item.Path == path && item.Span.Start <= offset && offset < item.Span.End);
		return occurrence is not null && !_ambiguousLocations.Contains((path, occurrence.Span.Start)) ? occurrence : null;
	}

	public object? Definition(string path, int offset, Func<string, string> uri)
	{
		var use = At(path, offset);
		return use is null ? null : _locations.Values
			.Where(item => item.Declaration && Same(item.Symbol, use.Symbol))
			.Select(item => Location(item, uri)).FirstOrDefault();
	}

	public string? HoverDetail(string path, int offset) => At(path, offset)?.Symbol switch
	{
		Local local => _variableDetails.GetValueOrDefault(local),
		FieldSymbol field => $"{field.Type} {field.Name}",
		PropertySymbol property => $"{property.Type} {property.Name}",
		FunctionSymbol { IsAccessor: false } function => CallableDisplay.Signature(function),
		_ => null,
	};

	public object[] References(string path, int offset, bool includeDeclaration, Func<string, string> uri)
	{
		var use = At(path, offset);
		return use is null ? [] : _locations.Values
			.Where(item => Same(item.Symbol, use.Symbol) && (includeDeclaration || !item.Declaration))
			.Where(item => !_ambiguousLocations.Contains((item.Path, item.Span.Start)))
			.Select(item => Location(item, uri)).ToArray();
	}

	public object? Prepare(string path, int offset)
	{
		var use = At(path, offset);
		return use is not null && CanRename(use.Symbol)
			? Range(use) : null;
	}

	public object Rename(string path, int offset, string replacement, Func<string, string> uri)
	{
		var tokens = Lexer.Lex(replacement).Tokens;
		if (tokens.Count != 2 || tokens[0].Kind != TokenKind.Identifier || tokens[0].Text != replacement)
			throw new LspException(-32602, "новое имя должно быть идентификатором Kern");
		var use = At(path, offset);
		if (use is null || !CanRename(use.Symbol))
			throw new LspException(-32602, "объявление символа недоступно для переименования");
		var occurrences = _locations.Values.Where(item => Same(item.Symbol, use.Symbol)).ToArray();
		ValidateRename(occurrences, replacement);
		var changes = occurrences
			.GroupBy(item => uri(item.Path)).ToDictionary(group => group.Key, group =>
				group.Select(item => new { range = Range(item), newText = replacement }).ToArray());
		return new { changes };
	}

	private bool HasAmbiguousOrigin(object symbol) => _ambiguousSymbols.Any(candidate => Same(candidate, symbol));

	private bool CanRename(object symbol) => !HasAmbiguousOrigin(symbol) &&
		_locations.Values.Any(item => item.Declaration && Same(item.Symbol, symbol));

	private static bool Same(object left, object right) => ReferenceEquals(left, right) || left is Local local && local.Equals(right);

	private object Location(Occurrence item, Func<string, string> uri) => new { uri = uri(item.Path), range = Range(item) };

	private object Range(Occurrence item) => _files[item.Path].Map.Range(item.Span.Start, item.Span.Length);

	private sealed class Document
	{
		public string Path { get; }
		public string Text { get; }
		public TextMap Map { get; }
		private readonly IReadOnlyList<Token> _tokens;
		private readonly Dictionary<int, (int Anchor, int Token)> _generated = [];

		public Document(ProjectSourceFile file, string? original, SourceOrigins? origins)
		{
			Path = file.RelativePath;
			Text = file.Text;
			Map = new TextMap(original ?? file.Text);
			_tokens = EditorTokens.Lex(file.Text);
			if (origins is null)
				return;

			var ordinals = new Dictionary<int, int>();
			foreach (Token token in _tokens)
			{
				if (origins.GeneratedAnchor(token.Span.Start) is not int anchor)
					continue;
				int ordinal = ordinals.GetValueOrDefault(anchor);
				_generated.Add(token.Span.Start, (anchor, ordinal));
				ordinals[anchor] = ordinal + 1;
			}
		}

		public (int Anchor, int Token)? GeneratedAt(int offset) =>
			_generated.TryGetValue(offset, out var item) ? item : null;

		private int First(int offset)
		{
			int low = 0, high = _tokens.Count;
			while (low < high)
			{
				int middle = low + (high - low) / 2;
				if (_tokens[middle].Span.End <= offset)
					low = middle + 1;
				else
					high = middle;
			}
			return low;
		}

		public Token? TokenAt(int offset)
		{
			int index = First(offset);
			return index < _tokens.Count && _tokens[index].Span.Start <= offset ? _tokens[index] : null;
		}

		public IEnumerable<Token> TokensIn(TextSpan span, int? min = null)
		{
			for (int index = First(System.Math.Max(span.Start, min ?? span.Start)); index < _tokens.Count; index++)
			{
				Token token = _tokens[index];
				if (token.Span.End > span.End || token.Kind == TokenKind.EndOfFile)
					break;
				yield return token;
			}
		}
	}
}
