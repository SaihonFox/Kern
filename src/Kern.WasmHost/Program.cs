namespace Kern.WasmHost;

internal static class Program
{
	public static Task<int> Main(string[] args) => HostRunner.RunAsync(args);
}
