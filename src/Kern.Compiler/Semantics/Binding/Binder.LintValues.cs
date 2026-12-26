using System.Numerics;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Semantics.Types.Conversions;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private void LintValue(ExpressionNode syntax, BoundExpression bound)
	{
		if (bound is BoundVariableExpression read)
			_facts?.Writes.Remove(read.Slot);
		if (syntax is NonNullExpression && bound is BoundNonNullExpression { Operand: BoundVariableExpression v } && _flow.IsKnownNil(v.Slot))
			LintWarning("KRN2612", $"Значение '{v.Name}' равно nil. Утверждение ! вызовет панику.", syntax.Span);
		if (bound is BoundCallExpression or BoundValueCallExpression or BoundLambdaExpression)
			_flow.ForgetNil();
		if (bound is BoundCallExpression or BoundValueCallExpression or BoundLambdaExpression || syntax is IfExpression or LoopExpression)
			InvalidateLintFacts();
		LintCosts(bound);
		switch (bound)
		{
			case BoundDictionaryLiteral dictionary:
				var keys = new Dictionary<object, TextSpan>();
				foreach (var pair in dictionary.Entries)
				{
					if (pair.IsSpread)
						continue;
					object? key = LintConstant(pair.Key);
					if (key is null)
						continue;
					if (keys.TryGetValue(key, out var previous))
					{
						int line = LintSource!.AsSpan(0, previous.Start).Count('\n') + 1;
						LintWarning("KRN2605", $"Повтор ключа словаря со строки {line}. Сохранится последнее значение.", pair.Key.Span);
					}
					keys[key] = pair.Key.Span;
				}
				break;
			case BoundBinaryExpression { Operator: "==" or "!=" or "<" or ">" or "<=" or ">=",
				Left: BoundVariableExpression a, Right: BoundVariableExpression b }
				when a.Slot == b.Slot && a.Type is PrimitiveType p &&
				(NumericRules.IsIntegral(p.Primitive) || p.Primitive is PrimitiveKind.Str or PrimitiveKind.Char or PrimitiveKind.Bool):
				LintWarning("KRN2606", $"Переменная '{a.Name}' сравнивается с собой.", syntax.Span);
				break;
			case BoundCallExpression call when syntax is CallExpression plain:
				LintArguments(plain, call);
				LintWorker(plain, call);
				break;
			case BoundIndexExpression index when LintConstant(index.Index) is BigInteger offset:
				int? length = LintLength(index.Target);
				if (length is int n && (offset < -n || offset >= n))
					LintWarning("KRN2608", $"Индекс {offset} вне границ коллекции длиной {n}.", index.Index.Span);
				break;
		}
	}

	private static object? LintConstant(BoundExpression expression)
	{
		var value = UnwrapRangeBound(expression);
		if (value is BoundLiteralExpression literal)
			return literal.Value;
		if (value is BoundUnaryExpression { Operator: "-" } unary && LintConstant(unary.Operand) is BigInteger number)
			return -number;
		if (value is not BoundBinaryExpression { Operator: "+" or "-" or "*", Type: PrimitiveType type } op ||
			LintConstant(op.Left) is not BigInteger a || LintConstant(op.Right) is not BigInteger b)
			return null;
		var result = op.Operator switch { "+" => a + b, "-" => a - b, _ => a * b };
		return NumericRules.FitsInteger(result, type.Primitive) ? result : null;
	}

	private void LintArguments(CallExpression syntax, BoundCallExpression call)
	{
		var args = syntax.Arguments;
		var parameters = call.Function.Parameters;
		if (args.Count < 2 || args.Count != parameters.Count || call.Arguments.Count != args.Count ||
			args.Any(a => a is not IdentifierExpression) || call.Arguments.Any(a => a is not BoundVariableExpression))
			return;
		var variables = args.Cast<IdentifierExpression>().ToArray();
		var names = variables.Select(x => x.Name).ToHashSet(StringComparer.Ordinal);
		if (names.Count != args.Count || !names.SetEquals(parameters.Select(p => p.Name)))
			return;
		var edits = new List<(TextSpan, string, string)>();
		for (int i = 0; i < variables.Length; i++)
		{
			var variable = variables[i];
			var expected = parameters[i];
			if (variable.Name == expected.Name)
				continue;
			int from = Array.FindIndex(variables, v => v.Name == expected.Name);
			if (!call.Arguments[from].Type.Equals(expected.Type))
				return;
			edits.Add((variable.Span, variable.Name, expected.Name));
		}
		if (edits.Count > 0)
			LintWarning("KRN2607", $"Возможно, перепутаны аргументы. Ожидаемый порядок: {string.Join(", ", parameters.Select(p => p.Name))}.", syntax.Span, edits);
	}

	private void LintWorker(CallExpression syntax, BoundCallExpression call)
	{
		if (!call.Function.IsNative || syntax.Target is not MemberAccessExpression
			{ Target: IdentifierExpression { Name: "thread" }, Member: "spawn" })
			return;
		foreach (var worker in call.Arguments.OfType<BoundLambdaExpression>())
		{
			foreach (var statement in worker.Function.Body.Statements)
			{
				if (statement is BoundUseStatement { Initializer: BoundCallExpression { Function.Name: "guard" or "write" } })
					break;
				int? index = statement switch
				{
					BoundCapturedAssignment write => write.CaptureIndex,
					BoundIndexStore { Target: BoundCaptureExpression capture } => capture.Index,
					BoundExpressionStatement { Expression: BoundCallExpression
						{ Receiver: BoundCaptureExpression capture, Function.Name: "add" or "remove" or "clear" or "remove_at" } }
						when capture.Type is BuiltinGenericType { BuiltinKind: BuiltinGenericKind.List or BuiltinGenericKind.Dict } => capture.Index,
					_ => null
				};
				if (index is int slot && slot < worker.Captures.Count)
					LintWarning("KRN2613", $"Поток изменяет захваченную переменную '{worker.Captures[slot].Name}'. Проверьте синхронизацию.", statement.Span);
			}
		}
	}
}
