using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Test;

/// <summary>Генератор значений и кандидатов для уменьшения контрпримера.</summary>
[KernType("test_generator", GenericArity = 1)]
public sealed class PropertyGenerator
{
	private PropertyGenerator(Func<System.Random, KValue> sample, Func<KValue, IEnumerable<KValue>> shrink)
	{
		Sample = sample;
		Shrink = shrink;
	}

	internal Func<System.Random, KValue> Sample { get; }
	internal Func<KValue, IEnumerable<KValue>> Shrink { get; }

	internal static PropertyGenerator Integers(int min, int max)
	{
		if (min > max)
			throw new KernPanic("test.gen_i32: min должен быть не больше max");

		int target = System.Math.Clamp(0, min, max);
		return new(
			random => KValue.I32((int)random.NextInt64(min, (long)max + 1)),
			value => Towards(value.AsI32, target).Select(KValue.I32));
	}

	internal static PropertyGenerator Booleans() => new(
		random => KValue.Bool(random.Next(2) != 0),
		value => value.AsBool ? [KValue.Bool(false)] : []);

	internal static PropertyGenerator Strings(int maxLength)
	{
		CheckLength("gen_str", maxLength);
		return new(
			random => KValue.Str(string.Create(random.Next(maxLength + 1), random, static (buffer, source) =>
			{
				for (int index = 0; index < buffer.Length; index++)
					buffer[index] = (char)source.Next(32, 127);
			})),
			value => ShrinkString(value.AsStr));
	}

	internal static PropertyGenerator Lists(PropertyGenerator element, KType elementType, int maxLength)
	{
		CheckLength("gen_list", maxLength);
		return new(
			random =>
			{
				int length = random.Next(maxLength + 1);
				var list = new KList(elementType);
				for (int index = 0; index < length; index++)
					list.Add(element.Sample(random));
				return KValue.Obj(list);
			},
			value => ShrinkList((KList)value.Ref!, element));
	}

	private static void CheckLength(string name, int maxLength)
	{
		if (maxLength is < 0 or > 128)
			throw new KernPanic($"test.{name}: max_length должен быть от 0 до 128");
	}

	private static IEnumerable<int> Towards(int value, int target)
	{
		long distance = (long)value - target;
		if (distance == 0)
			yield break;

		yield return target;
		for (long step = distance / 2; step != 0; step /= 2)
			yield return (int)(value - step);
	}

	private static IEnumerable<KValue> ShrinkString(string value)
	{
		foreach ((int start, int count) in Removals(value.Length))
			yield return KValue.Str(value.Remove(start, count));
		for (int index = 0; index < value.Length; index++)
			foreach (int replacement in Towards(value[index], 32))
				yield return KValue.Str(string.Concat(value.AsSpan(0, index), [(char)replacement], value.AsSpan(index + 1)));
	}

	private static IEnumerable<KValue> ShrinkList(KList list, PropertyGenerator element)
	{
		foreach ((int start, int count) in Removals(list.Count))
		{
			var shorter = new KList(list.ElementType, list.Items);
			shorter.Items.RemoveRange(start, count);
			yield return KValue.Obj(shorter);
		}

		for (int index = 0; index < list.Count; index++)
		{
			foreach (KValue replacement in element.Shrink(list[index]))
			{
				var copy = new KList(list.ElementType, list.Items);
				copy[index] = replacement;
				yield return KValue.Obj(copy);
			}
		}
	}

	private static IEnumerable<(int Start, int Count)> Removals(int length)
	{
		for (int count = length; count > 0; count /= 2)
			for (int start = 0; start + count <= length; start += count)
				yield return (start, count);
	}
}
