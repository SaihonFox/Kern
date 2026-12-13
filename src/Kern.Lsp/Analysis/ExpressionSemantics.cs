using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Semantics.Modules;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;
using Kern.Lsp.Features;

namespace Kern.Lsp.Analysis;

/// <summary>Типы выражений и выбранные перегрузки из привязки текущей версии файла.</summary>
public sealed class ExpressionSemantics(IReadOnlyDictionary<string, SourceOrigins>? origins = null)
{
	private readonly Dictionary<(string Path, int End), (int Length, KernType Type)> _types = [];
	private readonly Dictionary<(string Path, int End), string> _details = [];

	private readonly Dictionary<string, ModuleScope> _scopes = [];
	private readonly Dictionary<(string Path, int End), FunctionSymbol> _calls = [];
	private readonly Dictionary<string, SortedDictionary<int, ParameterHint>> _parameterHints = [];

	public void AddScope(string path, ModuleScope scope) => _scopes[path] = scope;

	public ModuleScope? Scope(string path) => _scopes.GetValueOrDefault(path);

	public FunctionSymbol? CallEndingAt(string path, int end) => _calls.GetValueOrDefault((path, end));

	internal IEnumerable<ParameterHint> ParameterHints(string path) =>
		_parameterHints.TryGetValue(path, out var hints) ? hints.Values : [];

	public void Add(string path, ExpressionNode syntax, BoundExpression bound)
	{
		var map = origins?.GetValueOrDefault(path);
		var callable = bound switch
		{
			BoundCallExpression call => call.Function,
			BoundObjectCreationExpression instance => instance.Constructor,
			_ => null,
		};
		if (callable is not null)
			RecordParameterHints(path, syntax, callable.Parameters, map);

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
		if (callable is not null)
			_calls[(path, targetEnd)] = callable;
		string? detail = bound switch
		{
			BoundCallExpression call when call.Function.IsAccessor && target is MemberAccessExpression member =>
				$"{bound.Type} {member.Member}",
			BoundCallExpression call => CallableDisplay.Signature(call.Function, result: call.Type),
			BoundObjectCreationExpression instance => CallableDisplay.Signature(instance.Constructor, result: instance.Type),
			BoundVariableExpression variable => $"{variable.Type} {variable.Name}",
			BoundFieldExpression field when target is MemberAccessExpression member => $"{field.Type} {member.Member}",
			BoundFieldExpression field => $"{field.Type} {field.Field.Name}",
			BoundFunctionReferenceExpression function => CallableDisplay.Signature(function.Symbol),
			BoundTypeOfExpression when syntax is GenericCallExpression or StructuredCallExpression =>
				"typeof<T>() -> type",
			BoundVariableNameExpression => "nameof(variable) -> str",
			BoundNameOfExpression => "nameof<T>() -> str",
			BoundTypeOfValueExpression => "typeof(object value) -> type",
			_ => null,
		};
		if (detail is not null)
			_details[(path, targetEnd)] = detail;
	}

	private void RecordParameterHints(string path, ExpressionNode syntax, IReadOnlyList<ParameterSymbol> parameters,
		SourceOrigins? map)
	{
		IEnumerable<(TextSpan Span, ExpressionNode Value)> arguments = syntax switch
		{
			CallExpression call => call.Arguments.Select(argument => (argument.Span, argument)),
			GenericCallExpression call => call.Arguments.Select(argument => (argument.Span, argument)),
			StructuredCallExpression call => call.Arguments.TakeWhile(argument => argument.Name is null)
				.Select(argument => (argument.Span, argument.Value)),
			_ => [],
		};

		foreach (var ((span, value), parameter) in arguments.Zip(parameters))
		{
			if (string.IsNullOrEmpty(parameter.Name) ||
				value is IdentifierExpression identifier && identifier.Name == parameter.Name ||
				map is not null && !map.IsOriginal(new TextSpan(span.Start, 1)))
				continue;
			if (!_parameterHints.TryGetValue(path, out var hints))
				_parameterHints.Add(path, hints = []);
			int offset = map?.Start(span.Start) ?? span.Start;
			hints.TryAdd(offset, new ParameterHint(offset, parameter.Name, map?.Map(syntax.Span) ?? syntax.Span));
		}
	}

	public KernType? TypeEndingAt(string path, int end) =>
		_types.TryGetValue((path, end), out var entry) ? entry.Type : null;

	public string? DetailEndingAt(string path, int end) => _details.GetValueOrDefault((path, end));
}
