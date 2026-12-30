using Kern.Bytecode;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;

namespace Kern.Compiler.CodeGen;

public sealed partial class CodeGenerator
{
	private bool PlainRangeSlot(int slot) => !_boxedSlots.Contains(slot) && !_refSlots.Contains(slot);

	// Исключаем вызовы, обращения к памяти, деление и другие операции, способные прервать цикл.
	private bool ArithmeticOnly(BoundExpression expression, HashSet<int> reads, ref int budget)
	{
		if (!expression.Type.Equals(PrimitiveType.I32) || --budget < 0)
			return false;
		switch (expression)
		{
			case BoundVariableExpression variable when PlainRangeSlot(variable.Slot):
				reads.Add(variable.Slot);
				return true;
			case BoundLiteralExpression:
				return true;
			case BoundBinaryExpression(var left, "+" or "-" or "*", var right, _, _):
				return ArithmeticOnly(left, reads, ref budget) && ArithmeticOnly(right, reads, ref budget);
			default:
				return false;
		}
	}

	private sealed record RangeReduction(int Start, int Step, int Count, BoundLoopStatement Loop,
		BoundAssignment Item, BoundStatement[] Updates, HashSet<int> Writes, HashSet<int> Reads)
	{
		public bool Independent(RangeReduction other) =>
			Start == other.Start && Step == other.Step && Count == other.Count &&
			!Writes.Overlaps(other.Writes) && !Writes.Overlaps(other.Reads) && !Reads.Overlaps(other.Writes);
	}

	private static int? RangeConstant(BoundExpression value)
	{
		bool negate = value is BoundUnaryExpression { Operator: "-" };
		if (negate)
			value = ((BoundUnaryExpression)value).Operand;
		if (value is not BoundLiteralExpression { Numeric: { IsFloat: false } number })
			return null;
		var integer = negate ? -number.IntegerValue : number.IntegerValue;
		return integer >= int.MinValue && integer <= int.MaxValue ? (int)integer : null;
	}

	private RangeReduction? MatchRange(BoundBlock block)
	{
		if (block.Statements is not [
			BoundLocalDeclaration { Initializer: BoundRangeOperation(OpCode.NewRange, [
				var from, var to, var by, BoundLiteralExpression { Value: bool inclusive }], _, _) } range,
			BoundLocalDeclaration, BoundLocalDeclaration,
			BoundLoopStatement { Body.Statements: [
				BoundAssignment { Value: BoundRangeOperation(OpCode.RangeAt, [BoundVariableExpression target, _], _, _) } item,
				.., BoundAssignment] } loop] ||
			!range.Name.StartsWith("#range", StringComparison.Ordinal) || target.Slot != range.Slot ||
			!item.Value.Type.Equals(PrimitiveType.I32) || !PlainRangeSlot(item.Slot) ||
			RangeConstant(from) is not int start || RangeConstant(to) is not int end ||
			RangeConstant(by) is not int step || step == 0 || loop.Body.Statements.Count is < 3 or > 6)
			return null;

		var distance = ((long)end - start) * System.Math.Sign(step);
		var stride = System.Math.Abs((long)step);
		long count = distance < 0 ? 0 : inclusive ? distance / stride + 1 : (distance + stride - 1) / stride;
		if (count > int.MaxValue)
			return null;

		HashSet<int> reads = [];
		HashSet<int> writes = [item.Slot];
		int budget = 24;
		BoundStatement[] updates = [.. loop.Body.Statements.Skip(1).SkipLast(1)];
		foreach (var statement in updates)
		{
			if (statement is not BoundAssignment update || !PlainRangeSlot(update.Slot) ||
				update.Slot == item.Slot || !ArithmeticOnly(update.Value, reads, ref budget))
				return null;
			writes.Add(update.Slot);
		}
		return new RangeReduction(start, step, (int)count, loop, item, updates, writes, reads);
	}

	private bool TryEmitReduction(IReadOnlyList<BoundStatement> statements, ref int index, BoundBlock block)
	{
		if (TryEmitArraySum(block) || TryEmitIndexedReduction(block))
			return true;
		if (MatchRange(block) is not { } first)
			return false;

		List<RangeReduction> group = [first];
		while (group.Count < 8 && index + 1 < statements.Count && statements[index + 1] is BoundBlock next &&
			MatchRange(next) is { } candidate && group.All(r => r.Independent(candidate)))
		{
			group.Add(candidate);
			index++;
		}

		if (first.Count <= 8)
		{
			for (var i = 0; i < first.Count; i++)
			{
				int value = (int)(first.Start + (long)i * first.Step);
				foreach (var reduction in group)
				{
					RecordLine(reduction.Item.Span);
					Emit(OpCode.PushI32, value);
					Emit(OpCode.StoreLocal, reduction.Item.Slot);
					foreach (var update in reduction.Updates)
						EmitStatement(update, false);
				}
			}
			return true;
		}

		if (group.Count == 1)
			return false;
		for (var i = 0; i < 3; i++)
			EmitStatement(block.Statements[i], false);
		List<BoundStatement> body = [first.Item, .. first.Updates];
		foreach (var reduction in group.Skip(1))
		{
			body.Add(reduction.Item with
			{
				Value = new BoundVariableExpression(first.Item.Name, first.Item.Slot, first.Item.Type, first.Item.Span)
			});
			body.AddRange(reduction.Updates);
		}
		body.Add(first.Loop.Body.Statements[^1]);
		EmitLoopStatement(first.Loop with { Body = first.Loop.Body with { Statements = body } });
		return true;
	}

	// 0..xs.len и xs[i] относятся к одному неизменяемому по длине массиву.
	// Любая дополнительная запись в тело, сдвинутый индекс или другой источник отменяют замену.
	private bool TryEmitIndexedReduction(BoundBlock block)
	{
		if (block.Statements is not [
			BoundLocalDeclaration { Initializer: BoundRangeOperation(OpCode.NewRange, [
				var from, BoundCallExpression { Function: { Name: "len", IsNative: true },
					Receiver: BoundVariableExpression { Type: BuiltinGenericType { BuiltinKind: BuiltinGenericKind.Array } } array } length,
				var by, BoundLiteralExpression { Value: false }], _, _) } range,
			BoundLocalDeclaration counter, BoundLocalDeclaration,
			BoundLoopStatement { Body.Statements: [
				BoundAssignment { Value: BoundRangeOperation(OpCode.RangeAt, [BoundVariableExpression target, _], _, _) } item,
				BoundAssignment { Value: BoundBinaryExpression(BoundVariableExpression left, "+" or "-" or "*",
					BoundIndexExpression(BoundVariableExpression source, BoundVariableExpression index, _, _) element, _, _) binary } update,
				BoundAssignment] }] ||
			!range.Name.StartsWith("#range", StringComparison.Ordinal) || target.Slot != range.Slot ||
			RangeConstant(from) != 0 || RangeConstant(by) != 1 || item.Slot != index.Slot || array.Slot != source.Slot ||
			update.Slot != left.Slot || update.Slot == item.Slot || !PlainRangeSlot(array.Slot) ||
			!PlainRangeSlot(item.Slot) || !PlainRangeSlot(update.Slot) || !item.Type.Equals(PrimitiveType.I32) ||
			!update.Type.Equals(element.Type) || update.Type is not PrimitiveType { Primitive: PrimitiveKind.I32 or PrimitiveKind.F32 or PrimitiveKind.F64 })
			return false;

		RecordLine(block.Span);
		EmitExpression(length);
		Emit(OpCode.StoreLocal, counter.Slot);
		Emit(OpCode.LoadLocal, counter.Slot);
		Emit(OpCode.PushI32, 0);
		Emit(OpCode.Eq);
		var empty = EmitJump(OpCode.JmpIf);
		EmitExpression(array);
		Emit(OpCode.LoadLocal, update.Slot);
		Emit(OpCode.PushNone);
		Emit(ArrayReductionOp(binary.Operator, false));
		Emit(OpCode.Pop);
		Emit(OpCode.StoreLocal, update.Slot);
		Emit(OpCode.LoadLocal, counter.Slot);
		Emit(OpCode.PushI32, 1);
		Emit(OpCode.Sub);
		Emit(OpCode.StoreLocal, item.Slot);
		Patch(empty, Position);
		return true;
	}
}
