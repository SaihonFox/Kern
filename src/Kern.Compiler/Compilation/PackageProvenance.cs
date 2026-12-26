using Kern.Bytecode;

namespace Kern.Compiler.Compilation;

/// <summary>
/// Происхождение кода из пакета: имя пакета и allowlist capability.
/// <see cref="Permissions"/> равен <c>null</c> у пакета без манифеста (поведение
/// «разрешено всё»), пустой список — манифест с пустым или отсутствующим allowlist.
/// В байткоде маркер <c>kern.package</c> есть у всех функций пакета, а
/// <c>kern.package.permissions</c> — только при заданном allowlist (в т.ч. с нулём аргументов).
/// </summary>
public sealed record PackageProvenance(string Name, IReadOnlyList<string>? Permissions)
{
	public const string AttributeName = AttributeUse.Package;
	public const string PermissionsAttributeName = AttributeUse.PackagePermissions;

	/// <summary>Атрибуты функции для этого происхождения.</summary>
	public IReadOnlyList<AttributeUse> CreateAttributes()
	{
		var attributes = new List<AttributeUse>(2)
		{
			new(AttributeName, KConst.Str(Name)),
		};
		if (Permissions is not null)
			attributes.Add(new AttributeUse(PermissionsAttributeName, [.. Permissions.Select(KConst.Str)]));
		return attributes;
	}

	/// <summary>Добавить маркеры пакета функции, если их ещё нет.</summary>
	public void ApplyTo(FunctionDef function)
	{
		ArgumentNullException.ThrowIfNull(function);
		if (function.Attributes.Any(attribute => attribute.Name == AttributeName))
			return;
		function.Attributes.AddRange(CreateAttributes());
	}

	/// <summary>
	/// Пометить обычные (не нативные) функции загруженного пакетного <c>.kbc</c>,
	/// у которых маркера пакета ещё нет. Уже помеченные функции вложенных пакетов
	/// сохраняют своё происхождение.
	/// </summary>
	public void ApplyTo(KbcModule module)
	{
		ArgumentNullException.ThrowIfNull(module);
		foreach (FunctionDef function in module.FunctionPool)
		{
			if (function.IsNative)
				continue;
			// Вложенный модуль сохраняет своё происхождение, но не может расширить права архива.
			if (Permissions is not null && function.Attributes.Exists(a => a.Name == AttributeName))
				function.Attributes.Add(new AttributeUse(AttributeUse.PackageBoundary,
					[KConst.Str(Name), .. Permissions.Select(KConst.Str)]));
			else
				ApplyTo(function);
		}
	}
}
