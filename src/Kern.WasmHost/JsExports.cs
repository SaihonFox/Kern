using System.Runtime.InteropServices.JavaScript;

using Kern.Binding.Resolution;
using Kern.Runtime.Js;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.WasmHost;

public static partial class KernExports
{
	private static readonly Dictionary<string, (Interpreter Vm, KValue Handler)> Handlers = new(StringComparer.Ordinal);

	[JSImport("invoke", "kern")]
	internal static partial string Invoke(string name, string json);

	internal static void Bind(NativeTable table)
	{
		Handlers.Clear();
		Kern.Runtime.Http.BrowserHttp.Bind(table);
		JsApi.Bind(table, Invoke, (name, vm, handler) =>
		{
			if (string.IsNullOrWhiteSpace(name))
				return "1Пустое имя обработчика";
			Handlers[name] = (vm, handler);
			return "0null";
		});
	}

	[JSExport]
	public static string Dispatch(string name, string json)
	{
		if (!Handlers.TryGetValue(name, out var entry))
			return $"1Неизвестный обработчик Kern: {name}";
		try
		{
			var result = (KObject)entry.Vm.RunValue(entry.Handler, KValue.Str(json)).Ref!;
			return (result.Type.Definition.Name == "Ok" ? "0" : "1") + result.GetField(0).AsStr;
		}
		catch (Exception error)
		{
			return "1" + error.Message;
		}
	}

	/// <summary>
	/// Точка входа браузерной сборки (JsModule): вызывается из JavaScript как
	/// <c>await page.Run(args)</c> и возвращает код выхода программы.
	/// </summary>
	[JSExport]
	public static async Task<int> Run(string[] args)
	{
		await Task.Yield();
		return await HostRunner.RunAsync(args);
	}
}
