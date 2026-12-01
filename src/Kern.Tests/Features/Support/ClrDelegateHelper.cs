namespace Kern.Tests.Features.Support;

/// <summary>
/// BCL-подобный тип для проверки делегатов CLR → Kern (spec §12.10): методы возвращают
/// <c>Func</c>/<c>Action</c>, которые Kern получает как вызываемые значения.
/// </summary>
public static class ClrDelegateHelper
{
	public static Func<int, int> Twice() => value => value * 2;

	public static Func<int> Constant(int value) => () => value;

	public static Func<int, int> Compose(Func<int, int> first, Func<int, int> second) =>
		value => second(first(value));

	public static int Apply(Func<int, int> function, int value) => function(value);

	public static Action<string> Echo() => Console.WriteLine;
}
