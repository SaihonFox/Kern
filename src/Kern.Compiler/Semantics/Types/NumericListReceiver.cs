using Kern.Compiler.Semantics.Types.Conversions;

namespace Kern.Compiler.Semantics.Types;

/// <summary>Только для приёмника расширения. Обычные списки остаются инвариантными.</summary>
internal static class NumericListReceiver
{
	// Точное совпадение, inum/fnum, num, свободный параметр. -1 означает отсутствие правила.
	public static int Rank(KernType? pattern, KernType? actual)
	{
		if (pattern is not BuiltinGenericType { BuiltinKind: BuiltinGenericKind.List, Arguments: [var target] } ||
			actual is not BuiltinGenericType { BuiltinKind: BuiltinGenericKind.List, Arguments: [var element] })
			return -1;
		if (target.Equals(element))
			return 0;
		if (target is TypeParameterType)
			return 3;
		if (target is not PrimitiveType { Primitive: PrimitiveKind.Inum or PrimitiveKind.Fnum or PrimitiveKind.Num } family)
			return -1;

		bool Matches(KernType type) => type is PrimitiveType primitive &&
			(primitive == family || NumericRules.IsWidening(primitive.Primitive, family.Primitive));
		if (!Matches(element) && !(element is TypeParameterType parameter && parameter.Constraints.Any(Matches)))
			return -1;
		return family.Primitive == PrimitiveKind.Num ? 2 : 1;
	}

	public static bool Widens(KernType? pattern, KernType? actual) => Rank(pattern, actual) is 1 or 2;
}
