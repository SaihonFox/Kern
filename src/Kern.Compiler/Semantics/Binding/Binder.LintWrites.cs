using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private Dictionary<BoundAssignment, TextSpan>? _lintStores;
	private Dictionary<FunctionSymbol, BoundFunction>? _lintLambdas;

	private bool LintIsNil(BoundExpression value) => UnwrapRangeBound(value) switch
	{
		BoundNilExpression => true,
		BoundVariableExpression variable => _flow.IsKnownNil(variable.Slot),
		_ => false
	};

	private void ForgetMutableNil(BoundExpression expression)
	{
		if (expression is BoundLambdaExpression lambda)
			(_lintLambdas ??= [])[lambda.Symbol] = lambda.Function;
		if (expression is not BoundCallExpression call ||
			call.Arguments.Any(a => a is BoundReferenceArgumentExpression { Mutable: true }) ||
			_current?.Parameters.Any(p => p.Passing == ParameterPassing.Ref) == true)
		{
			_flow.ForgetNil();
			return;
		}
		if (_boxedByFrame.TryGetValue(_frame, out var captured))
			foreach (var slot in captured)
				_flow.ForgetNil(slot);
	}

	// В обратном проходе множество содержит слоты, которые на каждом пути
	// обязательно перезаписываются до чтения. На развилке берём пересечение.
	private void LintWrites(BoundFunction function)
	{
		HashSet<int> escaped = [.. function.BoxedSlots];
		foreach (var parameter in function.Parameters)
			if (parameter.Symbol.Passing != ParameterPassing.Value)
				escaped.Add(parameter.Slot);
		Visit(function.Body.Statements, []);

		void Visit(IReadOnlyList<BoundStatement> statements, HashSet<int> killed)
		{
			for (int i = statements.Count - 1; i >= 0; --i)
			{
				switch (statements[i])
				{
					case BoundAssignment assignment when _lintStores?.TryGetValue(assignment, out var target) == true:
						if (killed.Contains(assignment.Slot) && !escaped.Contains(assignment.Slot))
							ReportWrite(assignment, target);
						killed.Add(assignment.Slot);
						Read(assignment.Value, killed);
						break;
					case BoundLocalDeclaration { DeclaredBindings.Count: 0 } local:
						if (killed.Remove(local.Slot) && !escaped.Contains(local.Slot) &&
							local.Initializer is BoundLiteralExpression or BoundVariableExpression)
							LintWarning("KRN2609", $"Значение '{local.Name}' перезаписывается до чтения.", local.Span);
						if (local.Initializer is { } init)
							Read(init, killed);
						break;
					case BoundExpressionStatement expression:
						Read(expression.Expression, killed);
						break;
					case BoundBlock block:
						Visit(block.Statements, killed);
						break;
					case BoundLoopStatement loop:
						// Цикл может не выполниться, а следующая итерация — прочитать запись.
						killed.Clear();
						Visit(loop.Body.Statements, []);
						break;
					default:
						killed.Clear();
						break;
				}
			}
		}

		void Read(BoundExpression value, HashSet<int> killed)
		{
			switch (value)
			{
				case BoundLiteralExpression or BoundNilExpression or BoundNoneExpression:
					break;
				case BoundVariableExpression variable:
					killed.Remove(variable.Slot);
					break;
				case BoundCallExpression call:
					// Незахваченный локальный слот доступен функции только через её аргументы.
					for (int i = call.Arguments.Count - 1; i >= 0; --i)
						Read(call.Arguments[i], killed);
					if (call.Receiver is { } receiver)
						Read(receiver, killed);
					break;
				case BoundReferenceArgumentExpression reference:
					Read(reference.Operand, killed);
					break;
				case BoundConversionExpression conversion:
					Read(conversion.Operand, killed);
					break;
				case BoundTruthinessExpression presence:
					Read(presence.Operand, killed);
					break;
				case BoundUnaryExpression unary:
					Read(unary.Operand, killed);
					break;
				case BoundBinaryExpression { Operator: "&&" or "||" } logical:
					HashSet<int> taken = [.. killed];
					Read(logical.Right, taken);
					killed.IntersectWith(taken);
					Read(logical.Left, killed);
					break;
				case BoundIfExpression branch:
					HashSet<int> alternative = [.. killed];
					Read(branch.Then, killed);
					if (branch.Else is not null)
						Read(branch.Else, alternative);
					killed.IntersectWith(alternative);
					Read(branch.Condition, killed);
					break;
				case BoundBlockExpression block:
					Visit(block.Statements, killed);
					break;
				case BoundLoopExpression loop:
					killed.Clear();
					Visit(loop.Body.Statements, []);
					break;
				case BoundBinaryExpression binary:
					Read(binary.Right, killed);
					Read(binary.Left, killed);
					break;
				default:
					killed.Clear();
					break;
			}
		}
	}

	private void ReportWrite(BoundAssignment assignment, TextSpan target)
	{
		string source = LintSource!;
		List<(TextSpan, string, string)> edits = [];
		if (assignment.Span.End <= source.Length && target.End <= source.Length &&
			source.AsSpan(target.Start, target.Length).SequenceEqual(assignment.Name))
		{
			var text = source.Substring(assignment.Span.Start, assignment.Span.Length);
			if (assignment.Value is BoundLiteralExpression or BoundVariableExpression &&
				!text.Contains("//") && !text.Contains("/*"))
				edits.Add((assignment.Span, text, ""));
			else if (assignment.Value is BoundCallExpression)
				edits.Add((target, assignment.Name, "_"));
		}
		LintWarning("KRN2609", $"Значение '{assignment.Name}' перезаписывается до чтения.", assignment.Span, edits);
	}
}
