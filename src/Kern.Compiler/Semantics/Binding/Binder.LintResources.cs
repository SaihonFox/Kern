using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private Dictionary<FunctionSymbol, BoundLambdaExpression>? _lintWorkers;

	private void RememberWorker(CallExpression syntax, BoundCallExpression call)
	{
		if (call.Function.IsNative && syntax.Target is MemberAccessExpression
			{ Target: IdentifierExpression { Name: "thread" }, Member: "spawn" or "spawn_with" })
			foreach (var lambda in call.Arguments.OfType<BoundLambdaExpression>())
				(_lintWorkers ??= [])[lambda.Symbol] = lambda;
	}

	private sealed class LintEffects
	{
		public bool Joins;
		public HashSet<int> CaptureReads { get; } = [];
		public HashSet<int> Resizes { get; } = [];
		public HashSet<int> Writes { get; } = [];
		public HashSet<int> Closes { get; } = [];
		public HashSet<int> Uses { get; } = [];
	}

	// Неотрицательные номера — слоты локальных объектов, отрицательные — захваты.
	private sealed class LintResources
	{
		public Dictionary<int, int> Roots { get; private set; } = [];
		public Dictionary<int, BoundLocalDeclaration> Open { get; private set; } = [];
		public HashSet<int> Closed { get; private set; } = [];
		public HashSet<(int Handle, int Slot, int Root, string Name)> Readers { get; private set; } = [];
		public bool Guarded;

		public int? Root(BoundExpression? expression) => expression switch
		{
			BoundCaptureExpression c => ~c.Index,
			BoundVariableExpression v when Roots.TryGetValue(v.Slot, out var root) => root,
			BoundConversionExpression c => Root(c.Operand),
			BoundReferenceArgumentExpression r => Root(r.Operand),
			_ => null
		};

		public LintResources Fork() => new()
		{
			Roots = new(Roots),
			Open = new(Open),
			Closed = [.. Closed],
			Readers = [.. Readers],
			Guarded = Guarded
		};

		public void Merge(LintResources other)
		{
			foreach (var pair in Roots.ToArray())
				if (!other.Roots.TryGetValue(pair.Key, out int root) || pair.Value != root)
					Roots.Remove(pair.Key);
			Readers.UnionWith(other.Readers);
			Closed.IntersectWith(other.Closed);
			// Для утечки достаточно одного пути, для повторного использования
			// после закрытия требуется доказательство на каждом пути.
			foreach (var pair in other.Open)
				Open.TryAdd(pair.Key, pair.Value);
		}
	}

	private void LintFunctions(List<BoundFunction> functions)
	{
		Dictionary<FunctionSymbol, BoundFunction> bodies = [];
		foreach (var function in functions)
			bodies[function.Symbol] = function;
		if (_lintLambdas is not null)
			foreach (var pair in _lintLambdas)
				bodies[pair.Key] = pair.Value;
		Dictionary<FunctionSymbol, LintEffects> effects = [];
		foreach (var function in bodies.Values)
		{
			LintWrites(function);
			Analyze(function, 0);
		}

		LintEffects Analyze(BoundFunction function, int depth)
		{
			if (effects.TryGetValue(function.Symbol, out var cached))
				return cached;
			// Рекурсивное ребро не доказывает, что ресурс закрыт.
			effects[function.Symbol] = new();
			var result = LintFunctionEffects(function, call =>
				depth < 64 && !call.Virtual && bodies.TryGetValue(call.Function, out var callee)
					&& !callee.IsGenerator && !callee.Symbol.IsAsync ? Analyze(callee, depth + 1) : null,
				lambda => depth < 64 ? Analyze(lambda.Function, depth + 1) : null);
			return effects[function.Symbol] = result;
		}
	}

	private LintEffects LintFunctionEffects(BoundFunction function, Func<BoundCallExpression, LintEffects?> lookup,
		Func<BoundLambdaExpression, LintEffects?> workerEffects)
	{
		var result = new LintEffects();
		Stack<int> iterating = new();
		var state = new LintResources();
		Dictionary<int, int> parameters = [];
		int receiverOffset = function.Parameters is [{ Symbol.Name: "$" }, ..] ? 1 : 0;
		for (int i = 0; i < function.Parameters.Count; i++)
		{
			int slot = function.Parameters[i].Slot;
			state.Roots[slot] = slot;
			parameters[slot] = i - receiverOffset;
		}
		var worker = _lintWorkers?.GetValueOrDefault(function.Symbol);
		bool earlyReturn = false;
		Visit(function.Body.Statements, state);
		if (function.Body.Statements.Count == 0)
			Eval(function.Body.Value, state);
		if (function.Body.Value is { } returned && state.Root(returned) is int returnedRoot)
			state.Open.Remove(returnedRoot);
		if (!earlyReturn)
			foreach (var slot in state.Closed)
				if (parameters.TryGetValue(slot, out int index))
					result.Closes.Add(index);
		foreach (var local in state.Open.Values)
			LintWarning("KRN2622", $"Поток '{local.Name}' может остаться открытым. Используйте use или close().", local.Span);
		return result;

		void Visit(IReadOnlyList<BoundStatement> statements, LintResources facts)
		{
			bool outerGuard = facts.Guarded;
			List<int>? disposals = null;
			foreach (var statement in statements)
			{
				switch (statement)
				{
					case BoundUseStatement use:
						Eval(use.Initializer, facts);
						if (use.Initializer is BoundCallExpression { Function.IsNative: true, Function.Name: "guard" or "write" } guard &&
							(worker is null || facts.Root(guard.Receiver) is < 0))
							facts.Guarded = true;
						if (facts.Root(use.Initializer) is int borrowed)
						{
							facts.Roots[use.Slot] = borrowed;
							(disposals ??= []).Add(borrowed);
						}
						break;
					case BoundLocalDeclaration { Initializer: { } init } local:
						Eval(init, facts);
						facts.Roots[local.Slot] = facts.Root(init) ?? local.Slot;
						if (init is BoundCallExpression spawn && _lintWorkers is not null)
						{
							foreach (var lambda in spawn.Arguments.OfType<BoundLambdaExpression>())
							{
								if (!_lintWorkers.ContainsKey(lambda.Symbol) || workerEffects(lambda) is not { } child)
									continue;
								foreach (int index in child.CaptureReads)
									if (index < lambda.Captures.Count && lambda.Captures[index].Source is BoundCellReferenceExpression cell)
										facts.Readers.Add((local.Slot, cell.Slot, facts.Roots.GetValueOrDefault(cell.Slot, cell.Slot), lambda.Captures[index].Name));
							}
						}
						if (local.Type is ClassType { Symbol.Name: "streamreader" or "streamwriter" } &&
							init is BoundCallExpression { Function.IsNative: true } or BoundObjectCreationExpression)
							facts.Open[local.Slot] = local;
						break;
					case BoundAssignment assignment:
						Eval(assignment.Value, facts);
						CheckReaders(facts, assignment.Slot, assignment.Span, reassign: true);
						if (facts.Root(assignment.Value) is int root)
							facts.Roots[assignment.Slot] = root;
						else
							facts.Roots.Remove(assignment.Slot);
						break;
					case BoundCapturedAssignment write:
						Eval(write.Value, facts);
						Mutation(~write.CaptureIndex, facts, write.Span);
						break;
					case BoundIndexStore store:
						Eval(store.Target, facts);
						Eval(store.Value, facts);
						if (store.Target.Type is BuiltinGenericType { BuiltinKind: BuiltinGenericKind.List or BuiltinGenericKind.Dict or BuiltinGenericKind.Array })
							Mutation(facts.Root(store.Target), facts, store.Span);
						break;
					case BoundFieldAssignment field:
						Eval(field.Value, facts);
						Mutation(facts.Root(field.Receiver), facts, field.Span);
						if (facts.Root(field.Value) is int escaped)
							facts.Open.Remove(escaped);
						break;
					case BoundExpressionStatement e:
						Eval(e.Expression, facts);
						break;
					case BoundDiscardStatement discard:
						Eval(discard.Value, facts);
						break;
					case BoundBlock block:
						Visit(block.Statements, facts);
						break;
					case BoundLoopStatement loop:
						Iteration(loop.Span, loop.Condition, loop.Body, facts);
						break;
					case BoundReturn ret:
						Eval(ret.Expression, facts);
						if (facts.Root(ret.Expression) is int transferred)
							facts.Open.Remove(transferred);
						earlyReturn = true;
						break;
				}
			}
			if (disposals is not null)
				foreach (int root in disposals)
					Close(root, facts);
			facts.Guarded = outerGuard;
		}

		void Iteration(TextSpan span, BoundExpression? condition, BoundBlock body, LintResources facts)
		{
			Eval(condition, facts);
			var iterated = facts.Fork();
			int? collection = _lintLoops is not null && _lintLoops.TryGetValue(span, out int slot)
				&& facts.Roots.TryGetValue(slot, out int iteratedRoot) ? iteratedRoot : null;
			if (collection.HasValue)
				iterating.Push(collection.Value);
			Visit(body.Statements, iterated);
			if (collection.HasValue)
				iterating.Pop();
			facts.Merge(iterated);
		}

		void Resize(int root, BoundCallExpression call)
		{
			if (parameters.TryGetValue(root, out int index))
				result.Resizes.Add(index);
			if (iterating.Contains(root))
				LintWarning("KRN2602", $"Вызов '{call.Function.Name}' может изменить размер коллекции во время обхода.", call.Span);
		}

		void CheckReaders(LintResources facts, int slot, TextSpan span, bool reassign)
		{
			if (facts.Guarded)
				return;
			foreach (var reader in facts.Readers)
				if ((reassign ? reader.Slot : reader.Root) == slot)
					LintWarning("KRN2613", $"Запись в '{reader.Name}' может совпасть с чтением в другом потоке до join().", span);
		}

		void Mutation(int? root, LintResources facts, TextSpan span)
		{
			if (facts.Guarded || root is not int slot)
				return;
			CheckReaders(facts, slot, span, reassign: false);
			if (parameters.TryGetValue(slot, out int parameter))
				result.Writes.Add(parameter);
			if (worker is not null && slot < 0 && ~slot < worker.Captures.Count)
				LintWarning("KRN2613", $"Поток изменяет захваченную переменную '{worker.Captures[~slot].Name}'. Проверьте синхронизацию.", span);
		}

		static void Close(int root, LintResources facts)
		{
			facts.Open.Remove(root);
			facts.Closed.Add(root);
		}

		void Use(int root, LintResources facts, TextSpan span)
		{
			if (parameters.TryGetValue(root, out int index))
				result.Uses.Add(index);
			if (facts.Closed.Contains(root))
				LintWarning("KRN2621", "Повторное использование закрытого потока.", span);
		}

		void Eval(BoundExpression? expression, LintResources facts)
		{
			switch (expression)
			{
				case BoundCaptureExpression capture when worker is not null && !facts.Guarded:
					result.CaptureReads.Add(capture.Index);
					break;
				case BoundIndexExpression index:
					Eval(index.Target, facts);
					Eval(index.Index, facts);
					break;
				case BoundFieldExpression field:
					Eval(field.Receiver, facts);
					break;
				case BoundTruthinessExpression presence:
					Eval(presence.Operand, facts);
					break;
				case BoundTypeTestExpression test:
					Eval(test.Operand, facts);
					break;
				case BoundUnaryExpression unary:
					Eval(unary.Operand, facts);
					break;
				case BoundNonNullExpression assertion:
					Eval(assertion.Operand, facts);
					break;
				case BoundAwaitExpression awaited:
					Eval(awaited.Operand, facts);
					break;
				case BoundElvisExpression elvis:
					Eval(elvis.Left, facts);
					var fallback = facts.Fork();
					Eval(elvis.Right, fallback);
					facts.Merge(fallback);
					break;
				case BoundCallExpression call:
					Eval(call.Receiver, facts);
					foreach (var arg in call.Arguments)
						Eval(arg, facts);
					Call(call, facts);
					break;
				case BoundConversionExpression conversion:
					Eval(conversion.Operand, facts);
					break;
				case BoundBinaryExpression binary:
					Eval(binary.Left, facts);
					if (binary.Operator is "&&" or "||" or "?:")
					{
						var right = facts.Fork();
						Eval(binary.Right, right);
						facts.Merge(right);
					}
					else
						Eval(binary.Right, facts);
					break;
				case BoundIfExpression branch:
					Eval(branch.Condition, facts);
					var alternative = facts.Fork();
					Eval(branch.Then, facts);
					Eval(branch.Else, alternative);
					facts.Merge(alternative);
					break;
				case BoundBlockExpression block:
					Visit(block.Statements, facts);
					if (block.Value is BoundLoopExpression generator)
						Eval(generator, facts);
					break;
				case BoundLoopExpression loop:
					Iteration(loop.Span, loop.Condition, loop.Body, facts);
					break;
				case BoundMatchExpression match:
					Eval(match.Target, facts);
					foreach (var arm in match.Arms)
					{
						var path = facts.Fork();
						Eval(arm.Guard, path);
						Eval(arm.Body, path);
						facts.Merge(path);
					}
					break;
			}
		}

		void Call(BoundCallExpression call, LintResources facts)
		{
			var summary = lookup(call);
			if (call is { Function.IsNative: true, Function.Name: "join" } || summary?.Joins == true)
			{
				result.Joins = true;
				if (facts.Guarded)
					LintWarning("KRN2620", "Ожидание потока при удержании блокировки может вызвать взаимную блокировку.", call.Span);
			}
			if (call.Function.IsNative && facts.Root(call.Receiver) is int receiver)
			{
				if (call.Function.Name == "join")
					facts.Readers.RemoveWhere(reader => reader.Handle == receiver);
				if (call.Receiver?.Type is ClassType { Symbol.Name: "streamreader" or "streamwriter" })
				{
					if (call.Function.Name is "close" or "dispose")
						Close(receiver, facts);
					else
						Use(receiver, facts, call.Span);
				}
				if (call.Receiver?.Type is BuiltinGenericType { BuiltinKind: BuiltinGenericKind.List or BuiltinGenericKind.Dict } &&
					call.Function.Name is "add" or "insert" or "pop" or "remove" or "clear" or "remove_at")
				{
					Resize(receiver, call);
					Mutation(receiver, facts, call.Span);
				}
			}
			for (int i = call.Receiver is null ? 0 : -1; i < call.Arguments.Count; ++i)
			{
				var argument = i < 0 ? call.Receiver : call.Arguments[i];
				if (facts.Root(argument) is not int root)
					continue;
				if (summary?.Uses.Contains(i) == true)
					Use(root, facts, call.Span);
				if (summary?.Closes.Contains(i) == true)
					Close(root, facts);
				if (summary?.Resizes.Contains(i) == true)
					Resize(root, call);
				if (summary?.Writes.Contains(i) == true)
					Mutation(root, facts, call.Span);
				if (summary is null && i >= 0)
					facts.Open.Remove(root);
				if (argument is BoundReferenceArgumentExpression { Mutable: true, Operand: BoundVariableExpression variable })
					facts.Roots.Remove(variable.Slot);
			}
		}
	}
}
