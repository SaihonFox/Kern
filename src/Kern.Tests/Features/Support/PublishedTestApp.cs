using Xunit;

namespace Kern.Tests.Features.Support;

internal static class PublishedTestApp
{
	/// <summary>Windows иногда удерживает загруженную DLL сразу после завершения процесса.</summary>
	public static async Task CleanAsync(DirectoryInfo directory)
	{
		for (int attempt = 0; ; attempt++)
		{
			try
			{
				directory.Delete(recursive: true);
				return;
			}
			catch (DirectoryNotFoundException)
			{
				return;
			}
			catch (Exception e) when (OperatingSystem.IsWindows() && attempt < 6 &&
				e is IOException or UnauthorizedAccessException)
			{
				await Task.Delay(50 << attempt, TestContext.Current.CancellationToken);
			}
		}
	}
}
