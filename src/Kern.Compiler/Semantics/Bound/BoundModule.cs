using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Reflection;
using Kern.Compiler.Semantics.Types;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Bound;

/// <summary>Параметр привязанной функции: символ + слот.</summary>
public sealed record BoundParameter(ParameterSymbol Symbol, int Slot);

public sealed record BoundContract(bool Postcondition, BoundExpression Condition, BoundCallExpression Failure);

/// <summary>Функция после проверки тела. <see cref="Body"/> всегда блок.</summary>
public sealed record BoundFunction(
	FunctionSymbol Symbol,
	IReadOnlyList<BoundParameter> Parameters,
	BoundBlock Body,
	KernType ReturnType,
	int LocalCount)
{
	public IReadOnlyList<BoundContract> Contracts { get; init; } = [];

	public int ResultSlot { get; init; } = -1;

	public IReadOnlySet<int> BoxedSlots { get; init; } = new HashSet<int>();

	/// <summary>Функция — генератор (<c>yield</c> + <c>seq&lt;T&gt;</c>): тело имеет тип void.</summary>
	public bool IsGenerator { get; init; }

	/// <summary>
	/// Инициализаторы полей экземпляра в порядке объявления; заполняются только у конструктора
	/// (spec §8, п.827). Пусто — пролог ничего не генерирует.
	/// </summary>
	public IReadOnlyList<BoundFieldInitializer> Initializers { get; init; } = [];

	/// <summary>
	/// Цепочка <c>: $(...)</c> вторичного конструктора (spec §8, п.829); null — пролог
	/// выполняется в этом конструкторе. Взаимоисключающе с <see cref="Initializers"/>.
	/// </summary>
	public BoundConstructorChain? Chain { get; init; }

	/// <summary>
	/// Вызовы конструкторов прямых родителей в корне цепочки (slice A3a): <c>[A]</c> — это
	/// <c>[A()]</c>, <c>[A(x), B(y)]</c> передаёт аргументы в порядке объявления. Пусто — родителей
	/// нет или у конструктора есть цепочка <c>: $(...)</c> (родителей инициализирует её корень).
	/// Вызовы идут в прологе до собственных инициализаторов.
	/// </summary>
	public IReadOnlyList<BoundBaseConstructorCall> BaseCalls { get; init; } = [];
}

/// <summary>Результат привязки одного модуля: функции и все диагностики (включая ошибки объявлений).</summary>
public sealed class BoundModule(
	ModuleSymbol symbol,
	IReadOnlyList<BoundFunction> functions,
	IReadOnlyList<Diagnostic> diagnostics)
{
	public ModuleSymbol Symbol { get; } = symbol;

	public IReadOnlyList<BoundFunction> Functions { get; } = functions;

	public IReadOnlyList<Diagnostic> Diagnostics { get; } = diagnostics;

	/// <summary>
	/// Декларативные динамические типы (<c>reflect.define_type</c> с константными шагами):
	/// codegen пишет их в <c>TypePool</c>, чтобы тип пережил загрузку <c>.kbc</c>.
	/// Runtime-методы/свойства сюда не входят — они остаются в
	/// <c>Kern.Runtime.Reflection.RuntimeTypeRegistry</c>.
	/// </summary>
	public IReadOnlyList<DynamicTypeDeclaration> DynamicTypes { get; init; } = [];

	public BoundFunction? FindFunction(string name) =>
		Functions.FirstOrDefault(function => function.Symbol.Name == name);
}
