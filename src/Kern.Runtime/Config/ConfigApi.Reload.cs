using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Vm.Execution;

namespace Kern.Runtime.Config;

public static partial class ConfigApi
{
	/// <summary>
	/// <c>config.reload_if_changed(path, current)</c> перечитывает файл и обновляет текущий объект
	/// только при изменении ключей, их порядка или значений. При ошибке оставляет прежние настройки.
	/// Вызывайте периодически для отслеживания изменений.
	/// </summary>
	[KernName("reload_if_changed")]
	[KernMember]
	[KernCapability("fs.read", PathArgument = 0)]
	public static KResult<bool, string> ReloadIfChanged(string path, KernConfig current, Interpreter interpreter)
	{
		var loaded = Load(path, interpreter);
		if (!loaded.IsOk)
			return KResult<bool, string>.Failure(loaded.Err);

		var next = loaded.Ok;
		if (current.Order.SequenceEqual(next.Order) &&
			current.Order.All(key => EqualSetting(current.Values[key], next.Values[key])))
			return KResult<bool, string>.Success(false);

		current.Values.Clear();
		current.Order.Clear();
		foreach (string key in next.Order)
			current.Put(key, next.Values[key]);
		return KResult<bool, string>.Success(true);
	}

	private static bool EqualSetting(object first, object second) =>
		first is List<string> a && second is List<string> b ? a.SequenceEqual(b) : Equals(first, second);
}
