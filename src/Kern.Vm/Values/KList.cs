using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Types;

namespace Kern.Vm.Values;

/// <summary>Список <c>list&lt;T&gt;</c>: изменяемый, элементы — <see cref="KValue"/>.</summary>
public sealed class KList
{
	public KList(KType? elementType = null, IEnumerable<KValue>? items = null)
	{
		ElementType = elementType;
		Items = items is null ? [] : [.. items];
	}

	/// <summary>Reified-тип элемента; <c>null</c> — тип не сохранён (пустой литерал без вывода).</summary>
	public KType? ElementType { get; }

	public List<KValue> Items { get; }

	public int Count => Items.Count;

	public KValue this[int index]
	{
		get
		{
			if ((uint)index >= (uint)Items.Count)
				throw new KernPanic($"индекс {index} вне списка (длина {Items.Count})");
			return Items[index];
		}
		set
		{
			if ((uint)index >= (uint)Items.Count)
				throw new KernPanic($"индекс {index} вне списка (длина {Items.Count})");
			CheckWrite(value);
			Items[index] = value;
		}
	}

	public void Add(KValue value)
	{
		CheckWrite(value);
		Items.Add(value);
	}

	// Защита принадлежит самому списку: ссылка на приёмник может покинуть расширение.
	private KPrimType? _writeType;

	internal void GuardElement(KPrimType type) => _writeType ??= type;

	private void CheckWrite(KValue value)
	{
		if (_writeType is not { } expected)
			return;
		bool valid = expected.Prim switch
		{
			PrimKind.Num => value.IsNumber,
			PrimKind.INum => value.IsInteger,
			PrimKind.FNum => value.IsFloat,
			_ => value.TypeName == expected.Canonical
		};
		if (!valid)
			throw new KernPanic($"Нельзя записать {value.TypeName} в list<{expected.Canonical}>");
	}

	public override string ToString() => $"list<{ElementType?.Canonical ?? "object"}>({Items.Count})";
}
