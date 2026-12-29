using Kern.Bytecode;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;

namespace Kern.Compiler.CodeGen;

public sealed partial class CodeGenerator
{
	/// <summary>Оптимизировать простые циклы с накоплением результата (уровень -O2).</summary>
	public bool OptimizeLoops { get; init; }

	// Рассматриваем только точную форму, которую создаёт Binder.BindIterationLoop.
	// Единственный эффект тела — запись арифметического результата в обычный слот.
	private bool IsReduction(BoundAssignment item, BoundAssignment update)
	{
		bool Plain(int slot) => !_boxedSlots.Contains(slot) && !_refSlots.Contains(slot);

		return item.Type.Equals(PrimitiveType.I32) && update.Type.Equals(PrimitiveType.I32) &&
			item.Slot != update.Slot && Plain(item.Slot) && Plain(update.Slot) &&
			update.Value is BoundBinaryExpression(
				BoundVariableExpression left, "+" or "-" or "*", BoundVariableExpression right, _, _) &&
			left.Slot == update.Slot && right.Slot == item.Slot;
	}

	private bool TryEmitArraySum(BoundBlock block)
	{
		if (block.Statements is not [
			BoundLocalDeclaration { Type: BuiltinGenericType { BuiltinKind: BuiltinGenericKind.Array },
				Initializer: { } source } array,
			BoundLocalDeclaration counter,
			BoundLoopStatement { Body.Statements: [
				BoundAssignment { Value: BoundIndexExpression(BoundVariableExpression target,
					BoundVariableExpression index, _, _) } item,
				BoundAssignment { Value: BoundBinaryExpression { Operator: "+" } } update,
				BoundAssignment] }] ||
			!array.Name.StartsWith("#iter", StringComparison.Ordinal) || target.Slot != array.Slot ||
			!counter.Name.StartsWith("#index", StringComparison.Ordinal) || index.Slot != counter.Slot ||
			!IsReduction(item, update))
			return false;

		// Источник может изменить аккумулятор. Вычисляем его ровно один раз до загрузки слотов.
		RecordLine(block.Span);
		EmitExpression(source);
		Emit(OpCode.LoadLocal, update.Slot);
		Emit(OpCode.LoadLocal, item.Slot);
		Emit(OpCode.ArraySumI32);
		Emit(OpCode.StoreLocal, item.Slot);
		Emit(OpCode.StoreLocal, update.Slot);
		return true;
	}

	private sealed record RangeReduction(int Start, int Count, BoundLoopStatement Loop,
		BoundAssignment Item, BoundAssignment Update)
	{
		public bool Independent(RangeReduction other) =>
			Start == other.Start && Count == other.Count &&
			Item.Slot != other.Item.Slot && Item.Slot != other.Update.Slot &&
			Update.Slot != other.Item.Slot && Update.Slot != other.Update.Slot;
	}

	private RangeReduction? MatchRange(BoundBlock block)
	{
		if (block.Statements is not [
			BoundLocalDeclaration { Initializer: BoundRangeOperation(OpCode.NewRange, [
				BoundLiteralExpression { Numeric: { IsFloat: false } start },
				BoundLiteralExpression { Numeric: { IsFloat: false } end },
				BoundLiteralExpression { Numeric: { IsFloat: false } step },
				BoundLiteralExpression { Value: bool inclusive }], _, _) } range,
			BoundLocalDeclaration, BoundLocalDeclaration,
			BoundLoopStatement { Body.Statements: [
				BoundAssignment { Value: BoundRangeOperation(OpCode.RangeAt, [BoundVariableExpression target, _], _, _) } item,
				BoundAssignment update, BoundAssignment] } loop] ||
			!range.Name.StartsWith("#range", StringComparison.Ordinal) || target.Slot != range.Slot ||
			!item.Value.Type.Equals(PrimitiveType.I32) || !step.IntegerValue.IsOne || !IsReduction(item, update))
			return null;

		var count = end.IntegerValue - start.IntegerValue + (inclusive ? 1 : 0);
		if (count < 0 || count > int.MaxValue || start.IntegerValue < int.MinValue || end.IntegerValue > int.MaxValue)
			return null;
		return new RangeReduction((int)start.IntegerValue, (int)count, loop, item, update);
	}

	private bool TryEmitReduction(IReadOnlyList<BoundStatement> statements, ref int index, BoundBlock block)
	{
		if (TryEmitArraySum(block))
			return true;
		if (MatchRange(block) is not { } first)
			return false;

		RangeReduction? second = null;
		if (index + 1 < statements.Count && statements[index + 1] is BoundBlock next &&
			MatchRange(next) is { } candidate && first.Independent(candidate))
		{
			second = candidate;
			index++;
		}

		if (first.Count <= 8)
		{
			for (var i = 0; i < first.Count; i++)
			{
				EmitIteration(first, first.Start + i);
				if (second is not null)
					EmitIteration(second, second.Start + i);
			}
			return true;
		}

		if (second is null)
			return false;
		// Оставляем счётчик первого цикла. Переменная второго может быть видна после цикла.
		for (var i = 0; i < 3; i++)
			EmitStatement(block.Statements[i], false);
		var copy = second.Item with
		{
			Value = new BoundVariableExpression(first.Item.Name, first.Item.Slot, first.Item.Type, first.Item.Span)
		};
		var body = first.Loop.Body with
		{
			Statements = [first.Item, first.Update, copy, second.Update, first.Loop.Body.Statements[^1]]
		};
		EmitLoopStatement(first.Loop with { Body = body });
		return true;
	}

	private void EmitIteration(RangeReduction reduction, int value)
	{
		RecordLine(reduction.Item.Span);
		Emit(OpCode.PushI32, value);
		Emit(OpCode.StoreLocal, reduction.Item.Slot);
		EmitStatement(reduction.Update, false);
	}
}
