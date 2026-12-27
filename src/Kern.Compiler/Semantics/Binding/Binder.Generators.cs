using Kern.Compiler.Semantics.Binding.Flow;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	// Как явный next: счётчик сдвигается и при пропуске элемента.
	private static BoundStatement SkipUnless(BoundExpression test, BoundStatement increment)
	{
		var span = test.Span;
		var skip = new BoundBlockExpression([increment, new BoundNextStatement(span)], null, false, PrimitiveType.Void, span);
		var failed = new BoundUnaryExpression("!", test, PrimitiveType.Bool, span);
		return new BoundExpressionStatement(new BoundIfExpression(failed, skip, null, PrimitiveType.Void, span), span);
	}

	private BoundExpression BindDictionaryLoop(LoopExpression loop, CollectionEntryNode entry,
		List<BoundStatement> statements, List<BoundStatement> prefix, BoundExpression condition, BoundStatement increment)
	{
		PushLoopContext(loop.Label, increment);
		BoundExpression key, value;
		try
		{
			key = BindExpression(entry.Key);
			value = BindExpression(entry.Value);
		}
		finally
		{
			_loopContexts.Pop();
		}
		if (IsError(key.Type) || IsError(value.Type))
			return new BoundErrorExpression(entry.Span);
		if (!DictionaryKeyRules.IsHashable(key.Type))
		{
			Report("KRN2101", DictionaryKeyRules.Message(key.Type), entry.Key.Span);
			return new BoundErrorExpression(entry.Span);
		}
		if (IsVoid(value.Type))
		{
			Report("KRN2102", "Значение словаря не может иметь тип void", entry.Value.Span);
			return new BoundErrorExpression(entry.Span);
		}

		var type = new BuiltinGenericType(BuiltinGenericKind.Dict, [key.Type, value.Type]);
		var result = DeclareLocal($"#dict{_nextSlot}", type, false, loop.Span);
		DeclareFlow(result, true, type);
		statements.Add(new BoundLocalDeclaration(result.Name, result.Slot, type,
			new BoundDictionaryLiteral([], type, loop.Span), false, loop.Span));
		var reference = Variable(result, loop.Span);
		prefix.Add(new BoundIndexStore(reference, key, value, entry.Span));
		prefix.Add(increment);
		statements.Add(new BoundLoopStatement(condition, new BoundBlock(prefix, null, true, entry.Span),
			false, false, loop.Span) { Label = loop.Label?.Name });
		return new BoundBlockExpression(statements, reference, true, type, loop.Span);
	}

	/// <summary>
	/// Итерационный loop-выражение: результат — <c>list</c> значений тела
	/// (<c>list&lt;i32&gt; squares = loop i32 i in 1..5 i ** 2</c>, spec §3).
	/// </summary>
	private BoundExpression BindIterationLoopExpression(LoopExpression loop)
	{
		var previousScope = _scope;
		_scope = new BoundScope(previousScope);
		try
		{
			var statements = new List<BoundStatement>();
			if (!TryBindIteration(loop, statements, out var element, out _, out var condition, out var increment, out var iterationPrefix))
				return new BoundErrorExpression(loop.Span);

			var assignments = BindIterationVariables(loop, element, loop.Span, increment, fresh: true);
			if (assignments is null)
				return new BoundErrorExpression(loop.Span);
			iterationPrefix.AddRange(assignments);

			var afterLoop = _flow.Clone();
			afterLoop.ClearNarrowing();
			var body = loop.Body;
			var filter = loop.Filter;
			if (body is IfExpression { Else: null } conditional)
			{
				filter = conditional.Condition;
				body = conditional.Then;
			}
			var test = filter is null ? null : BindCondition(filter, "Фильтр loop");
			if (test is not null)
				iterationPrefix.Add(SkipUnless(test, increment));
			if (LintSource is not null && loop.Iterable is IdentifierExpression id && previousScope.Lookup(id.Name) is { } collection)
				(_lintLoops ??= [])[loop.Span] = collection.Slot;
			if (body is CollectionEntryNode entry)
			{
				if (test is not null)
					ApplyConditionFacts(_flow, test, whenTrue: true);
				var result = BindDictionaryLoop(loop, entry, statements, iterationPrefix, condition, increment);
				_flow = afterLoop;
				return result;
			}
			var loopBody = BindLoopBodyWithFlow(test, body, loop.Label, increment, out var breaks);

			if (loopBody.Value is null || IsVoid(loopBody.Value.Type))
			{
				// Тело без значения (spec §3: «результат — list значений тела либо void»):
				// цикл остаётся оператором, а выражение имеет тип void. Это нужно ветвям
				// `match`/`if` в позиции оператора (`Ok(rows) => loop … println(…)`).
				var voidBody = new List<BoundStatement>(iterationPrefix.Count + loopBody.Statements.Count + 2);
				voidBody.AddRange(iterationPrefix);
				voidBody.AddRange(loopBody.Statements);
				voidBody.Add(increment);
				statements.Add(new BoundLoopStatement(
					condition,
					new BoundBlock(voidBody, null, loopBody.FallsThrough, loopBody.Span),
					IsDoWhile: false,
					IsInfinite: false,
					loop.Span)
				{
					Label = loop.Label?.Name
				});
				_flow = breaks.Count > 0 ? FlowState.Join(breaks) : afterLoop;
				return new BoundBlockExpression(statements, null, FallsThrough: true, PrimitiveType.Void, loop.Span);
			}

			var valueType = loopBody.Value.Type;
			var listType = new BuiltinGenericType(BuiltinGenericKind.List, [valueType]);
			var list = DeclareLocal($"#list{_nextSlot}", listType, false, loop.Span);
			DeclareFlow(list, true, listType);
			statements.Add(new BoundLocalDeclaration(
				list.Name,
				list.Slot,
				listType,
				new BoundCollectionLiteral([], listType, loop.Span),
				false,
				loop.Span));

			var bodyStatements = new List<BoundStatement>(iterationPrefix.Count + loopBody.Statements.Count + 1);
			bodyStatements.AddRange(iterationPrefix);
			bodyStatements.AddRange(loopBody.Statements);
			var bodyBlock = new BoundBlock(bodyStatements, loopBody.Value, loopBody.FallsThrough, loopBody.Span);

			var expression = new BoundLoopExpression(condition, bodyBlock, false, false, listType, loop.Span)
			{
				ListSlot = list.Slot,
				Increment = increment,
				Label = loop.Label?.Name
			};
			_flow = breaks.Count > 0 ? FlowState.Join(breaks) : afterLoop;
			return new BoundBlockExpression(statements, expression, FallsThrough: true, listType, loop.Span);
		}
		finally
		{
			_scope = previousScope;
		}
	}
}
