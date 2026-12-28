using Kern.Binding.Resolution;

namespace Kern.Runtime.Core;

public static partial class StdNativeTable
{
	/// <summary>Общая таблица стандартной библиотеки для CLI, NativeAOT и WASM.</summary>
	public static NativeTable Create()
	{
		var table = CreateRuntime();
		table.AddRange(CreateCollections());
#if !NETWASM || KERN_JSON_TOOLS
		table.AddRange(JsonToolsTable.Create());
#endif
		return table;
	}
}
