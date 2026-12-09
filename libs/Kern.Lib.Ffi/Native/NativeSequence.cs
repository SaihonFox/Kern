using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Ffi.Native;

/// <summary>Единый доступ к <c>list&lt;T&gt;</c>/<c>array&lt;T&gt;</c> для FFI-массивов.</summary>
internal static class NativeSequence
{
	public static bool TryGetCount(KValue value, out int count)
	{
		switch (value.Ref)
		{
			case KList list:
				count = list.Count;
				return true;
			case KArray array:
				count = array.Length;
				return true;
			default:
				count = 0;
				return false;
		}
	}

	public static int RequireCount(KValue value, string context)
	{
		if (!TryGetCount(value, out int count))
			throw new KernPanic($"ffi: {context} ожидает list или array, получено {value.TypeName}");
		return count;
	}

	public static KValue Get(KValue value, int index) => value.Ref switch
	{
		KList list => list[index],
		KArray array => array[index],
		_ => throw new KernPanic($"ffi: {value.TypeName} не является массивом"),
	};

	public static void Set(KValue value, int index, KValue item)
	{
		switch (value.Ref)
		{
			case KList list:
				list[index] = item;
				break;
			case KArray array:
				array[index] = item;
				break;
			default:
				throw new KernPanic($"ffi: {value.TypeName} не является массивом");
		}
	}
}
