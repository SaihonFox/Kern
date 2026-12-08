using Kern.Binding.Attributes;
using Kern.Binding.Formatting;
using Kern.Binding.Values;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Test;

public static partial class TestModule
{
	private const int DefaultPropertyCases = 100;
	private const int MaxShrinkAttempts = 256;

	/// <summary>Генератор целых чисел из включительного диапазона.</summary>
	[KernMember]
	[KernName("gen_i32")]
	[KernReturn("test_generator<i32>")]
	public static KValue GenI32(int min, int max) => BoxGenerator(PropertyGenerator.Integers(min, max));

	/// <summary>Генератор значений true и false.</summary>
	[KernMember]
	[KernReturn("test_generator<bool>")]
	public static KValue GenBool() => BoxGenerator(PropertyGenerator.Booleans());

	/// <summary>Генератор строк из печатных ASCII-символов длиной до max_length.</summary>
	[KernMember]
	[KernReturn("test_generator<str>")]
	public static KValue GenStr(int maxLength) => BoxGenerator(PropertyGenerator.Strings(maxLength));

	/// <summary>Генератор списков с элементами из переданного генератора.</summary>
	[KernMember]
	[KernReturn("test_generator<list<T>>")]
	public static KValue GenList<T>(
		[KernParameterType("test_generator<T>")] KValue element, int maxLength, [KernTypeArgs] KType[] types) =>
		BoxGenerator(PropertyGenerator.Lists(RequireGenerator(element), types[0], maxLength));

	/// <summary>Проверяет свойство на 100 входах со случайным seed.</summary>
	[KernMember]
	public static void ForAll<T>(Interpreter interpreter,
		[KernParameterType("test_generator<T>")] KValue generator, KFunc<T, bool> property) =>
		ForAll(interpreter, generator, property, DefaultPropertyCases);

	/// <summary>Проверяет свойство на заданном числе входов со случайным seed.</summary>
	[KernMember]
	public static void ForAll<T>(Interpreter interpreter,
		[KernParameterType("test_generator<T>")] KValue generator, KFunc<T, bool> property, int cases) =>
		ForAll(interpreter, generator, property, cases, System.Random.Shared.Next());

	/// <summary>Проверяет свойство с явным seed и уменьшает первый контрпример.</summary>
	[KernMember]
	public static void ForAll<T>(Interpreter interpreter,
		[KernParameterType("test_generator<T>")] KValue generator, KFunc<T, bool> property, int cases, int seed)
	{
		if (cases is < 1 or > 10_000)
			throw new KernPanic("test.for_all: cases должен быть от 1 до 10000");

		PropertyGenerator values = RequireGenerator(generator);
		var random = new System.Random(seed);
		for (int run = 1; run <= cases; run++)
		{
			KValue input = values.Sample(random);
			string? failure = CheckProperty(interpreter, property.Raw, input);
			if (failure is null)
				continue;

			var (smallest, explanation) = Shrink(interpreter, property.Raw, values, input, failure);
			throw new KernPanic(
				$"test.for_all: seed={seed}, прогон {run}/{cases}, контрпример {KernFormat.Value(smallest)}: {explanation}");
		}
	}

	private static (KValue Input, string Explanation) Shrink(
		Interpreter interpreter, KFunc property, PropertyGenerator values, KValue input, string explanation)
	{
		int attempts = 0;
		while (attempts < MaxShrinkAttempts)
		{
			bool smallerFailure = false;
			foreach (KValue candidate in values.Shrink(input))
			{
				if (attempts++ == MaxShrinkAttempts)
					break;
				string? failure = CheckProperty(interpreter, property, candidate);
				if (failure is null)
					continue;

				input = candidate;
				explanation = failure;
				smallerFailure = true;
				break;
			}

			if (!smallerFailure)
				break;
		}

		return (input, explanation);
	}

	private static string? CheckProperty(Interpreter interpreter, KFunc property, KValue input)
	{
		try
		{
			// Свойство может менять полученный список, а генератору нужен исходный вход.
			return property.Invoke(interpreter, CopyGeneratedValue(input)).AsBool ? null : "свойство вернуло false";
		}
		catch (KernPanic failure)
		{
			return failure.Message;
		}
	}

	private static KValue CopyGeneratedValue(KValue value) => value.Ref is KList list
		? KValue.Obj(new KList(list.ElementType, list.Items.Select(CopyGeneratedValue)))
		: value;

	private static KValue BoxGenerator(PropertyGenerator generator) => KValue.Obj(new KNativeBox(generator));

	private static PropertyGenerator RequireGenerator(KValue value) =>
		(value.Ref as KNativeBox)?.Value as PropertyGenerator ??
		throw new KernPanic("test: ожидался генератор значений");
}
