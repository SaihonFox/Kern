using Kern.Binding.Attributes;
using Kern.Binding.Formatting;
using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Core;

/// <summary>Примитивы раскладки VM для сгенерированных методов. Слоты включают поля базовых типов.</summary>
[KernType("derive_slots")]
public static class DeriveSlots
{
	private static KObject ObjectOf(KValue value) =>
		value.Ref as KObject ?? throw new KernPanic("derive: ожидался экземпляр типа");

	private static KObject Slot(KValue value, int index)
	{
		var obj = ObjectOf(value);
		return (uint)index < (uint)obj.FieldCount ? obj : throw new KernPanic("derive: неверный номер поля");
	}

	[KernStatic]
	public static int Count(KValue value) => ObjectOf(value).FieldCount;

	[KernStatic]
	public static string Name(KValue value) => ObjectOf(value).Type.Definition.Name;

	[KernStatic]
	public static string Field(KValue value, int index)
	{
		var field = Slot(value, index).Type.Definition.Fields[index];
		return field.Flags.HasFlag(MemberFlags.Padding) ? "" : field.Name;
	}

	[KernStatic]
	public static string Repr(KValue value, int index) => KernFormat.Debug(Slot(value, index).GetField(index));

	[KernStatic]
	public static ulong Seed(KValue value) => KValueMath.TypeHash(ObjectOf(value));

	[KernStatic]
	public static ulong Mix(ulong state, ulong value) => KValueMath.Mix(state, value);

	[KernStatic]
	public static ulong Digest(KValue value, int index) => KValueMath.StructuralHash64(Slot(value, index).GetField(index));

	[KernStatic]
	public static int Order(KValue a, KValue b) =>
		System.Math.Sign(string.CompareOrdinal(ObjectOf(a).Type.Canonical, ObjectOf(b).Type.Canonical));

	[KernStatic]
	public static int CompareAt(KValue a, KValue b, int index) =>
		KValueMath.StructuralCompare(Slot(a, index).GetField(index), Slot(b, index).GetField(index));
}
