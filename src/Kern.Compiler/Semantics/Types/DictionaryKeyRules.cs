using Kern.Compiler.Semantics.Declarations;

namespace Kern.Compiler.Semantics.Types;

/// <summary>Проверка хэшируемости ключа словаря (spec §3, §16).</summary>
internal static class DictionaryKeyRules
{
	public static bool IsHashable(KernType type) => IsHashable(type, []);

	private static bool IsHashable(KernType type, HashSet<TypeSymbol> visiting) => type switch
	{
		PrimitiveType primitive => NumericInfo.TryGet(primitive.Primitive, out _) ||
			primitive.Primitive is PrimitiveKind.Bool or PrimitiveKind.Char or PrimitiveKind.Str,
		ClassType or TypeParameterType or ErrorType => true,
		NullableType nullable => IsHashable(nullable.Underlying, visiting),
		UnitType unit => IsHashableUnit(unit, visiting),
		_ => false,
	};

	private static bool IsHashableUnit(UnitType unit, HashSet<TypeSymbol> visiting)
	{
		if (!visiting.Add(unit.Symbol))
			return true;

		try
		{
			var substitution = new Dictionary<string, KernType>(StringComparer.Ordinal);
			foreach (var (name, argument) in unit.Symbol.GenericParameterNames.Zip(unit.Arguments))
				substitution[name] = argument;
			var members = unit.Symbol.Members;
			var fields = members.OwnFields.Concat(
				members.OwnProperties.Select(property => property.BackingField).OfType<FieldSymbol>());
			return fields.All(field => field.IsStatic ||
				IsHashable(TypeSubstitution.Apply(field.Type, substitution), visiting));
		}
		finally
		{
			visiting.Remove(unit.Symbol);
		}
	}

	public static KernType? FindInvalidKey(KernType type)
	{
		if (type is BuiltinGenericType { BuiltinKind: BuiltinGenericKind.Dict, Arguments.Count: 2 } dictionary &&
			!IsHashable(dictionary.Arguments[0]))
			return dictionary.Arguments[0];

		return type switch
		{
			BuiltinGenericType builtin => builtin.Arguments.Select(FindInvalidKey).FirstOrDefault(key => key is not null),
			ClassType instance => instance.Arguments.Select(FindInvalidKey).FirstOrDefault(key => key is not null),
			UnitType unit => unit.Arguments.Select(FindInvalidKey).FirstOrDefault(key => key is not null),
			NullableType nullable => FindInvalidKey(nullable.Underlying),
			UnionType union => union.Alternatives.Select(FindInvalidKey).FirstOrDefault(key => key is not null),
			TupleType tuple => tuple.Elements.Select(element => FindInvalidKey(element.Type)).FirstOrDefault(key => key is not null),
			FunctionType function => FindInvalidKey(function.ReturnType) ??
				function.Parameters.Select(FindInvalidKey).FirstOrDefault(key => key is not null),
			_ => null,
		};
	}

	public static string Message(KernType keyType) =>
		$"Тип ключа '{keyType}' не хэшируем: нужен примитив, str, класс или unit с хэшируемыми полями";
}
