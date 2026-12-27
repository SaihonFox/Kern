using Kern.Compiler.Lexing;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Declarations;

public sealed partial class DeclarationCollector
{
	private static bool IsCallAttribute(AttributeNode attribute) =>
		attribute.Name is "unit" or "named" or "caller_file" or "caller_line" or "caller_name" or "caller_expr";

	private AttributeNode? ValidateCallParameter(ParameterNode node, IReadOnlyList<ParameterNode> nodes,
		KernType type, ParameterPassing passing)
	{
		AttributeNode? caller = null;
		bool named = false;
		bool unit = false;
		foreach (var attribute in node.FieldAttributes.Where(IsCallAttribute))
		{
			void Error(string message) => _diagnostics.Add(new Diagnostic("KRN2101", message, attribute.Span));
			if (attribute.Name == "unit")
			{
				if (unit || !NumericInfo.IsNumeric(type) || Dimension.Read(attribute) is null)
					Error("#[unit] требует числовой параметр с одной корректной размерностью");
				unit = true;
				continue;
			}
			if (attribute.Name == "named")
			{
				if (named || attribute.Arguments.Count > 0)
					Error("#[named] задаётся один раз без аргументов");
				named = true;
				continue;
			}
			if (caller is not null)
				Error("Для параметра допустим только один атрибут места вызова");
			var expected = attribute.Name == "caller_line" ? PrimitiveType.I32 : PrimitiveType.Str;
			if (!type.Equals(expected) || passing != ParameterPassing.Value)
				Error($"Для #[{attribute.Name}] нужен параметр типа {expected} по значению");
			if (attribute.Name == "caller_expr")
			{
				if (attribute.Arguments is not [var token] || !StringLiteralText.TryDecode(token, out var name, out _) ||
					name == node.Name || !nodes.Any(p => p.Name == name))
					Error("#[caller_expr] требует строку с именем другого параметра");
			}
			else if (attribute.Arguments.Count != 0)
				Error($"#[{attribute.Name}] не принимает аргументов");
			caller = attribute;
		}
		return caller;
	}
}
