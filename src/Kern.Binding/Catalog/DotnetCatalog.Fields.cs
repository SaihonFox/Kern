using System.Reflection;
using Kern.Vm.Native;

namespace Kern.Binding.Catalog;

public static partial class DotnetCatalog
{
	/// <summary>
	/// Открытые статические поля и константы перечислений (<c>Math.PI</c>,
	/// <c>String.Empty</c>, <c>FileMode.Create</c>): читаются как свойство-геттер.
	/// </summary>
	private static void ImportStaticFields(
		Type type,
		string typeName,
		IReadOnlyList<string>? typeParameters,
		List<NativeFunctionDescriptor> members,
		List<SkippedClrMember> skipped)
	{
		if (type.IsInterface)
			return;
		foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
		{
			if (field.IsSpecialName || field.DeclaringType == typeof(object))
				continue;
			if (TryBuildField(field, type, typeName, typeParameters, out NativeFunctionDescriptor? descriptor))
				members.Add(descriptor!);
			else
				skipped.Add(DescribeSkip(field, typeName, typeParameters));
		}
	}

	/// <summary>Статическое поле CLR → targetless getter с ключом <c>dotnet:Owner|Field|g|1|</c>.</summary>
	internal static bool TryBuildField(
		FieldInfo field,
		Type owner,
		string ownerName,
		IReadOnlyList<string>? typeParameters,
		out NativeFunctionDescriptor? descriptor)
	{
		descriptor = null;
		if (!field.IsStatic)
			return false;
		if (!TryMap(field.FieldType, ownerName, typeParameters, out string fieldType))
			return false;

		string key = NativeKey.Create("dotnet:" + owner.FullName, field.Name, NativeMemberKind.PropertyGet,
			isStatic: true, []);
		descriptor = new NativeFunctionDescriptor
		{
			Name = field.Name,
			Owner = ownerName,
			OwnerIsModule = false,
			Kind = NativeMemberKind.PropertyGet,
			IsStatic = true,
			IsStaticMember = true,
			ReturnType = fieldType,
			Parameters = [],
			KeyTypes = [],
			GenericParameters = typeParameters ?? [],
			NativeKey = key,
			Field = field,
		};
		return true;
	}
}
