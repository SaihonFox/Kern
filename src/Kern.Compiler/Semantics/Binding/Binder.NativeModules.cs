using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Modules;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;
using TypeSymbolKind = Kern.Compiler.Semantics.Types.SymbolKind;

namespace Kern.Compiler.Semantics.Binding;

/// <summary>
/// Квалифицированные обращения к нативным модулям <c>kern.*</c> (spec §5): короткое имя
/// (<c>json.parse</c>), полное имя (<c>kern.json.parse</c>), свойства модуля и поиск явно
/// импортированных нативных функций при неквалифицированном вызове.
/// </summary>
public sealed partial class Binder
{
	private HashSet<string>? _nativeModuleNames;

	private IReadOnlyCollection<string> NativeModuleNames()
	{
		if (_nativeModuleNames is not null)
			return _nativeModuleNames;

		var names = new HashSet<string>(StringComparer.Ordinal);
		foreach (FunctionSymbol function in _module.NativeFunctions)
			if (IsNativeModuleName(function.NativeModuleName))
				names.Add(function.NativeModuleName!);
		_nativeModuleNames = names;
		return names;
	}

	private static bool IsNativeModuleName(string? moduleName) =>
		moduleName is { Length: > 0 } && moduleName.StartsWith("kern.", StringComparison.Ordinal);

	private bool IsKnownNativeModule(string path) =>
		IsNativeModuleName(path) && NativeModuleNames().Contains(path);

	/// <summary>
	/// Полное имя нативного модуля, на который указывает цель квалифицированного доступа,
	/// либо null. Локальная переменная и не-нативный (объявленный пользователем) тип важнее
	/// модуля; нативные типы <c>regex</c>/<c>config</c> с одноимённым модулем его не затеняют.
	/// </summary>
	private string? NativeModuleQualifier(ExpressionNode target)
	{
		if (target is IdentifierExpression identifier)
		{
			if (ValueShadowsNativeModule(identifier.Name))
				return null;
			if (VisibleType(identifier.Name) is { Kind: not TypeSymbolKind.Native })
				return null;
			foreach (string module in NativeModuleNames())
				if (NativeModuleMatches(module, identifier.Name))
					return module;
			return null;
		}

		if (DottedName(target) is { } path &&
			path.StartsWith("kern.", StringComparison.Ordinal) &&
			IsKnownNativeModule(path) &&
			RootUnshadowed(target))
		{
			return path;
		}

		return null;
	}

	/// <summary>
	/// Значение (переменная, глобальная, поле экземпляра или статическое поле) с тем же
	/// именем важнее нативного модуля: <c>log.add(name)</c> — вызов метода поля <c>log</c>.
	/// </summary>
	private bool ValueShadowsNativeModule(string name)
	{
		if (_scope.Lookup(name) is not null || VisibleGlobal(name) is not null)
			return true;
		if (_current?.Owner is { } owner &&
			owner.Members.FindField(name) is { IsStatic: true })
			return true;
		if (_selfVariable is null || _selfType is null || OwnerOf(_selfType) is not { } selfOwner)
			return false;
		return selfOwner.Members.FindField(name) is not null ||
			selfOwner.Members.FindProperty(name) is not null;
	}

	/// <summary>Полное имя цепочки <c>a.b.c</c> либо null, если цель — не цепочка имён.</summary>
	private static string? DottedName(ExpressionNode target) => target switch
	{
		IdentifierExpression identifier => identifier.Name,
		MemberAccessExpression member when DottedName(member.Target) is { } prefix =>
			prefix + "." + member.Member,
		_ => null,
	};

	private bool RootUnshadowed(ExpressionNode target)
	{
		while (target is MemberAccessExpression member)
			target = member.Target;
		if (target is not IdentifierExpression root)
			return false;
		return _scope.Lookup(root.Name) is null && VisibleType(root.Name) is null;
	}

	/// <summary>
	/// Короткое имя нативного модуля может совпадать с нативным типом
	/// (<c>postgres.connect(...)</c> — статический метод типа, <c>json.parse(...)</c> — модуль).
	/// Тип не затеняет модуль, но при отсутствии функции модуля вызов уходит в ветку типа.
	/// </summary>
	private bool HasNativeTypeReceiver(ExpressionNode target) =>
		target is IdentifierExpression identifier &&
		_scope.Lookup(identifier.Name) is null &&
		VisibleType(identifier.Name) is { Kind: TypeSymbolKind.Native };

	private bool HasSourceModuleReceiver(ExpressionNode target) =>
		target is IdentifierExpression identifier && QualifiedModule(identifier.Name) is not null;

	private static string NativeModuleDisplay(ExpressionNode target, string moduleName) =>
		target is IdentifierExpression identifier ? identifier.Name : moduleName;

	/// <summary>
	/// Чтение свойства нативного модуля (<c>env.os</c>): null — цель не свойство модуля
	/// либо короткое имя принадлежит нативному типу/source-модулю и разбирается ниже.
	/// </summary>
	private BoundExpression? TryBindNativeModuleProperty(MemberAccessExpression member)
	{
		if (NativeModuleQualifier(member.Target) is not { } nativeModule)
			return null;

		foreach (var native in _module.NativeFunctions)
		{
			if (native.NativeModuleName == nativeModule &&
				native.Name == member.Member &&
				native.Kind == FunctionKind.Getter &&
				native.ReturnType is not null)
			{
				return new BoundCallExpression(native, [], native.ReturnType, member.Span, null);
			}
		}

		if (HasNativeTypeReceiver(member.Target) || HasSourceModuleReceiver(member.Target))
			return null;
		Report(
			"KRN2103",
			$"У модуля '{NativeModuleDisplay(member.Target, nativeModule)}' нет свойства '{member.Member}'",
			member.Span);
		return new BoundErrorExpression(member.Span);
	}

	private List<FunctionSymbol> NativeModuleFunctions(string moduleName, string name) =>
		VisibleFunctions(name)
			.Where(function => function.NativeModuleName == moduleName && !function.IsAccessor)
			.ToList();

	private bool NativeModuleHasMember(string moduleName, string name) =>
		_module.NativeFunctions.Any(function =>
			function.NativeModuleName == moduleName && function.Name == name);

	/// <summary>
	/// Модули нативных функций <c>kern.*</c>, явно импортированные для имени
	/// (<c>use kern.json[parse]</c>/<c>use kern.json.*</c>, spec §5).
	/// </summary>
	private HashSet<string> ImportedNativeModules(string name)
	{
		var modules = new HashSet<string>(StringComparer.Ordinal);
		foreach (UseDeclaration use in _module.Uses)
		{
			if (!IsKnownNativeModule(use.Path))
				continue;
			if (use.IsWildcard || use.ImportItems.Contains(name))
				modules.Add(use.Path);
		}
		return modules;
	}
}
