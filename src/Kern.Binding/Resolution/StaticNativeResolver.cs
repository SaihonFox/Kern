using Kern.Vm.Native;

namespace Kern.Binding.Resolution;

/// <summary>
/// Резолвер нативных привязок без reflection и <c>Expression.Compile</c> (W2):
/// единственный источник привязок — <see cref="NativeTable"/>, сгенерированная
/// на этапе сборки. Неизвестный ключ означает, что профиль не слинкован.
/// </summary>
public sealed class StaticNativeResolver : INativeResolver
{
	private readonly NativeTable _table;

	public StaticNativeResolver(NativeTable table)
	{
		ArgumentNullException.ThrowIfNull(table);
		_table = table;
	}

	/// <summary>Сколько привязок доступно (для диагностики/тестов).</summary>
	public int Count => _table.Count;

	public bool TryResolve(string key, out NativeBinding binding)
	{
		ArgumentException.ThrowIfNullOrEmpty(key);
		return _table.TryGet(key, out binding);
	}
}
