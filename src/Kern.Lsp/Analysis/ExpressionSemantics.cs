using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Semantics.Modules;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Syntax;

namespace Kern.Lsp.Analysis;

/// <summary>Типы выражений и выбранные перегрузки из привязки текущей версии файла.</summary>
public sealed class ExpressionSemantics(IReadOnlyDictionary<string, SourceOrigins>? origins = null)
{
	private readonly Dictionary<(string Path, int End), (int Length, KernType Type)> _types = [];
	private readonly Dictionary<(string Path, int End), string> _details = [];

	private readonly Dictionary<string, ModuleScope> _scopes = [];
	private readonly Dictionary<(string Path, int End), FunctionSymbol> _calls = [];

	public void AddScope(string path, ModuleScope scope) => _scopes[path] = scope;

	public ModuleScope? Scope(string path) => _scopes.GetValueOrDefault(path);

	public FunctionSymbol? CallEndingAt(string path, int end) => _calls.GetValueOrDefault((path, end));

	public void Add(string path, ExpressionNode syntax, BoundExpression bound)
	{
		var map = origins?.GetValueOrDefault(path);
		var key = (path, map?.End(syntax.Span.End) ?? syntax.Span.End);
		if (bound.Type is not ErrorType &&
			(!_types.TryGetValue(key, out var previous) || syntax.Span.Length >= previous.Length))
			_types[key] = (syntax.Span.Length, bound.Type);

		ExpressionNode target = syntax switch
		{
			CallExpression call => call.Target,
			StructuredCallExpression call => call.Target,
			GenericCallExpression call => call.Target,
			_ => syntax,
		};
		if (target is not (MemberAccessExpression or IdentifierExpression))
			return;
		int targetEnd = map?.End(target.Span.End) ?? target.Span.End;
		if (bound is BoundCallExpression invocation)
			_calls[(path, targetEnd)] = invocation.Function;
		string? detail = bound switch
		{
			BoundCallExpression call when call.Function.IsAccessor && target is MemberAccessExpression member =>
				$"{bound.Type} {member.Member}",
			BoundCallExpression call => $"{call.Function.Signature} -> {call.Type}",
			BoundVariableExpression variable => $"{variable.Type} {variable.Name}",
			BoundFieldExpression field when target is MemberAccessExpression member => $"{field.Type} {member.Member}",
			BoundFieldExpression field => $"{field.Type} {field.Field.Name}",
			BoundFunctionReferenceExpression function => function.Symbol.Signature,
			_ => null,
		};
		if (detail is not null)
			_details[(path, targetEnd)] = detail;
	}

	public KernType? TypeEndingAt(string path, int end) =>
		_types.TryGetValue((path, end), out var entry) ? entry.Type : null;

	public string? DetailEndingAt(string path, int end) => _details.GetValueOrDefault((path, end));
}
