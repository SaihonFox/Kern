using Kern.Vm.Native;
using Kern.Vm.Execution;

namespace Kern.Binding.Resolution;

/// <summary>
/// Статическая таблица <c>NativeKey → NativeBinding</c> для профилей без reflection
/// (W2, <c>kernc wasm</c>). Таблица заполняется сгенерированным кодом до запуска
/// программы; во время выполнения остаётся только поиск по строковому ключу.
/// </summary>
public sealed class NativeTable
{
	private readonly Dictionary<string, NativeBinding> _bindings = new(StringComparer.Ordinal);

	/// <summary>Сколько привязок в таблице.</summary>
	public int Count => _bindings.Count;

	/// <summary>Ключи привязок в порядке добавления (для диагностики/тестов).</summary>
	public IReadOnlyCollection<string> Keys => _bindings.Keys;

	/// <summary>Добавить привязку; повторный ключ — ошибка генерации таблицы.</summary>
	public void Add(string key, NativeBinding binding)
	{
		ArgumentException.ThrowIfNullOrEmpty(key);
		ArgumentNullException.ThrowIfNull(binding);
		if (!_bindings.TryAdd(key, binding))
			throw new InvalidOperationException($"статическая таблица нативов: ключ '{key}' встречается дважды");
	}

	/// <summary>Добавить привязку по частям.</summary>
	public void Add(string key, int parameterCount, NativeInvoke invoke) =>
		Add(key, new NativeBinding
		{
			ParameterCount = parameterCount,
			Invoke = (vm, arguments, types) =>
			{
				try
				{
					return invoke(vm, arguments, types);
				}
				catch (Exception error) when (error is not KernPanic)
				{
					throw new KernPanic($"нативный вызов '{NativeKey.Describe(key)}' завершился ошибкой: {error.Message}", error);
				}
			},
		});

	/// <summary>Добавить все привязки другой таблицы; повторный ключ — ошибка.</summary>
	public void AddRange(NativeTable other)
	{
		ArgumentNullException.ThrowIfNull(other);
		foreach ((string key, NativeBinding binding) in other._bindings)
			Add(key, binding);
	}

	public bool TryGet(string key, out NativeBinding binding) =>
		_bindings.TryGetValue(key, out binding!);

	/// <summary>Создать готовую таблицу из набора привязок.</summary>
	public static NativeTable Create(IEnumerable<KeyValuePair<string, NativeBinding>> entries)
	{
		ArgumentNullException.ThrowIfNull(entries);
		var table = new NativeTable();
		foreach ((string key, NativeBinding binding) in entries)
			table.Add(key, binding);
		return table;
	}
}
