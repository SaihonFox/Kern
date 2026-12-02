using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Kern.Tools.ApiReference;

internal sealed class XmlDocumentation(Dictionary<string, XElement> entries)
{
	public static XmlDocumentation Load(string path)
	{
		if (!File.Exists(path))
			throw new FileNotFoundException("Соберите генератор с GenerateDocumentationFile=true.", path);

		var members = XDocument.Load(path).Root!.Element("members")!.Elements("member");
		return new XmlDocumentation(members.ToDictionary(member => member.Attribute("name")!.Value));
	}

	public IEnumerable<string> Type(Type type) => Sections("T:" + type.FullName);

	public IEnumerable<string> Method(MethodInfo? method)
	{
		if (method is null)
			return [];

		string generics = method.IsGenericMethodDefinition ? "``" + method.GetGenericArguments().Length : "";
		string parameters = string.Join(",", method.GetParameters().Select(parameter => FormatType(parameter.ParameterType)));
		string suffix = parameters.Length == 0 ? "" : $"({parameters})";
		return Sections($"M:{method.DeclaringType!.FullName!.Replace('+', '.')}.{method.Name}{generics}{suffix}");
	}

	private static string FormatType(Type type)
	{
		if (type.IsByRef)
			return FormatType(type.GetElementType()!) + "@";
		if (type.IsArray)
		{
			string dimensions = type.IsSZArray ? "" : string.Join(",", Enumerable.Repeat("0:", type.GetArrayRank()));
			return FormatType(type.GetElementType()!) + $"[{dimensions}]";
		}
		if (type.IsGenericParameter)
			return (type.DeclaringMethod is null ? "`" : "``") + type.GenericParameterPosition;
		if (type.IsGenericType)
		{
			string name = type.GetGenericTypeDefinition().FullName!.Replace('+', '.');
			return Regex.Replace(name, @"`\d+", "") + "{" +
				string.Join(",", type.GetGenericArguments().Select(FormatType)) + "}";
		}
		return type.FullName!.Replace('+', '.');
	}

	private IEnumerable<string> Sections(string id)
	{
		if (!entries.TryGetValue(id, out XElement? entry))
			yield break;

		foreach (XElement element in entry.Elements())
		{
			string text = Regex.Replace(string.Concat(element.Nodes().Select(Render)), @"\s+", " ").Trim();
			if (text.Length == 0)
				continue;
			string? formatted = element.Name.LocalName switch
			{
				"summary" or "remarks" => text,
				"param" => $"- `{element.Attribute("name")?.Value}` — {text}",
				"typeparam" => $"- `{element.Attribute("name")?.Value}` — {text}",
				"returns" => $"Возвращает {text}",
				"exception" => $"Ошибка: {text}",
				_ => null,
			};
			if (formatted is not null)
				yield return formatted;
		}
	}

	private static string Render(XNode node) => node switch
	{
		XText text => text.Value,
		XElement { Name.LocalName: "c" } code => $"`{code.Value}`",
		XElement { Name.LocalName: "paramref" or "typeparamref" } reference => $"`{reference.Attribute("name")?.Value}`",
		XElement { Name.LocalName: "see" } link => link.Attribute("langword")?.Value ?? link.Value,
		XElement element => string.Concat(element.Nodes().Select(Render)),
		_ => "",
	};
}
