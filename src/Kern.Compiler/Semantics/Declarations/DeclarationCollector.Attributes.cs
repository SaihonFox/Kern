using Kern.Compiler.Semantics.Attributes;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Declarations;

public sealed partial class DeclarationCollector
{
	/// <summary>
	/// KRN2307/KRN2101/KRN2106: неизвестные имена, цели и аргументы атрибутов (spec §7).
	/// Обходятся атрибуты модуля, объявления верхнего уровня и вложенные члены типов/unit;
	/// тела функций не обходятся.
	/// </summary>
	private void ValidateAttributes(CompilationUnit unit)
	{
		_jsonImports = [.. unit.Declarations.OfType<UseDeclaration>()
			.Where(use => use.Path == "kern.json" && ConditionalCompilation.IsIncluded(use))];
		ValidateAttributeList(unit.Attributes, AttributeTarget.Module, "модулю");
		foreach (var declaration in unit.Declarations)
			ValidateDeclarationAttributes(declaration);
	}

	private void ValidateDeclarationAttributes(SyntaxNode declaration)
	{
		var attributes = ConditionalCompilation.AttributesOf(declaration);
		if (!ValidateConditionalAttributes(attributes) || !ConditionalCompilation.IsIncluded(attributes))
			return;

		if (AttributeValidation.TargetOf(declaration) is { } target)
			ValidateAttributeList(attributes, target, AttributeValidation.DescribeTarget(declaration));

		switch (declaration)
		{
			case TypeDeclaration type:
				ValidateJsonFields(type.PrimaryParameters, type.DeclaredMembers);
				foreach (var member in type.DeclaredMembers)
					ValidateDeclarationAttributes(member);
				break;
			case UnitDeclaration unitType:
				ValidateJsonFields(unitType.PrimaryParameters, unitType.DeclaredMembers);
				foreach (var member in unitType.DeclaredMembers)
					ValidateDeclarationAttributes(member);
				break;
		}
	}

	/// <summary>KRN2101 для каждого некорректного <c>#[if]</c>; ложь — объявление исключено.</summary>
	private bool ValidateConditionalAttributes(IReadOnlyList<AttributeNode> attributes)
	{
		var valid = true;
		foreach (var attribute in attributes)
		{
			if (!string.Equals(attribute.Name, "if", StringComparison.Ordinal))
				continue;
			if (ConditionalCompilation.TryEvaluate(attribute, out string? error) || error is null)
				continue;
			Report("KRN2101", error, attribute.Span);
			valid = false;
		}
		return valid;
	}

	/// <summary>KRN2307 для неизвестных имён, KRN2101 для недопустимой цели или аргументов.</summary>
	private void ValidateAttributeList(
		IReadOnlyList<AttributeNode> attributes,
		AttributeTarget target,
		string targetDescription)
	{
		foreach (var attribute in attributes)
		{
			if (IsJsonAttribute(attribute.Name) &&
				!_jsonImports.Any(use => use.IsWildcard || use.ImportItems.Contains(attribute.Name)))
				Report("KRN2101", $"Добавьте use kern.json[{attribute.Name}] для #[{attribute.Name}]", attribute.Span);
			if (!AttributeCatalog.IsKnown(attribute.Name))
			{
				if (!IsDeclaredAttribute(attribute.Name))
					Report("KRN2307", $"Атрибут '#[{attribute.Name}]' не объявлен" +
						(attribute.Name == "derive" ? ". Добавьте use kern.derive[derive]" : ""), attribute.Span);
				continue;
			}

			if (!AttributeValidation.TryValidate(attribute, target, targetDescription, out string? error) &&
				error is not null)
				Report("KRN2101", error, attribute.Span);
		}
	}

	private bool IsDeclaredAttribute(string name) =>
		_table.GetSymbols(name).Any(symbol => symbol.Declaration switch
		{
			TypeDeclaration type => !type.IsStatic && type.DeclaredUnionVariants.Count == 0,
			UnitDeclaration => true,
			_ => false,
		}) || _externalType?.Invoke(name) is
			{ Kind: Types.SymbolKind.Class or Types.SymbolKind.Unit or Types.SymbolKind.ImmutableUnit };
}
