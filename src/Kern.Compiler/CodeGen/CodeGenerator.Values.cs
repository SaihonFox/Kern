using Kern.Bytecode;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;

namespace Kern.Compiler.CodeGen;

/// <summary>Мелкие предикаты кодогенерации: оставляет ли выражение значение, копирование unit.</summary>
public sealed partial class CodeGenerator
{
	private void EmitTypeOf(KernType type)
	{
		if (type is TypeParameterType parameter)
		{
			for (int index = 0; index < _runtimeTypeParameters.Count; index++)
			{
				if (_runtimeTypeParameters[index].Name != parameter.Name)
					continue;
				Emit(OpCode.TypeOfParam, index);
				return;
			}
		}

		Emit(OpCode.TypeOfSig, _module.InternTypeSig(TypeSigMap.From(type, _module.Name, _runtimeTypeParameters)));
	}

	/// <summary>Оставляет ли выражение значение на стеке (иначе его нельзя «снять» через <c>Pop</c>).</summary>
	private static bool LeavesValue(BoundExpression expression) => expression switch
	{
		BoundBlockExpression block => block.FallsThrough,
		BoundIfExpression conditional => conditional.Else is null ||
			LeavesValue(conditional.Then) ||
			LeavesValue(conditional.Else),
		BoundElvisExpression => true,
		BoundReturnExpression => false,
		BoundCallExpression { Type: PrimitiveType { Primitive: PrimitiveKind.Never } } => false,
		_ => true
	};

	/// <summary>Тип <c>void</c>.</summary>
	private static bool IsVoid(KernType type) => type is PrimitiveType { Primitive: PrimitiveKind.Void };

	/// <summary>Копирование значения <c>unit</c> при присваивании/передаче (spec §9).</summary>
	private void EmitCopyIfUnit(KernType type)
	{
		if (type is UnitType)
			Emit(OpCode.CopyUnit);
	}

	/// <summary>
	/// Проверка истинности значения (spec §3): <c>nil</c>/<c>none</c> — ложь, остальное — истина.
	/// <c>(v == nil) || (v == none)</c>; Swap сохраняет v для второй проверки.
	/// </summary>
	private void EmitTruthiness(BoundTruthinessExpression expression)
	{
		EmitExpression(expression.Operand);
		Emit(OpCode.Dup);
		Emit(OpCode.PushNil);
		Emit(OpCode.Eq);
		Emit(OpCode.Swap);
		Emit(OpCode.PushNone);
		Emit(OpCode.Eq);
		Emit(OpCode.Or);
		if (!expression.Negated)
			Emit(OpCode.Not);
	}

	/// <summary>
	/// <c>Ok(value)</c>/<c>Err(error)</c>: объект встроенного unit-типа с подставленными
	/// аргументами дженерика (иначе <c>IsType</c> не совпадёт с <c>Ok&lt;T&gt;</c>), поле
	/// записывается напрямую — синтезированный конструктор не нужен.
	/// </summary>
	private void EmitResultConstruction(BoundResultConstructionExpression result)
	{
		if (result.Type is not UnitType unit ||
			!_typeIndices.TryGetValue(unit.Symbol, out var typeIndex) ||
			!_fieldSlots.TryGetValue(result.Field, out var slot))
		{
			Report("KRN2201", "Встроенный result не попал в TypeDef", result.Span);
			Emit(OpCode.PushVoid);
			return;
		}

		var arguments = _module.InternTypeSigList(
			unit.Arguments.Select(argument => TypeSigMap.From(argument, _module.Name, _runtimeTypeParameters)));
		Emit(OpCode.NewObjectGeneric, typeIndex);
		EmitOperand(arguments);
		Emit(OpCode.Dup);
		EmitExpression(result.Value);
		EmitCopyIfUnit(result.Value.Type);
		Emit(OpCode.StoreField, slot);
		Emit(OpCode.Pop);
	}

	/// <summary>
	/// Инициализация локальной переменной. Для боксованного слота ячейка создаётся
	/// <b>до</b> вычисления значения: замыкание может захватить её (рекурсивная функция).
	/// </summary>
	private void EmitLocalInitializer(int slot, KernType type, BoundExpression initializer)
	{
		if (!_boxedSlots.Contains(slot))
		{
			EmitExpression(initializer);
			EmitCopyIfUnit(type);
			Emit(OpCode.StoreLocal, slot);
			return;
		}

		Emit(OpCode.PushNone);
		Emit(OpCode.NewCell);
		Emit(OpCode.StoreLocal, slot);
		EmitExpression(initializer);
		EmitCopyIfUnit(type);
		Emit(OpCode.LoadLocal, slot);
		Emit(OpCode.Swap);
		Emit(OpCode.StoreCell);
	}

	/// <summary>Значение локальной переменной живёт в ячейке: обернуть перед <c>StoreLocal</c>.</summary>
	private void EmitCellIfBoxed(int slot)
	{
		if (_boxedSlots.Contains(slot))
			Emit(OpCode.NewCell);
	}

	/// <summary>
	/// <c>obj?.member</c>: приёмник один раз в слот, проверка на <c>nil</c>, затем обычный
	/// доступ из слота; в ветви <c>nil</c> на стек кладётся <c>nil</c>.
	/// </summary>
	private void EmitConditionalAccess(BoundConditionalAccessExpression access)
	{
		EmitExpression(access.Receiver);
		Emit(OpCode.StoreLocal, access.Slot);
		Emit(OpCode.LoadLocal, access.Slot);
		Emit(OpCode.PushNil);
		Emit(OpCode.Eq);
		var present = EmitJump(OpCode.JmpIfNot);
		Emit(OpCode.PushNil);
		var end = EmitJump(OpCode.Jmp);
		Patch(present, Position);
		EmitExpression(access.Access);
		Patch(end, Position);
	}
}
