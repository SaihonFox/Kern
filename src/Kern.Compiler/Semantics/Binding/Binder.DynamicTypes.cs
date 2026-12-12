using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Reflection;

namespace Kern.Compiler.Semantics.Binding;

/// <summary>
/// Сбор декларативных динамических типов (<c>reflect.define_type(...)....build()</c>).
/// Собираются все константные цепочки модуля независимо от достижимости функции: это
/// объявление, как и сам вызов <c>reflect.define_type</c>, а не выполнение кода.
/// </summary>
public sealed partial class Binder
{
	/// <summary>Типы по имени: повторное объявление того же имени не перезаписывает первое.</summary>
	private readonly Dictionary<string, DynamicTypeDeclaration> _dynamicTypes = new(StringComparer.Ordinal);

	private void CollectDynamicType(BoundCallExpression call)
	{
		if (DynamicTypeCollector.TryCollect(call) is not { } declaration)
			return;
		_dynamicTypes.TryAdd(declaration.Name, declaration);
	}

	private IReadOnlyList<DynamicTypeDeclaration> DynamicTypes => [.. _dynamicTypes.Values];
}
