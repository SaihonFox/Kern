using System.Numerics;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Semantics.Types.Conversions;
using Kern.Compiler.Semantics.Declarations;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private void LintRecursion(BoundBlock body, FunctionSymbol symbol)
	{
		var first = body.Statements.FirstOrDefault() switch
		{
			BoundReturn ret => ret.Expression,
			BoundExpressionStatement statement => statement.Expression,
			null => body.Value,
			_ => null
		};
		if (first is BoundCallExpression { Virtual: false } call && ReferenceEquals(call.Function, symbol) &&
			call.Receiver is null && call.Arguments.All(a => a is BoundVariableExpression or BoundLiteralExpression))
			LintWarning("KRN2615", $"Безусловный вызов '{symbol.Name}' до проверки условия выхода.", call.Span);
	}

	private void LintCosts(BoundExpression value)
	{
		if (value is BoundBinaryExpression op && op.Type is PrimitiveType type &&
			NumericRules.IsIntegral(type.Primitive) && op.Operator is "+" or "-" or "*" &&
			TryGetOrdinal(op.Left, out var a) && TryGetOrdinal(op.Right, out var b))
		{
			var result = op.Operator switch { "+" => a + b, "-" => a - b, _ => a * b };
			if (!NumericRules.FitsInteger(result, type.Primitive))
				LintWarning("KRN2616", $"Результат {result} выходит за границы {type}.", op.Span);
		}
		if (value is BoundConversionExpression { Operand: BoundBinaryExpression { Operator: "/", Type: PrimitiveType from }, Type: PrimitiveType to }
			&& NumericRules.IsIntegral(from.Primitive) && NumericRules.IsFloat(to.Primitive))
			LintWarning("KRN2617", "Преобразование после целочисленного деления не восстановит дробную часть.", value.Span);

		if (value is BoundSliceExpression { Target: BoundSliceExpression, End: null, Step: null } copy &&
			TryGetOrdinal(copy.Start, out var start) && start.IsZero)
			LintWarning("KRN2618", "Полный срез результата другого среза создаёт лишнюю копию.", copy.Span);

		if (value is not BoundCallExpression { Function.IsNative: true } call)
			return;
		if (call is { Function.Name: "to_list", Receiver: BoundCallExpression { Function.Name: "to_list", Function.IsNative: true } })
			LintWarning("KRN2618", "Повторный вызов to_list() может создать лишнюю копию.", call.Span);
		if (_loopContexts.Count > 0 && call is { Function.Name: "reverse" or "slice" or "to_list" or "to_array",
			Receiver: BoundVariableExpression { Type: BuiltinGenericType } receiver })
			LintWarning("KRN2619", $"Вызов '{call.Function.Name}' для '{receiver.Name}' внутри цикла. Проверьте стоимость повторной обработки.", call.Span);
	}

	// Проверяем только прямолинейные участки. Передача ресурса наружу
	// или ветвление требуют анализа владения сразу по нескольким путям.
	private void LintResources(List<BoundStatement> statements)
	{
		Dictionary<int, BoundLocalDeclaration>? open = null;
		HashSet<int>? closed = null;
		bool guarded = false;
		foreach (var statement in statements)
		{
			if (statement is BoundUseStatement { Initializer: BoundCallExpression { Function.Name: "guard", Function.IsNative: true } })
				guarded = true;
			if (statement is BoundLocalDeclaration { Type: ClassType { Symbol.Name: "streamreader" or "streamwriter" },
				Initializer: BoundCallExpression { Function.IsNative: true } or BoundObjectCreationExpression } local)
			{
				(open ??= [])[local.Slot] = local;
				continue;
			}
			if (open is null && closed is null && !guarded)
				continue;
			var expression = statement switch
			{
				BoundLocalDeclaration d => d.Initializer,
				BoundExpressionStatement e => e.Expression,
				BoundDiscardStatement discard => discard.Value,
				_ => null
			};
			if (expression is BoundCallExpression { Function.IsNative: true, Receiver: BoundVariableExpression receiver } call)
			{
				if (guarded && call.Function.Name == "join")
					LintWarning("KRN2620", "Ожидание потока при удержании блокировки может вызвать взаимную блокировку.", call.Span);
				if (call.Function.Name is "close" or "dispose")
				{
					if (open?.Remove(receiver.Slot) == true || receiver.Type is ClassType { Symbol.Name: "streamreader" or "streamwriter" })
						(closed ??= []).Add(receiver.Slot);
					continue;
				}
				if (closed?.Contains(receiver.Slot) == true)
					LintWarning("KRN2621", $"Повторное использование закрытого потока '{receiver.Name}'.", call.Span);
				if (call.Arguments.All(arg => arg is BoundLiteralExpression))
					continue;
			}
			if (expression is BoundLiteralExpression)
				continue;
			open?.Clear();
			closed?.Clear();
		}
		if (open is not null)
			foreach (var local in open.Values)
				LintWarning("KRN2622", $"Поток '{local.Name}' может остаться открытым. Используйте use или close().", local.Span);
	}
}
