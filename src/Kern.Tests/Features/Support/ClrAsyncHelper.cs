namespace Kern.Tests.Features.Support;

/// <summary>
/// BCL-подобный тип для проверки <c>Task&lt;T&gt;</c>/<c>ValueTask&lt;T&gt;</c>,
/// возвращаемых CLR-методами (spec §12.10): результат становится <c>task&lt;T&gt;</c>.
/// </summary>
public static class ClrAsyncHelper
{
	public static async ValueTask<int> AnswerAsync(int value)
	{
		await Task.Yield();
		return value + 1;
	}

	public static ValueTask<string> Greeting() => new("hi");
}
