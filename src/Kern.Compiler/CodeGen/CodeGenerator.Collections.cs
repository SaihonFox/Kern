using Kern.Bytecode;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;

namespace Kern.Compiler.CodeGen;

/// <summary>
/// Генерация литералов коллекций (spec §3). Неявный <c>[a, ..b, c]</c> собирается в
/// <c>list&lt;T&gt;</c>: <c>NewList</c> принимает число элементов одним байтом, поэтому
/// короткий литерал без spread строится одной инструкцией, а всё остальное — пустым
/// списком плюс поштучные <c>ListAppend</c>/<c>ListAppendRange</c>. Явный array-литерал
/// (<c>array&lt;T&gt;</c> в ожидаемом типе) всегда без spread и строится одной <c>NewArray</c>.
/// </summary>
public sealed partial class CodeGenerator
{
	/// <summary>Максимум элементов, который <c>NewList</c> умеет взять со стека (операнд — байт).</summary>
	private const int MaxNewListItems = 255;

	private void EmitCollectionLiteral(BoundCollectionLiteral literal)
	{
		var elementType = ElementTypeOf(literal.Type);
		var signature = _module.InternTypeSig(TypeSigMap.From(elementType, _module.Name));
		var conditional = literal.Items.Any(item => item.Condition != null);
		if (IsArrayLiteral(literal) && !conditional)
		{
			// B3b1: array-литерал не содержит spread (binder отвергает его), поэтому
			// элементы вычисляются по порядку и снимаются одной инструкцией.
			foreach (BoundCollectionItem item in literal.Items)
			{
				EmitExpression(item.Value);
				EmitCopyIfUnit(item.Value.Type);
			}

			Emit(OpCode.NewArray, signature);
			EmitOperand(literal.Items.Count);
			return;
		}

		var hasSpread = literal.Items.Any(item => item.IsSpread);
		if (!conditional && !hasSpread && literal.Items.Count <= MaxNewListItems)
		{
			// Порядок сохраняется: PopItems снимает значения с вершины и раскладывает их
			// по индексам, поэтому элемент 0 должен быть вычислен первым.
			foreach (BoundCollectionItem item in literal.Items)
			{
				EmitExpression(item.Value);
				EmitCopyIfUnit(item.Value.Type);
			}

			Emit(OpCode.NewList, signature);
			EmitOperand(literal.Items.Count);
			return;
		}

		Emit(OpCode.NewList, signature);
		EmitOperand(0);
		foreach (BoundCollectionItem item in literal.Items)
		{
			int skip = EmitCollectionGuard(item.Condition);
			EmitExpression(item.Value);
			if (item.IsSpread)
			{
				// Источник spread'а уже list<T>/array<T>; элементы копируются по одному,
				// поэтому результат не делит хранилище с исходной коллекцией.
				Emit(OpCode.ListAppendRange);
			}
			else
			{
				EmitCopyIfUnit(item.Value.Type);
				Emit(OpCode.ListAppend);
			}
			if (skip >= 0)
				Patch(skip, Position);
		}
		if (IsArrayLiteral(literal))
			Emit(OpCode.ListToArray);
	}

	private int EmitCollectionGuard(BoundExpression? condition)
	{
		if (condition is null)
			return -1;
		EmitExpression(condition);
		return EmitJump(OpCode.JmpIfNot);
	}

	/// <summary>Array-литерал: <see cref="BoundExpression.Type"/> — <c>array&lt;T&gt;</c>.</summary>
	private static bool IsArrayLiteral(BoundCollectionLiteral literal) =>
		literal.Type is BuiltinGenericType { BuiltinKind: BuiltinGenericKind.Array };

	/// <summary>
	/// Тип элемента из типа литерала (<c>list&lt;T&gt;</c> или <c>array&lt;T&gt;</c>). Ошибка
	/// типа сюда не доходит (codegen получает уже связанный узел), но на всякий случай
	/// используется <c>object</c>.
	/// </summary>
	private static KernType ElementTypeOf(KernType type) =>
		type is BuiltinGenericType
		{
			BuiltinKind: BuiltinGenericKind.List or BuiltinGenericKind.Array,
			Arguments.Count: 1
		} builtin
			? builtin.Arguments[0]
			: PrimitiveType.Object;

	/// <summary>
	/// Литерал словаря (spec §3, B3b2): <c>NewDict</c> создаёт пустой <c>dict&lt;K, V&gt;</c>,
	/// затем каждая пара вычисляется по порядку (ключ ниже значения) и пишется <c>DictSet</c>,
	/// который оставляет словарь на стеке. Повтор ключа допустим: побеждает последняя запись.
	/// </summary>
	private void EmitDictionaryLiteral(BoundDictionaryLiteral literal)
	{
		var (keyType, valueType) = DictionaryTypesOf(literal.Type);
		var keySignature = _module.InternTypeSig(TypeSigMap.From(keyType, _module.Name, _runtimeTypeParameters));
		var valueSignature = _module.InternTypeSig(TypeSigMap.From(valueType, _module.Name, _runtimeTypeParameters));
		Emit(OpCode.NewDict, keySignature);
		EmitOperand(valueSignature);
		// Явные пары собираются отдельно: их приоритет не меняет порядок вычисления.
		int spreads = -1;
		if (literal.Entries.Any(e => e.IsSpread))
		{
			spreads = AllocateLocalSlot();
			Emit(OpCode.StoreLocal, spreads);
			Emit(OpCode.NewDict, keySignature);
			EmitOperand(valueSignature);
		}
		foreach (BoundCollectionEntry entry in literal.Entries)
		{
			int skip = EmitCollectionGuard(entry.Condition);
			if (entry.IsSpread)
			{
				Emit(OpCode.LoadLocal, spreads);
				EmitExpression(entry.Value);
				Emit(OpCode.DictMerge);
				Emit(OpCode.Pop);
			}
			else
			{
				EmitExpression(entry.Key);
				EmitCopyIfUnit(entry.Key.Type);
				EmitExpression(entry.Value);
				EmitCopyIfUnit(entry.Value.Type);
				Emit(OpCode.DictSet);
			}
			if (skip >= 0)
				Patch(skip, Position);
		}
		if (spreads >= 0)
		{
			Emit(OpCode.LoadLocal, spreads);
			Emit(OpCode.Swap);
			Emit(OpCode.DictMerge);
		}
	}

	/// <summary>
	/// B5b1/B5b2: встроенная индексация (spec §3). Для <c>list</c>/<c>array</c> на стек
	/// кладутся цель и индекс <c>i32</c> — <c>ListGet</c>; для <c>str</c> — <c>StrGet</c>
	/// (результат <c>char</c>). Для <c>dict</c> — цель и ключ, <c>DictGet</c>; отсутствующий
	/// ключ даёт панику. Отрицательный индекс нормализует VM.
	/// </summary>
	private void EmitIndex(BoundIndexExpression index)
	{
		EmitExpression(index.Target);
		EmitExpression(index.Index);
		Emit(index.Safe ? OpCode.SafeIndex : index.Target.Type switch
		{
			BuiltinGenericType { BuiltinKind: BuiltinGenericKind.Dict } => OpCode.DictGet,
			PrimitiveType { Primitive: PrimitiveKind.Str } => OpCode.StrGet,
			_ => OpCode.ListGet,
		});
	}

	/// <summary>
	/// B5b2: срез <c>target[start..end]</c>. На стек кладутся цель, начало и конец <c>i32</c>,
	/// затем <c>Slice</c> с флагом включительного конца (1/0). VM нормализует отрицательные
	/// границы, проверяет диапазон (паника) и копирует элементы в новый <c>list&lt;T&gt;</c>/<c>str</c>.
	/// </summary>
	private void EmitSlice(BoundSliceExpression slice)
	{
		EmitExpression(slice.Target);
		EmitExpression(slice.Start);
		// Открытый конец `xs[a..]`: длину знает VM, поэтому кладём только начало.
		if (slice.End is null)
		{
			if (slice.Step is null)
			{
				Emit(OpCode.SliceFrom);
				return;
			}

			EmitExpression(slice.Step);
			Emit(OpCode.SliceStepFrom);
			return;
		}

		EmitExpression(slice.End);
		if (slice.Step is null)
		{
			Emit(OpCode.Slice, slice.Inclusive ? 1 : 0);
			return;
		}

		EmitExpression(slice.Step);
		Emit(OpCode.SliceStep, slice.Inclusive ? 1 : 0);
	}

	/// <summary>
	/// Запись по встроенному индексу (spec §5): <c>xs[i] = v</c> кладёт цель, индекс и значение,
	/// затем <c>ListSet</c> (стек пуст). Для <c>dict</c> — <c>DictSet</c> оставляет словарь,
	/// поэтому за ним идёт <c>Pop</c>. Значения unit копируются (value-семантика).
	/// </summary>
	private void EmitIndexStore(BoundIndexStore store)
	{
		EmitExpression(store.Target);
		EmitExpression(store.Index);
		EmitCopyIfUnit(store.Index.Type);
		EmitExpression(store.Value);
		EmitCopyIfUnit(store.Value.Type);
		if (store.Target.Type is BuiltinGenericType { BuiltinKind: BuiltinGenericKind.Dict })
		{
			Emit(OpCode.DictSet);
			Emit(OpCode.Pop);
			return;
		}

		Emit(OpCode.ListSet);
	}

	/// <summary>
	/// Типы ключа и значения из типа литерала (<c>dict&lt;K, V&gt;</c>). Ошибка типа сюда не
	/// доходит, но на всякий случай используется <c>object</c>.
	/// </summary>
	private static (KernType Key, KernType Value) DictionaryTypesOf(KernType type) =>
		type is BuiltinGenericType { BuiltinKind: BuiltinGenericKind.Dict, Arguments.Count: 2 } dict
			? (dict.Arguments[0], dict.Arguments[1])
			: (PrimitiveType.Object, PrimitiveType.Object);
}
