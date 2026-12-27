using Kern.Compiler.Lexing;
using Kern.Compiler.Semantics.Attributes;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Declarations;

public sealed partial class DeclarationCollector
{
	private UseDeclaration[] _jsonImports = [];

	private static bool IsJsonAttribute(string name) =>
		name is "json_name" or "json_ignore" or "json_skip_nil";

	private void ValidateJsonFields(IReadOnlyList<ParameterNode> parameters, IReadOnlyList<SyntaxNode> members)
	{
		var keys = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (var parameter in parameters)
			CheckField(parameter.Name, parameter.Type?.ToString(), parameter.DefaultValue is not null,
				parameter.FieldAttributes, parameter.Span);
		foreach (var field in members.OfType<FieldMemberNode>().Where(ConditionalCompilation.IsIncluded))
		{
			if (!field.IsStatic)
				CheckField(field.Name, field.Type.ToString(), field.Initializer is not null, field.DeclaredAttributes, field.Span);
			else
				foreach (var attribute in field.DeclaredAttributes.Where(a => IsJsonAttribute(a.Name)))
					Report("KRN2101", $"#[{attribute.Name}] нельзя применять к статическому полю", attribute.Span);
		}

		void CheckField(string name, string? type, bool hasDefault, IReadOnlyList<AttributeNode> attributes, TextSpan span)
		{
			var seen = new HashSet<string>(StringComparer.Ordinal);
			foreach (var attribute in attributes)
				if (IsJsonAttribute(attribute.Name) && !seen.Add(attribute.Name))
					Report("KRN2106", $"Повтор атрибута #[{attribute.Name}] у поля '{name}'", attribute.Span);
			if (AttributeCatalog.Find(attributes, "json_ignore") is { } ignore)
			{
				if (!hasDefault && type?.EndsWith('?') != true)
					Report("KRN2101", $"Для #[json_ignore] у поля '{name}' нужен nullable-тип или значение по умолчанию", ignore.Span);
				return;
			}
			var key = name;
			if (AttributeCatalog.Find(attributes, "json_name") is { Arguments: [var token] } rename &&
				StringLiteralText.TryDecode(token, out var decoded, out _))
			{
				key = decoded;
				span = rename.Span;
			}
			if (keys.TryGetValue(key, out var other) && other != name)
				Report("KRN2106", $"Ключ JSON '{key}' повторяется у полей '{other}' и '{name}'", span);
			keys[key] = name;
		}
	}
}
