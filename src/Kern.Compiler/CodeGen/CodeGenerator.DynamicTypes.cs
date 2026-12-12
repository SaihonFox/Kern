using Kern.Bytecode;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Reflection;
using Kern.Compiler.Semantics.Types;

namespace Kern.Compiler.CodeGen;

/// <summary>
/// Эмиссия декларативных динамических типов (<c>reflect.define_type</c> с константными
/// шагами) в <c>TypePool</c>. После загрузки <c>.kbc</c> такой тип уже объявлен:
/// <c>is_declared</c> истинно, поля и родители доступны рефлексии, а
/// <c>TypeBuilderApi.build</c> переиспользует готовый <see cref="TypeDef"/>.
/// Runtime-методы и свойства остаются вне <c>.kbc</c>.
/// </summary>
public sealed partial class CodeGenerator
{
	private void DefineDynamicTypes(BoundModule module)
	{
		if (module.DynamicTypes.Count == 0)
			return;

		var definitions = new List<(DynamicTypeDeclaration Declaration, TypeDef Definition)>();
		foreach (DynamicTypeDeclaration declaration in module.DynamicTypes)
		{
			// Имя уже занято объявленным типом: оставляем тип runtime-only, как до этого слайса.
			if (_module.FindType(declaration.Name) is not null)
				continue;

			var definition = new TypeDef
			{
				Name = declaration.Name,
				FullName = declaration.Name,
				Kind = declaration.IsUnit ? TypeDefKind.Unit : TypeDefKind.Class,
				// Generated отличает декларативный динамический тип от объявленного в коде:
				// runtime-builder переиспользует только такие TypeDef.
				Flags = MemberFlags.Generated,
				GenericParams = [.. declaration.GenericParameters],
				Attributes = [.. declaration.Attributes],
			};
			_module.AddType(definition);
			definitions.Add((declaration, definition));
		}

		// Второй проход: поля родителей уже посчитаны (объявленные типы определены раньше),
		// а раскладка динамического типа копирует их так же, как это делает runtime-builder.
		foreach (var (declaration, definition) in definitions)
			FillDynamicType(declaration, definition);
	}

	private void FillDynamicType(DynamicTypeDeclaration declaration, TypeDef definition)
	{
		var seen = new HashSet<string>(StringComparer.Ordinal);

		foreach (KernType parent in declaration.Parents)
		{
			if (parent is not ClassType @class)
				continue;
			TypeDef? parentDefinition = _module.FindType(TypeSigMap.FullName(@class.Symbol, _module.Name));
			if (parentDefinition is null)
				continue;

			foreach (FieldDef field in parentDefinition.Fields)
			{
				// Как в KernTypeBuilder.Build: статические поля и заглушки слотов не копируются.
				if ((field.Flags & MemberFlags.Static) != 0 ||
					(field.Flags & MemberFlags.Padding) != 0 ||
					field.Name.StartsWith("$slot", StringComparison.Ordinal) ||
					!seen.Add(field.Name))
				{
					continue;
				}

				definition.Fields.Add(new FieldDef
				{
					Name = field.Name,
					Slot = definition.Fields.Count,
					Type = field.Type,
					Attributes = [.. field.Attributes],
				});
			}
		}

		foreach (DynamicFieldDeclaration field in declaration.Fields)
		{
			if (!seen.Add(field.Name))
				continue;
			definition.Fields.Add(new FieldDef
			{
				Name = field.Name,
				Slot = definition.Fields.Count,
				Type = TypeSigMap.From(field.Type, _module.Name),
				Attributes = [.. field.Attributes],
			});
		}

		definition.Parents = [.. declaration.Parents.Select(parent => TypeSigMap.From(parent, _module.Name))];
	}
}
