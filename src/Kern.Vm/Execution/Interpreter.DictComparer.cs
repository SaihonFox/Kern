using Kern.Bytecode;
using Kern.Vm.Types;

namespace Kern.Vm.Execution;

public sealed partial class Interpreter
{
	private void ValidateDictionaryKey(TypeSig signature, KType keyType)
	{
		// Конкретные типы проверяет компилятор. Старые .kbc могли стирать generic-ключ в object.
		if (HasTypeParameter(signature) && !IsHashableDictionaryKey(keyType))
			throw new KernPanic($"Тип ключа '{keyType}' не хэшируем");
	}

	private static bool HasTypeParameter(TypeSig signature) => signature switch
	{
		TypeSig.ParamSig => true,
		TypeSig.NamedSig named => named.Args.Any(HasTypeParameter),
		TypeSig.NullableSig nullable => HasTypeParameter(nullable.Inner),
		TypeSig.TupleSig tuple => tuple.Items.Any(HasTypeParameter),
		TypeSig.UnionSig union => union.Members.Any(HasTypeParameter),
		TypeSig.FuncSig function => HasTypeParameter(function.Return) || function.Params.Any(HasTypeParameter),
		_ => false,
	};

	private bool IsHashableDictionaryKey(KType keyType, HashSet<TypeDef>? visiting = null)
	{
		switch (keyType)
		{
			case KPrimType primitive:
				return primitive.Prim is PrimKind.Bool or PrimKind.Char or PrimKind.Str or >= PrimKind.I8 and <= PrimKind.Num;
			case KNullableType nullable:
				return IsHashableDictionaryKey(nullable.Inner, visiting);
			case KClassType { Definition.Kind: TypeDefKind.Class }:
				return true;
			case KClassType { Definition.Kind: TypeDefKind.Unit or TypeDefKind.ImmutableUnit } unit:
				visiting ??= [];
				if (!visiting.Add(unit.Definition))
					return true;
				try
				{
					return unit.Definition.Fields.All(field => (field.Flags & MemberFlags.Static) != 0 ||
						IsHashableDictionaryKey(Types.FromSig(field.Type, unit), visiting));
				}
				finally
				{
					visiting.Remove(unit.Definition);
				}
			default:
				return false;
		}
	}

	/// <summary>
	/// Q23: если у типа ключа есть <c>op hash</c>/<c>op ==</c>, словарь получает компаратор,
	/// который вызывает их в VM. Иначе остаётся стандартное сравнение <see cref="Values.KValue"/>.
	/// </summary>
	private IEqualityComparer<Values.KValue>? DictionaryKeyComparer(KType keyType)
	{
		if (keyType is not KClassType { Definition: { } definition })
			return null;

		FunctionDef? hash = FindOperator(definition, "hash", 1, []);
		FunctionDef? equals = FindOperator(definition, "==", 2, []);
		return hash is null && equals is null
			? null
			: new Values.KernDictComparer(this, hash, equals);
	}

	private FunctionDef? FindOperator(
		TypeDef definition,
		string name,
		int parameterCount,
		HashSet<TypeDef> visiting)
	{
		if (!visiting.Add(definition))
			return null;

		foreach (int index in definition.Methods)
		{
			FunctionDef function = Module.FunctionPool[index];
			if (function.Name == name &&
				(function.Flags & MemberFlags.Static) == 0 &&
				function.ParamTypes.Length == parameterCount)
			{
				return function;
			}
		}

		foreach (TypeSig parent in definition.Parents)
		{
			try
			{
				if (Types.FromSig(parent) is KClassType parentType &&
					FindOperator(parentType.Definition, name, parameterCount, visiting) is { } inherited)
				{
					return inherited;
				}
			}
			catch (InvalidOperationException)
			{
				// Повреждённая ссылка на родителя: оставляем стандартное сравнение.
			}
		}

		return null;
	}
}
