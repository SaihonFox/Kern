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
	private bool TryEmitArraySum(BoundBlock block)
	{
		if (block.Statements is not [
			BoundLocalDeclaration { Type: BuiltinGenericType { BuiltinKind: BuiltinGenericKind.Array },
				Initializer: { } source } array,
			BoundLocalDeclaration counter,
			BoundLoopStatement { Body.Statements: [
				BoundAssignment { Value: BoundIndexExpression(BoundVariableExpression target,
					BoundVariableExpression index, _, _) } item,
				BoundAssignment { Value: BoundBinaryExpression binary } update,
				BoundAssignment] }] ||
			!array.Name.StartsWith("#iter", StringComparison.Ordinal) || target.Slot != array.Slot ||
			!counter.Name.StartsWith("#index", StringComparison.Ordinal) || index.Slot != counter.Slot ||
			!item.Type.Equals(update.Type) || !item.Value.Type.Equals(item.Type) ||
			item.Type is not PrimitiveType { Primitive: PrimitiveKind.I32 or PrimitiveKind.F32 or PrimitiveKind.F64 } ||
			item.Slot == update.Slot || _boxedSlots.Contains(item.Slot) || _refSlots.Contains(item.Slot) ||
			_boxedSlots.Contains(update.Slot) || _refSlots.Contains(update.Slot) ||
			binary.Left is not BoundVariableExpression accumulator || accumulator.Slot != update.Slot ||
			binary.Operator is not ("+" or "-" or "*"))
			return false;

		bool IsItem(BoundExpression expression) => expression is BoundVariableExpression v && v.Slot == item.Slot;
		bool square = binary.Right is BoundBinaryExpression(var left, "*", var right, _, _) &&
			IsItem(left) && IsItem(right);
		if (!square && !IsItem(binary.Right))
			return false;

		// Источник может изменить аккумулятор. Вычисляем его ровно один раз до загрузки слотов.
		RecordLine(block.Span);
		EmitExpression(source);
		Emit(OpCode.LoadLocal, update.Slot);
		Emit(OpCode.LoadLocal, item.Slot);
		Emit(ArrayReductionOp(binary.Operator, square));
		Emit(OpCode.StoreLocal, item.Slot);
		Emit(OpCode.StoreLocal, update.Slot);
		return true;
	}

	private static OpCode ArrayReductionOp(string op, bool square) => (op, square) switch
	{
		("+", false) => OpCode.ArraySumI32,
		("-", false) => OpCode.ArraySubtract,
		("*", false) => OpCode.ArrayProduct,
		("+", true) => OpCode.ArraySumSquares,
		("-", true) => OpCode.ArraySubtractSquares,
		("*", true) => OpCode.ArrayProductSquares,
		_ => throw new InvalidOperationException("Неизвестная операция свёртки массива")
	};
}
