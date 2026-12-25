using System.Reflection;

namespace Kern.Binding.Catalog;

/// <summary>Пропущенная сигнатура CLR. Сохраняется только в каталоге текущей компиляции.</summary>
public sealed record SkippedClrMember(string Name, bool Static, int Arity, string Description);

public static partial class DotnetCatalog
{
	private static SkippedClrMember DescribeSkip(MethodBase member, string owner, IReadOnlyList<string>? parameters)
	{
		var method = member as MethodInfo;
		string name = method is null ? owner : method.IsSpecialName ? method.Name[4..] : method.Name;
		var generics = method is null ? parameters ?? [] : CombineGenericParameters(parameters, MethodTypeParameters(method));
		var args = member.GetParameters();
		string reason;
		if (method is not null && !TryMap(method.ReturnType, owner, generics, out _))
			reason = $"возвращаемый тип {method.ReturnType}";
		else
		{
			var argument = args.FirstOrDefault(p => !TryMapParameter(p, owner, generics, out _, out _));
			reason = argument is null ? "сигнатура CLR" : $"тип {argument.ParameterType} параметра '{argument.Name}'";
		}
		string signature = string.Join(", ", args.Select(p => $"{p.ParameterType.Name} {p.Name}"));
		string display = method is null ? owner : $"{owner}.{name}";
		return new(name, member.IsStatic || method is null, args.Length,
			$"{display}({signature}) — не поддерживается {reason}");
	}

	private static SkippedClrMember DescribeSkip(FieldInfo field, string owner, IReadOnlyList<string>? parameters)
	{
		string reason = TryMap(field.FieldType, owner, parameters ?? [], out _)
			? "поле CLR"
			: $"тип поля {field.FieldType}";
		return new SkippedClrMember(field.Name, true, 0,
			$"{owner}.{field.Name} — не поддерживается {reason}");
	}
}
