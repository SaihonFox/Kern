using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private const string TypeOfName = "typeof";
	private const string NameOfName = "nameof";
	private const string FieldNamesName = "field_names";
	private const string PropertyNamesName = "property_names";
	private const string MethodNamesName = "method_names";
	private const string ParentNamesName = "parent_names";
	private const string AttributeNamesName = "attribute_names";
	private const string HasAttributeName = "has_attribute";

	/// <summary>
	/// Контекстные встроенные формы рефлексии времени компиляции (spec §17/§18):
	/// <c>typeof&lt;T&gt;()</c> (значение <c>type</c>), <c>typeof(x)</c> и
	/// <c>nameof&lt;T&gt;()</c> и <c>nameof(variable)</c> (строка). Встроенная форма сильнее пользовательской функции только
	/// при явных аргументах-типах или форме значения; видимая функция с тем же именем побеждает.
	/// Неверное использование — KRN2101, новых кодов не вводим.
	/// </summary>
	private BoundExpression? TryBindMetaCall(
		string name,
		IReadOnlyList<CallArgumentNode> arguments,
		IReadOnlyList<TypeSyntax> typeArguments,
		TextSpan span)
	{
		if (name is not (TypeOfName or NameOfName or FieldNamesName or PropertyNamesName or
			MethodNamesName or ParentNamesName or AttributeNamesName or HasAttributeName))
			return null;

		if (name == TypeOfName && typeArguments.Count == 0 && arguments.Count == 1)
		{
			// `typeof(x)`: рефлексия значения (spec round 18); пользовательская функция важнее.
			if (UserFunctionVisible(name))
				return null;
			return new BoundTypeOfValueExpression(BindExpression(arguments[0].Value), span);
		}

		var form = name;

		// `typeof(x)`/`nameof(x)`: видимая пользовательская функция важнее встроенной формы.
		if (typeArguments.Count == 0)
		{
			if (UserFunctionVisible(name))
				return null;

			if (name == NameOfName)
				return BindSymbolName(arguments, span);

			Report("KRN2101", $"'{form}' ожидает ровно один аргумент-тип: {form}<T>()", span);
			return new BoundErrorExpression(span);
		}

		if (name != HasAttributeName && arguments.Count > 0)
		{
			Report("KRN2101", $"'{form}<T>()' не принимает аргументов-значений", span);
			return new BoundErrorExpression(span);
		}

		if (typeArguments.Count != 1)
		{
			Report(
				"KRN2101",
				$"'{form}<T>()' ожидает ровно один аргумент-тип, а получил {typeArguments.Count}",
				span);
			return new BoundErrorExpression(span);
		}

		var type = _resolver.Resolve(typeArguments[0], _typeScope);
		if (type is ErrorType)
			return new BoundErrorExpression(span);

		return name switch
		{
			TypeOfName => new BoundTypeOfExpression(type, span),
			NameOfName => new BoundNameOfExpression(type, span),
			FieldNamesName => MetaFieldNames(type, span),
			PropertyNamesName => MetaPropertyNames(type, span),
			MethodNamesName => MetaMethodNames(type, span),
			ParentNamesName => MetaParentNames(type, span),
			AttributeNamesName => MetaAttributeNames(type, span),
			_ => MetaHasAttribute(type, arguments, span),
		};
	}

	/// <summary><c>field_names&lt;T&gt;()</c>: имена экземплярных полей в порядке объявления.</summary>
	private BoundExpression MetaFieldNames(KernType type, TextSpan span)
	{
		var names = InstanceFields(type).Select(field => field.Name).ToArray();
		return StringList(names, span);
	}

	/// <summary><c>property_names&lt;T&gt;()</c>: имена свойств.</summary>
	private BoundExpression MetaPropertyNames(KernType type, TextSpan span)
	{
		var names = MetaTypeSymbol(type)?.Members.Properties
			.Select(property => property.Name)
			.ToArray() ?? [];
		return StringList(names, span);
	}

	/// <summary><c>method_names&lt;T&gt;()</c>: имена методов (без операторов/аксессоров).</summary>
	private BoundExpression MetaMethodNames(KernType type, TextSpan span)
	{
		var names = MetaTypeSymbol(type)?.Members.Functions.Keys.ToArray() ?? [];
		return StringList(names, span);
	}

	/// <summary><c>parent_names&lt;T&gt;()</c>: имена прямых родителей.</summary>
	private BoundExpression MetaParentNames(KernType type, TextSpan span)
	{
		var names = MetaTypeSymbol(type)?.Bases.Select(parent => parent.ToString()).ToArray() ?? [];
		return StringList(names, span);
	}

	/// <summary><c>attribute_names&lt;T&gt;()</c>: имена атрибутов типа.</summary>
	private BoundExpression MetaAttributeNames(KernType type, TextSpan span)
	{
		var names = MetaTypeSymbol(type)?.Attributes.Select(attribute => attribute.Name).ToArray() ?? [];
		return StringList(names, span);
	}

	/// <summary><c>has_attribute&lt;T&gt;("name")</c>: есть ли атрибут у типа.</summary>
	private BoundExpression MetaHasAttribute(KernType type, IReadOnlyList<CallArgumentNode> arguments, TextSpan span)
	{
		if (arguments.Count != 1 ||
			BindExpression(arguments[0].Value) is not BoundLiteralExpression { Value: string name })
		{
			Report("KRN2101", "has_attribute<T> ожидает один строковый литерал с именем атрибута", span);
			return new BoundErrorExpression(span);
		}

		bool found = MetaTypeSymbol(type)?.Attributes.Any(attribute => attribute.Name == name) == true;
		return new BoundLiteralExpression(found, null, PrimitiveType.Bool, span);
	}

	private BoundExpression BindSymbolName(IReadOnlyList<CallArgumentNode> arguments, TextSpan span)
	{
		if (arguments is [{ Name: null, Value: IdentifierExpression id }] &&
			id.Name is not ("true" or "false" or "nil" or "none"))
		{
			if (_scope.Lookup(id.Name) is not null || VisibleGlobal(id.Name) is not null ||
				UserFunctionVisible(id.Name) || VisibleType(id.Name) is not null ||
				_current?.Owner?.Members.FindField(id.Name) is not null ||
				_current?.Owner?.Members.FindProperty(id.Name) is not null)
				return new BoundVariableNameExpression(id.Name, span);
			Report("KRN2103", $"Неизвестное имя '{id.Name}'", id.Span);
			return new BoundErrorExpression(span);
		}

		// Разрешаем имя без чтения получателя и без выполнения геттера.
		if (arguments is [{ Name: null, Value: MemberAccessExpression { Target: IdentifierExpression root } member }])
		{
			var variable = _scope.Lookup(root.Name);
			var type = variable?.Type ?? VisibleGlobal(root.Name)?.Type;
			if (type is NullableType nullable) type = nullable.Underlying;
			var owner = type is null ? VisibleType(root.Name) : OwnerOf(type);
			string name = member.Member;
			if (owner?.Members.FindField(name) is not null || owner?.Members.FindProperty(name) is not null ||
				owner?.Members.GetFunctions(name).Count > 0 ||
				type is not null && (NativeMembers(type, name).Any() ||
					_moduleScope.FindExtensionsFor(type).Any(group => group.GetFunctions(name).Count > 0)) ||
				type is null && (QualifiedModule(root.Name)?.GetFunctions(name).Count > 0 ||
					VisibleFunctions(name).Any(f => NativeModuleMatches(f.NativeModuleName, root.Name))))
				return new BoundVariableNameExpression(name, span);
			Report("KRN2103", $"Неизвестное имя '{root.Name}.{name}'", member.Span);
			return new BoundErrorExpression(span);
		}

		Report("KRN2101", "Ожидается nameof(имя), nameof(объект.член) или nameof<T>()", span);
		return new BoundErrorExpression(span);
	}

	private BoundExpression StringList(IReadOnlyList<string> values, TextSpan span)
	{
		var listType = new BuiltinGenericType(BuiltinGenericKind.List, [PrimitiveType.Str]);
		return new BoundCollectionLiteral(
			[.. values.Select(value => new BoundCollectionItem(
				new BoundLiteralExpression(value, null, PrimitiveType.Str, span),
				IsSpread: false))],
			listType,
			span);
	}

	private static IEnumerable<FieldSymbol> InstanceFields(KernType type) =>
		MetaTypeSymbol(type)?.Members.Fields.Where(field =>
			!field.IsStatic &&
			!field.Name.StartsWith("$slot", StringComparison.Ordinal)) ?? [];

	private static TypeSymbol? MetaTypeSymbol(KernType type) => type switch
	{
		ClassType @class => @class.Symbol,
		UnitType unit => unit.Symbol,
		_ => null,
	};

	/// <summary>Есть ли видимая пользовательская функция с таким именем (модуль, импорт, член своего типа).</summary>
	private bool UserFunctionVisible(string name)
	{
		if (VisibleFunctions(name).Count > 0)
			return true;
		if (_current?.Owner is { } owner && owner.Members.GetFunctions(name).Count > 0)
			return true;
		return _module.NativeFunctions.Any(function => function.NativeSelfType is null && function.Name == name);
	}
}
