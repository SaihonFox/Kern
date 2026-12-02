using System.Reflection;
using System.Text;
using Kern.Binding.Catalog;
using Kern.Compiler.Semantics.Types;
using Kern.Runtime.Reflection;
using Kern.Vm.Native;

namespace Kern.Tools.ApiReference;

internal static class Program
{
	private static readonly string[] AssemblyNames =
	[
		"Kern.Runtime", "Kern.Lib.Backend", "Kern.Lib.Db",
		"Kern.Lib.Di", "Kern.Lib.Ffi", "Kern.Lib.Transpile"
	];

	private static int Main(string[] args)
	{
		if (args is not [var destination])
		{
			Console.Error.WriteLine("Укажите папку для справочника.");
			return 2;
		}

		Console.OutputEncoding = Encoding.UTF8;
		var assemblies = AssemblyNames.Select(name => Assembly.Load(new AssemblyName(name))).ToArray();
		var catalog = NativeCatalog.Scan(assemblies);
		foreach (string diagnostic in catalog.Diagnostics)
			Console.Error.WriteLine(diagnostic);
		if (catalog.Diagnostics.Count > 0)
			return 1;

		Directory.CreateDirectory(destination);
		int documented = 0;
		int typeCount = 0;
		foreach (Assembly assembly in assemblies)
		{
			string name = assembly.GetName().Name!;
			var xml = XmlDocumentation.Load(Path.ChangeExtension(assembly.Location, ".xml"));
			using var sources = new SourceLinks(assembly.Location, destination);
			var output = new StringBuilder()
				.AppendLine($"# {name}")
				.AppendLine()
				.AppendLine("[Справочник Kern](README.md) · [Обозначения сигнатур](README.md#обозначения)")
				.AppendLine()
				.AppendLine("Сигнатуры получены из каталога компилятора. Порядок параметров соответствует порядку аргументов вызова.");
			var modules = catalog.Modules.Where(module => module.ClrType.Assembly == assembly)
				.OrderBy(module => module.Name, StringComparer.Ordinal).ToArray();
			var types = catalog.Types.Where(type => type.ClrType.Assembly == assembly)
				.GroupBy(type => type.ClrType == typeof(TypeMembers) ? "type" : type.Name, StringComparer.Ordinal)
				.OrderBy(group => group.Key, StringComparer.Ordinal).ToArray();
			typeCount += types.Length;
			output.AppendLine().AppendLine("## Указатель").AppendLine();
			foreach (var module in modules)
				output.AppendLine($"- [`{module.Name}`](#{Anchor(module.Name)})");
			foreach (var group in types)
				output.AppendLine($"- [`{group.Key}`](#{Anchor(group.Key)})");

			foreach (var module in modules)
			{
				output.AppendLine().AppendLine($"## {module.Name}").AppendLine();
				AppendSections(output, xml.Type(module.ClrType));
				foreach (var member in Sorted(module.Functions))
					AppendMember(output, member, null, xml, sources);
			}

			foreach (var group in types)
			{
				var type = group.First();
				output.AppendLine().AppendLine($"## {group.Key}").AppendLine()
					.AppendLine($"Тип `{group.Key}{Generics(type.GenericParameterNames)}`.");
				string[] parents = [.. group.SelectMany(part => part.Parents).Distinct(StringComparer.Ordinal)];
				if (parents.Length > 0)
					output.AppendLine($"Родители: {string.Join(", ", parents.Select(Code))}.");
				output.AppendLine();
				foreach (var part in group)
					AppendSections(output, xml.Type(part.ClrType));
				foreach (var member in Sorted(group.SelectMany(part => part.Members)))
					AppendMember(output, member, type, xml, sources);
			}

			documented += modules.Sum(module => module.Functions.Count) +
				types.SelectMany(group => group).Sum(type => type.Members.Count);
			string document = (output.ToString().TrimEnd() + "\n").ReplaceLineEndings("\r\n");
			File.WriteAllText(Path.Combine(destination, name + ".md"), document, new UTF8Encoding(false));
		}

		if (documented != catalog.Functions.Count)
			throw new InvalidOperationException($"В справочнике {documented} из {catalog.Functions.Count} записей каталога.");
		Console.WriteLine($"Модулей: {catalog.Modules.Count}. Типов: {typeCount}. Сигнатур: {documented}.");
		return 0;
	}

	private static string Anchor(string name) => name.Replace(".", "", StringComparison.Ordinal);

	private static IEnumerable<NativeFunctionDescriptor> Sorted(IEnumerable<NativeFunctionDescriptor> members) =>
		members.OrderBy(member => member.Name, StringComparer.Ordinal)
			.ThenBy(member => member.Kind)
			.ThenBy(member => member.NativeKey, StringComparer.Ordinal);

	private static string Code(string value) => $"`{value}`";

	private static string Generics(IEnumerable<string> names)
	{
		string arguments = string.Join(", ", names);
		return arguments.Length == 0 ? "" : $"<{arguments}>";
	}

	private static void AppendMember(
		StringBuilder output, NativeFunctionDescriptor member, NativeTypeDescriptor? type,
		XmlDocumentation xml, SourceLinks sources)
	{
		string name = member.IsStaticMember || member.OwnerIsModule
			? member.Owner + "." + member.Name
			: member.Name;
		var (returnType, parameterTypes) = KernSignature(member, type);
		string parameters = string.Join(", ", member.Parameters.Select((parameter, index) =>
			$"{(parameter.IsVararg ? "..." : "")}{(parameter.IsByRef ? "*" : "")}{parameterTypes[index]} {parameter.Name}"));
		var genericNames = member.Kind == NativeMemberKind.Constructor || member.IsStaticMember
			? member.GenericParameters
			: member.GenericParameters.Skip(type?.GenericArity ?? 0);
		string signature = member.Kind switch
		{
			NativeMemberKind.PropertyGet => $"{name} -> {returnType} (get)",
			NativeMemberKind.PropertySet => $"{name} = {parameters} -> {returnType} (set)",
			_ => $"{name}{Generics(genericNames)}({parameters}) -> {returnType}",
		};
		string kind = member.Kind switch
		{
			NativeMemberKind.Constructor => "Конструктор",
			NativeMemberKind.PropertyGet or NativeMemberKind.PropertySet => "Свойство",
			_ when member.Operator is not null => $"Оператор `{member.Operator}`",
			_ when member.OwnerIsModule => "Функция",
			_ when member.IsStaticMember => "Статический метод",
			_ => "Метод",
		};
		output.AppendLine($"### {Code(signature)}").AppendLine().AppendLine(kind + ".");
		if (member.Capabilities.Count > 0)
			output.AppendLine($"Разрешения: {string.Join(", ", member.Capabilities.Select(Code))}.");
		output.AppendLine();
		AppendSections(output, xml.Method(member.Method));
		if (sources.ForMethod(member.Method) is { } source)
			output.AppendLine(source).AppendLine();
	}

	private static (string ReturnType, string[] Parameters) KernSignature(
		NativeFunctionDescriptor member, NativeTypeDescriptor? type)
	{
		string[] parameters = [.. member.Parameters.Select(parameter => parameter.Type)];
		if (type is null)
			return (member.ReturnType, parameters);

		if (member.Kind == NativeMemberKind.Constructor && member.GenericParameters.Count > 0)
			return (type.Name + Generics(member.GenericParameters), parameters);
		if (member.SelfType is null || !TypeCatalog.TryGetBuiltin(type.Name, out var kind))
			return (member.ReturnType, parameters);

		var arguments = type.GenericParameterNames.Select(name => new TypeParameterType(name, [])).ToArray();
		var receiver = new BuiltinGenericType(kind, arguments);
		KernType[] argumentTypes = [];
		if ((kind is BuiltinGenericKind.Array or BuiltinGenericKind.List) &&
			member.Name is "map" or "filter" && parameters is ["object"])
		{
			KernType result = member.Name == "map" ? new TypeParameterType("U", []) : PrimitiveType.Bool;
			var callback = new FunctionType([arguments[0]], result);
			argumentTypes = [callback];
			parameters[0] = callback.ToString();
		}
		else if (member.Kind == NativeMemberKind.Method && !(kind == BuiltinGenericKind.Shared && member.Name == "update") &&
			BuiltinMemberSignatures.ElementParameterType(receiver, member.Name) is { } element)
		{
			for (int index = 0; index < parameters.Length; index++)
				if (parameters[index] == "object")
					parameters[index] = element.ToString();
		}

		var returned = member.Kind != NativeMemberKind.PropertySet
			? BuiltinMemberSignatures.ResolveReturnType(receiver, member.Name, argumentTypes, out _)
			: null;
		return (returned?.ToString() ?? member.ReturnType, parameters);
	}

	private static void AppendSections(StringBuilder output, IEnumerable<string> sections)
	{
		foreach (string section in sections)
			output.AppendLine(section).AppendLine();
	}
}
