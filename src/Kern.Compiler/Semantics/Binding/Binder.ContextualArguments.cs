using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Overloads;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private (
		List<BoundExpression> Bound,
		List<CallArgument> Calls,
		Dictionary<CallArgument, BoundExpression> ByCallArgument) BindArguments(
		IReadOnlyList<CallArgumentNode> arguments,
		IReadOnlyList<FunctionSymbol> candidates,
		KernType? receiver,
		IReadOnlyList<KernType>? explicitTypes,
		IReadOnlySet<FunctionSymbol>? preferred = null,
		string? nativeMember = null)
	{
		var bound = new List<BoundExpression>(arguments.Count);
		var calls = new List<CallArgument>(arguments.Count);
		var map = new Dictionary<CallArgument, BoundExpression>(ReferenceEqualityComparer.Instance);
		List<int>? deferred = null;
		foreach (var argument in arguments)
		{
			// Сначала собираем все типы, доступные без контекста. Тело лямбды
			// связывается один раз, когда известна сигнатура выбранной перегрузки.
			var value = argument.Value;
			while (value is ParenthesizedExpression parenthesized)
				value = parenthesized.Expression;
			if (value is LambdaExpression lambda && lambda.Parameters.Any(p => p.Type is null))
			{
				var parameters = lambda.Parameters.Select(p => p.Type is null
					? ErrorType.Instance : _resolver.Resolve(p.Type, _typeScope)).ToArray();
				var result = lambda.ReturnType is null ? PrimitiveType.Void : _resolver.Resolve(lambda.ReturnType, _typeScope);
				var shape = new FunctionType(parameters, CallResultTypeForAsync(lambda.IsAsync, result));
				(deferred ??= []).Add(calls.Count);
				calls.Add(new CallArgument(shape, argument.Name) { Span = argument.Span, ValueSpan = argument.Value.Span, IsLambdaShape = true });
				bound.Add(new BoundErrorExpression(argument.Span));
				continue;
			}

			var expression = BindExpression(argument.Value);
			var constant = (expression as BoundLiteralExpression)?.Numeric;
			var callArgument = new CallArgument(expression.Type, argument.Name, constant) { Span = argument.Span, ValueSpan = argument.Value.Span };
			bound.Add(expression);
			calls.Add(callArgument);
			map[callArgument] = expression;
		}

		if (deferred is not null)
		{
			var call = new CallArguments(calls, receiver, explicitTypes);
			var resolution = OverloadResolver.Resolve(candidates, call, this, preferred);
			foreach (var index in deferred)
			{
				var argument = arguments[index];
				KernType? hint = resolution.ArgumentTypes.ElementAtOrDefault(index);
				if (receiver is BuiltinGenericType builtin && nativeMember is not null && arguments.Count == 1)
				{
					// У нативных коллекций мост принимает object вместо типа функции.
					if (builtin.BuiltinKind is BuiltinGenericKind.List or BuiltinGenericKind.Array &&
						nativeMember is "map" or "filter")
						hint = new FunctionType([builtin.Arguments[0]], ((FunctionType)calls[index].Type).ReturnType);
					else if (BuiltinMemberSignatures.ElementParameterType(builtin, nativeMember) is FunctionType callback)
						hint = callback;
				}
				var expression = BindExpression(argument.Value, hint);
				calls[index] = new CallArgument(expression.Type, argument.Name) { Span = argument.Span, ValueSpan = argument.Value.Span };
				bound[index] = expression;
				map[calls[index]] = expression;
			}
		}

		return (bound, calls, map);
	}
}
