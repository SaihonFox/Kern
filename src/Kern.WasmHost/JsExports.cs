using System.Runtime.InteropServices.JavaScript;

namespace Kern.WasmHost;

public static partial class KernExports
{
	/// <summary>
	/// Точка входа браузерной сборки (JsModule): вызывается из JavaScript как
	/// <c>await page.Run(args)</c> и возвращает код выхода программы.
	/// </summary>
	[JSExport]
	public static async Task<int> Run(string[] args)
	{
		await Task.Yield();
		return HostRunner.Run(args);
	}
}
