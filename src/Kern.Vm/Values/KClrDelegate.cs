using Kern.Vm.Execution;

namespace Kern.Vm.Values;

/// <summary>
/// Делегат CLR как вызываемое значение Kern (spec §12.10): BCL-метод вернул
/// <c>Func&lt;…&gt;</c>/<c>Action&lt;…&gt;</c>, и его можно звать как обычную функцию.
/// Маршаллинг аргументов и результата делает resolver (VM не знает про CLR-типы),
/// поэтому вызов идёт через <see cref="Invoke"/>-делегат.
/// </summary>
public sealed class KClrDelegate(Delegate value, Func<Interpreter, KValue[], KValue> invoke)
{
	public Delegate Value { get; } = value ?? throw new ArgumentNullException(nameof(value));

	public KValue Invoke(Interpreter interpreter, KValue[] arguments) =>
		invoke(interpreter, arguments);

	public override string ToString() => $"delegate({Value.GetType().Name})";
}
