using Kern.Bytecode;
using Kern.Compiler.Semantics.Types;

namespace Kern.Compiler.Semantics.Reflection;

/// <summary>
/// Поле декларативного динамического типа (<c>reflect.define_type(...).field(...)</c>).
/// Атрибуты пришли из <c>field_attribute(...)</c> и уже являются константами.
/// </summary>
public sealed record DynamicFieldDeclaration(
	string Name,
	KernType Type,
	IReadOnlyList<AttributeUse> Attributes);

/// <summary>
/// Динамический тип, который можно сохранить в <c>.kbc</c>: шаги
/// <c>reflect.define_type("Name")</c> с константными аргументами и только декларативные
/// операции (<c>as_unit</c>, <c>field</c>, <c>parent</c>, <c>attribute</c>,
/// <c>field_attribute</c>, <c>generic</c>).
/// <para>
/// Тела методов и свойства — это Kern-замыкания: их нельзя сериализовать в текущем формате,
/// поэтому цепочка с <c>method</c>/<c>static_method</c>/<c>property</c> в декларативный набор
/// не попадает и остаётся только runtime-типом (<c>docs/KNOWN_ISSUES.md</c>).
/// </para>
/// </summary>
public sealed record DynamicTypeDeclaration(
	string Name,
	bool IsUnit,
	IReadOnlyList<string> GenericParameters,
	IReadOnlyList<KernType> Parents,
	IReadOnlyList<DynamicFieldDeclaration> Fields,
	IReadOnlyList<AttributeUse> Attributes);
