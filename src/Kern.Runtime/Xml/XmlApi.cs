using System.Xml;
using System.Xml.Linq;
using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Xml;

/// <summary>
/// <c>kern.xml</c> (spec §18): разбор XML через <see cref="XElement"/> и нативный handle-тип
/// <c>xml_node</c> с членами <c>name/full_name/namespace/prefix/text/cdata/comments/
/// children/attr/attr_ns/child/find_all/find_all_ns/add/to_str</c>.
/// </summary>
[KernType("xml_node")]
public sealed class KernXmlNode
{
	internal KernXmlNode(XElement element) => Element = element;

	internal XElement Element { get; }
}

/// <summary>Члены <c>xml_node</c>; первый параметр — <c>self</c>.</summary>
[KernType("xml_node")]
public static class XmlNodeMembers
{
	/// <summary><c>name</c>: имя элемента.</summary>
	[KernProperty]
	public static string Name(KNativeBox self) => Require(self).Element.Name.LocalName;

	/// <summary><c>full_name</c>: имя в форме <c>{uri}local</c> (или просто <c>local</c>).</summary>
	[KernName("full_name")]
	[KernProperty]
	public static string FullName(KNativeBox self) => Require(self).Element.Name.ToString();

	/// <summary><c>namespace</c>: URI пространства имён или <c>nil</c>.</summary>
	[KernProperty]
	public static string? Namespace(KNativeBox self)
	{
		string uri = Require(self).Element.Name.NamespaceName;
		return uri.Length == 0 ? null : uri;
	}

	/// <summary><c>prefix</c>: префикс пространства имён или <c>nil</c>.</summary>
	[KernProperty]
	public static string? Prefix(KNativeBox self)
	{
		XElement element = Require(self).Element;
		string? prefix = element.GetPrefixOfNamespace(element.Name.Namespace);
		return string.IsNullOrEmpty(prefix) ? null : prefix;
	}

	/// <summary><c>text</c>: текстовое содержимое элемента (включая CDATA).</summary>
	[KernProperty]
	public static string Text(KNativeBox self) => Require(self).Element.Value;

	/// <summary><c>cdata</c>: содержимое CDATA-секций или <c>nil</c>.</summary>
	[KernProperty]
	public static string? Cdata(KNativeBox self)
	{
		var sections = Require(self).Element.Nodes().OfType<XCData>().ToArray();
		return sections.Length == 0 ? null : string.Concat(sections.Select(section => section.Value));
	}

	/// <summary><c>comments</c>: комментарии внутри элемента.</summary>
	[KernProperty]
	public static KList<string> Comments(KNativeBox self) =>
		Strings(Require(self).Element.Nodes().OfType<XComment>().Select(comment => comment.Value));

	/// <summary><c>children</c>: дочерние элементы.</summary>
	[KernProperty]
	public static KList<KernXmlNode> Children(KNativeBox self) =>
		Nodes(Require(self).Element.Elements());

	/// <summary><c>attr(name)</c>: значение атрибута или <c>nil</c>.</summary>
	[KernMember]
	public static string? Attr(KNativeBox self, string name)
	{
		XAttribute? attribute = Require(self).Element.Attribute(name);
		return attribute?.Value;
	}

	/// <summary><c>attr_ns(uri, name)</c>: значение атрибута в пространстве имён или <c>nil</c>.</summary>
	[KernName("attr_ns")]
	[KernMember]
	public static string? AttrNs(KNativeBox self, string uri, string name) =>
		Require(self).Element.Attribute(XNamespace.Get(uri) + name)?.Value;

	/// <summary><c>child(name)</c>: первый дочерний элемент с именем или <c>nil</c>.</summary>
	[KernMember]
	public static KernXmlNode? Child(KNativeBox self, string name)
	{
		XElement? child = Require(self).Element.Elements().FirstOrDefault(
			element => element.Name.LocalName == name);
		return child is null ? null : new KernXmlNode(child);
	}

	/// <summary><c>find_all(name)</c>: все потомки с именем (в порядке документа).</summary>
	[KernName("find_all")]
	[KernMember]
	public static KList<KernXmlNode> FindAll(KNativeBox self, string name) =>
		Nodes(Require(self).Element.Descendants().Where(element => element.Name.LocalName == name));

	/// <summary><c>find_all_ns(uri, name)</c>: потомки в указанном пространстве имён.</summary>
	[KernName("find_all_ns")]
	[KernMember]
	public static KList<KernXmlNode> FindAllNs(KNativeBox self, string uri, string name) =>
		Nodes(Require(self).Element.Descendants(XNamespace.Get(uri) + name));

	/// <summary><c>add(child)</c>: добавить дочерний элемент.</summary>
	[KernMember]
	public static void Add(KNativeBox self, KernXmlNode child) =>
		Require(self).Element.Add(new XElement(child.Element));

	/// <summary><c>to_str()</c>: сериализованный XML элемента.</summary>
	[KernMember]
	public static string ToStr(KNativeBox self) => Require(self).Element.ToString(SaveOptions.DisableFormatting);

	internal static KernXmlNode Require(KNativeBox self) => self.Value switch
	{
		KernXmlNode node => node,
		_ => throw new KernPanic($"ожидался xml_node, получено {self.Value.GetType().Name}"),
	};

	internal static KList<KernXmlNode> Nodes(IEnumerable<XElement> elements) =>
		new(KValue.Obj(new Kern.Vm.Values.KList(
			null,
			[.. elements.Select(element => KValue.Obj(new KNativeBox(new KernXmlNode(element))))])));

	internal static KList<string> Strings(IEnumerable<string> items) =>
		new(KValue.Obj(new Kern.Vm.Values.KList(null, [.. items.Select(KValue.Str)])));
}

/// <summary>Модуль <c>kern.xml</c>: <c>parse/new</c>.</summary>
[KernModule("kern.xml")]
public static class XmlModule
{
	/// <summary><c>xml.parse(text)</c>: корневой элемент или <c>Err</c> с русским текстом.</summary>
	[KernMember]
	public static KResult<KernXmlNode, string> Parse(string text)
	{
		try
		{
			XDocument document = XDocument.Parse(text, LoadOptions.PreserveWhitespace);
			return document.Root is null
				? KResult<KernXmlNode, string>.Failure("xml: в документе нет корневого элемента")
				: KResult<KernXmlNode, string>.Success(new KernXmlNode(document.Root));
		}
		catch (XmlException exception)
		{
			return KResult<KernXmlNode, string>.Failure($"xml: {exception.Message}");
		}
	}

	/// <summary><c>xml.new(name)</c>: новый пустой элемент.</summary>
	[KernName("new")]
	[KernMember]
	public static KernXmlNode New(string name) => new(new XElement(name));

	/// <summary><c>xml.new_ns(uri, name)</c>: новый пустой элемент в пространстве имён.</summary>
	[KernName("new_ns")]
	[KernMember]
	public static KernXmlNode NewNs(string uri, string name) =>
		new(new XElement(XNamespace.Get(uri) + name));
}
