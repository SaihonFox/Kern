using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Security;

/// <summary>
/// Читает <c>collection&lt;u8&gt;</c> (<c>list&lt;u8&gt;</c> или <c>array&lt;u8&gt;</c>)
/// в новый массив байтов. Исходная коллекция принадлежит вызывающему коду.
/// </summary>
internal static class ByteArguments
{
	public static byte[] From(KValue value, string name)
	{
		KValue[] items;
		switch (value.Ref)
		{
			case KList list:
				items = [.. list.Items];
				break;
			case KArray array:
				items = [.. array.Items];
				break;
			default:
				throw new KernPanic(
					$"{name}: ожидался list<u8> или array<u8>, получено {value.TypeName}");
		}

		var bytes = new byte[items.Length];
		for (var index = 0; index < items.Length; index++)
		{
			if (items[index].Kind != ValueKind.U8)
				throw new KernPanic(
					$"{name}: элементы должны быть u8, получено {items[index].TypeName}");
			bytes[index] = items[index].AsU8;
		}
		return bytes;
	}
}
