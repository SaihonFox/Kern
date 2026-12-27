using Kern.Compiler.Lexing;
using Kern.Compiler.Syntax;

namespace Kern.Compiler.Semantics.Attributes;

/// <summary>Вид объявления для проверки целей атрибутов (spec §7).</summary>
public enum AttributeTarget
{
	Module,
	Type,
	Unit,
	Function,
	Field,
	Property,
	Operator,
	Constructor,
	ParentSelection,
	GlobalField,
	ExtensionOperator,
	ExtensionProperty,
	Use
}

/// <summary>
/// Проверка допустимых целей и аргументов встроенных атрибутов (spec §7). Неизвестные имена
/// проверяются на наличие одноимённого типа сборщиком объявлений (ошибка <c>KRN2307</c>). <c>#[derive]</c>
/// дополнительно проверяется этапом раскрытия макросов, <c>#[if]</c> —
/// <see cref="ConditionalCompilation"/>, <c>#[needs]</c> — <see cref="CapabilityParser"/>;
/// здесь проверяются цель и форма их аргументов.
/// </summary>
public static class AttributeValidation
{
	/// <summary>Вид объявления для узла или null, если у узла нет атрибутов.</summary>
	public static AttributeTarget? TargetOf(SyntaxNode? node) => node switch
	{
		CompilationUnit => AttributeTarget.Module,
		TypeDeclaration => AttributeTarget.Type,
		UnitDeclaration => AttributeTarget.Unit,
		FunctionDeclaration => AttributeTarget.Function,
		FieldMemberNode => AttributeTarget.Field,
		PropertyMemberNode => AttributeTarget.Property,
		OperatorMemberNode => AttributeTarget.Operator,
		ConstructorMemberNode => AttributeTarget.Constructor,
		ParentMethodSelectionNode or ParentFieldSelectionNode => AttributeTarget.ParentSelection,
		GlobalFieldDeclaration => AttributeTarget.GlobalField,
		ExtensionOperatorDeclaration => AttributeTarget.ExtensionOperator,
		ExtensionPropertyDeclaration => AttributeTarget.ExtensionProperty,
		UseDeclaration => AttributeTarget.Use,
		_ => null,
	};

	/// <summary>Описание объявления в дательном падеже для текста диагностики.</summary>
	public static string DescribeTarget(SyntaxNode node) => node switch
	{
		CompilationUnit => "модулю",
		TypeDeclaration type => $"типу '{type.Name}'",
		UnitDeclaration unit => $"unit-типу '{unit.Name}'",
		FunctionDeclaration function => $"функции '{function.Name}'",
		FieldMemberNode field => $"полю '{field.Name}'",
		PropertyMemberNode property => $"свойству '{property.Name}'",
		OperatorMemberNode => "оператору",
		ConstructorMemberNode => "конструктору",
		ParentMethodSelectionNode selection => $"выбору родителя '{selection.Name}'",
		ParentFieldSelectionNode selection => $"выбору поля '{selection.Name}'",
		GlobalFieldDeclaration global => $"глобальному полю '{global.Name}'",
		ExtensionOperatorDeclaration => "расширению-оператору",
		ExtensionPropertyDeclaration property => $"extension-свойству '{property.Name}'",
		UseDeclaration => "use-объявлению",
		_ => "объявлению",
	};

	/// <summary>
	/// Проверить цель и аргументы атрибута. Возвращает ложь и русский текст ошибки для
	/// недопустимой цели или аргументов; неизвестные имена считаются допустимыми.
	/// </summary>
	public static bool TryValidate(
		AttributeNode attribute,
		AttributeTarget target,
		string targetDescription,
		out string? error)
	{
		error = null;
		if (!AttributeCatalog.IsKnown(attribute.Name))
			return true;

		if (string.Equals(attribute.Name, "module", StringComparison.Ordinal) &&
			target != AttributeTarget.Module)
		{
			error = "#[module] допустим только в начале файла или перед объявлением project";
			return false;
		}

		if (!IsAllowed(attribute.Name, target))
		{
			error = $"#[{attribute.Name}] нельзя применять к {targetDescription}: " +
				$"атрибут допустим только {AllowedText(attribute.Name)}";
			return false;
		}

		if (attribute.Name == "deprecated")
			return TryValidateDeprecated(attribute, target, out error);
		if (attribute.Name == "memo" && target == AttributeTarget.Property)
			return true; // Имена зависимостей проверяются после сбора членов.
		return TryValidateArguments(attribute, out error);
	}

	private static bool TryValidateDeprecated(AttributeNode attribute, AttributeTarget target, out string? error)
	{
		var args = attribute.Arguments;
		var seen = new HashSet<string>(StringComparer.Ordinal);
		int start = args.Count > 0 && IsStringLiteral(args[0]) ? 1 : 0;
		for (int i = start; i < args.Count; i += 3)
		{
			var key = args[i];
			if (key is not ("error" or "replace") || i + 2 >= args.Count || args[i + 1] != "=")
				error = "В #[deprecated] ожидается сообщение в кавычках, error = true/false или replace = имя_функции";
			else if (!seen.Add(key))
				error = $"Параметр '{key}' в #[deprecated] указан повторно";
			else if (key == "error" && args[i + 2] is not ("true" or "false"))
				error = "В #[deprecated] параметр error должен быть true или false";
			else if (key == "replace" && (target != AttributeTarget.Function ||
				args[i + 2] is "true" or "false" or "nil" or "none" ||
				Lexer.Lex(args[i + 2]).Tokens[0].Kind != TokenKind.Identifier))
				error = "В #[deprecated] параметр replace допустим только для функции и должен ссылаться на функцию по имени";
			else
				continue;
			return false;
		}
		error = null;
		return true;
	}

	/// <summary>Строковый литерал с любым допустимым префиксом (<c>"…"</c>, <c>r"…"</c>, …).</summary>
	internal static bool IsStringLiteral(string token) =>
		StringLiteralText.TryReadHeader(token, out _, out _);

	private static bool IsAllowed(string name, AttributeTarget target) => name switch
	{
		"json_name" or "json_ignore" or "json_skip_nil" => target == AttributeTarget.Field,
		"caller_file" or "caller_line" or "caller_name" or "caller_expr" => false,
		"deprecated" or "must_use" or "cfg" or "if" or "allow" => true,
		"observable" => target == AttributeTarget.Property,
		"memo" => target is AttributeTarget.Function or AttributeTarget.Property,
		"unit" or "conditional" or "requires" or "ensures" or "named" or "inline" or "no_inline" or "needs" or "test" or "test_case" or "macro" or
			"get" or "post" or "put" or "patch" or "delete" => target == AttributeTarget.Function,
		"auth" or "roles" => target is AttributeTarget.Type or AttributeTarget.Function,
		"controller" or "singleton" or "transient" or "scoped" => target == AttributeTarget.Type,
		"required" or "email" or "url" or "range" or "length" or "pattern" or
			"one_of" or "inject" => target is AttributeTarget.Field or AttributeTarget.Property,
		"module" => target == AttributeTarget.Module,
		_ => true,
	};

	private static string AllowedText(string name) => name switch
	{
		"json_name" or "json_ignore" or "json_skip_nil" => "у поля",
		"observable" => "у свойства",
		"memo" => "у функции или свойства",
		"unit" or "conditional" or "requires" or "ensures" or "named" or "inline" or "no_inline" or "needs" or "test" or "test_case" or "macro" or
			"get" or "post" or "put" or "patch" or "delete" => "у функции",
		"auth" or "roles" => "у type или функции",
		"controller" or "singleton" or "transient" or "scoped" => "у type",
		"required" or "email" or "url" or "range" or "length" or "pattern" or
			"one_of" or "inject" => "у поля или свойства",
		_ => "у этого объявления",
	};

	private static bool TryValidateArguments(AttributeNode attribute, out string? error)
	{
		error = null;
		switch (attribute.Name)
		{
			case "json_name":
				if (attribute.Arguments is [var jsonKey] && jsonKey.StartsWith('"') &&
					StringLiteralText.TryDecode(jsonKey, out _, out error))
					return true;
				error ??= "В #[json_name] ожидается один строковый литерал";
				return false;
			case "json_ignore":
			case "json_skip_nil":
				return TryNoArguments(attribute, out error);
			case "unit":
				if (Types.Dimension.Read(attribute) is not null)
					return true;
				error = "Ожидалась размерность, например #[unit(\"m/s\")]";
				return false;
			case "conditional":
				if (attribute.Arguments is [var token] && IsStringLiteral(token) &&
					StringLiteralText.TryDecode(token, out var symbol, out _) && !string.IsNullOrWhiteSpace(symbol))
					return true;
				error = "#[conditional] требует непустое строковое имя условия";
				return false;
			case "requires":
			case "ensures":
				if (attribute.Condition is not null)
					return true;
				error = $"#[{attribute.Name}] требует условие";
				return false;
			case "cfg":
			case "controller":
			case "get":
			case "post":
			case "put":
			case "patch":
			case "delete":
			case "macro":
				return TryOptionalString(attribute, out error);
			case "range":
			case "length":
			case "pattern":
			case "one_of":
				return ValidationAttributes.Check(attribute, out error);
			case "required":
			case "email":
			case "url":
			case "must_use":
			case "named":
			case "inline":
			case "no_inline":
			case "memo":
			case "observable":
			case "auth":
			case "singleton":
			case "transient":
			case "scoped":
				return TryNoArguments(attribute, out error);
			case "if":
				ConditionalCompilation.TryEvaluate(attribute, out error);
				return error is null;
			case "needs":
				return CapabilityParser.TryValidate(attribute, out error);
			case "allow":
				return TryAllow(attribute, out error);
			case "roles":
				return TryRoles(attribute, out error);
			case "inject":
				return TryInject(attribute, out error);
			case "module":
				return TryModule(attribute, out error);
			default:
				return true;
		}
	}

	private static bool TryOptionalString(AttributeNode attribute, out string? error)
	{
		error = null;
		if (attribute.Arguments.Count == 0)
			return true;
		if (attribute.Arguments.Count == 1 && IsStringLiteral(attribute.Arguments[0]))
			return true;

		error = $"#[{attribute.Name}] принимает не более одного строкового аргумента";
		return false;
	}

	private static bool TryNoArguments(AttributeNode attribute, out string? error)
	{
		error = null;
		if (attribute.Arguments.Count == 0)
			return true;

		error = $"#[{attribute.Name}] не принимает аргументов";
		return false;
	}

	private static bool TryAllow(AttributeNode attribute, out string? error)
	{
		error = null;
		if (attribute.Arguments.Count == 0)
		{
			error = "#[allow] требует хотя бы один код: #[allow(KRN2305)] или #[allow(warnings)]";
			return false;
		}

		foreach (string argument in attribute.Arguments)
		{
			if (argument is "warnings" or "all" || IsDiagnosticCode(argument))
				continue;
			error = $"Неизвестный код '{argument}' в #[allow]: ожидался KRNdddd, warnings или all";
			return false;
		}

		return true;
	}

	private static bool TryRoles(AttributeNode attribute, out string? error)
	{
		error = null;
		if (attribute.Arguments.Count == 0)
		{
			error = "#[roles] требует хотя бы одну роль: #[roles(\"admin\")]";
			return false;
		}

		foreach (string argument in attribute.Arguments)
		{
			if (IsStringLiteral(argument))
				continue;
			error = $"#[roles]: аргумент '{argument}' должен быть строковым литералом";
			return false;
		}

		return true;
	}

	private static bool TryInject(AttributeNode attribute, out string? error)
	{
		error = null;
		var arguments = attribute.Arguments;
		if (arguments.Count == 0)
			return true;
		if (arguments.Count == 1 && IsStringLiteral(arguments[0]))
			return true;
		if (arguments.Count == 3 &&
			arguments[0] == "optional" &&
			arguments[1] == ":" &&
			arguments[2] is "true" or "false")
			return true;

		error = "#[inject] принимает имя строкой или optional: true/false";
		return false;
	}

	private static bool TryModule(AttributeNode attribute, out string? error)
	{
		error = null;
		var arguments = attribute.Arguments;
		if (arguments.Count == 0)
			return true;
		if (arguments.Count % 3 != 0)
		{
			error = "#[module]: ожидались пары key = \"value\"";
			return false;
		}

		for (var index = 0; index < arguments.Count; index += 3)
		{
			if (IsIdentifier(arguments[index]) &&
				arguments[index + 1] == "=" &&
				IsStringLiteral(arguments[index + 2]))
				continue;
			error = "#[module]: ожидались пары key = \"value\"";
			return false;
		}

		return true;
	}

	private static bool IsDiagnosticCode(string text) =>
		text.Length == 7 &&
		text.StartsWith("KRN", StringComparison.Ordinal) &&
		text[3] is >= '0' and <= '9' &&
		text[4] is >= '0' and <= '9' &&
		text[5] is >= '0' and <= '9' &&
		text[6] is >= '0' and <= '9';

	private static bool IsIdentifier(string text)
	{
		if (text.Length == 0 || !(char.IsLetter(text[0]) || text[0] == '_'))
			return false;
		foreach (char symbol in text)
		{
			if (!(char.IsLetterOrDigit(symbol) || symbol == '_'))
				return false;
		}
		return true;
	}
}
