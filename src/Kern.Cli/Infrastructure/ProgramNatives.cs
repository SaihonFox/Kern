using Kern.Binding.Resolution;
using Kern.Runtime.Core;
using Kern.Vm.Native;

namespace Kern.Cli.Infrastructure;

/// <summary>Прямые привязки std общие для всех запусков. Остальной каталог нужен только при первом промахе.</summary>
internal sealed partial class ProgramNatives(Func<INativeResolver> fallback) : INativeResolver
{
	private static readonly StaticNativeResolver Static = CreateStatic();
	private readonly Lazy<INativeResolver> _fallback = new(fallback);

	public bool TryResolve(string key, out NativeBinding binding) =>
		Static.TryResolve(key, out binding) || _fallback.Value.TryResolve(key, out binding);

	static partial void AddPublished(NativeTable table);

	private static StaticNativeResolver CreateStatic()
	{
		var table = CoreNativeTable.Create();
		table.AddRange(StdNativeTable.Create());
		AddPublished(table);
		return new StaticNativeResolver(table);
	}
}
