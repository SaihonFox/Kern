using System.Collections;
using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Bytecode;
using Kern.Runtime.Core;
using Kern.Runtime.Yaml;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Config;

public static partial class ConfigApi
{
	/// <summary>Загружает файл и привязывает поля к объявленному типу.</summary>
	[KernMember]
	[KernReturn("result<T, str>")]
	[KernCapability("fs.read", PathArgument = 0)]
	public static KValue Load<T>(string path, Interpreter interpreter, [KernTypeArgs] KType[] types) =>
		LoadTyped(path, KValue.Nil, envPrefix: null, interpreter, types[0]);

	/// <summary>Загружает файл с переопределениями из окружения.</summary>
	[KernMember]
	[KernReturn("result<T, str>")]
	[KernCapability("fs.read", PathArgument = 0)]
	[KernCapability("env")]
	public static KValue Load<T>(string path, string envPrefix, Interpreter interpreter, [KernTypeArgs] KType[] types) =>
		LoadTyped(path, KValue.Nil, envPrefix, interpreter, types[0]);

	/// <summary>Загружает файл поверх значений по умолчанию.</summary>
	[KernMember]
	[KernReturn("result<T, str>")]
	[KernCapability("fs.read", PathArgument = 0)]
	public static KValue Load<T>(string path, [KernParameterType("T")] KValue defaults,
		Interpreter interpreter, [KernTypeArgs] KType[] types) =>
		LoadTyped(path, defaults, envPrefix: null, interpreter, types[0]);

	/// <summary>Применяет значения по умолчанию, затем файл, затем окружение.</summary>
	[KernMember]
	[KernReturn("result<T, str>")]
	[KernCapability("fs.read", PathArgument = 0)]
	[KernCapability("env")]
	public static KValue Load<T>(string path, [KernParameterType("T")] KValue defaults, string envPrefix,
		Interpreter interpreter, [KernTypeArgs] KType[] types) =>
		LoadTyped(path, defaults, envPrefix, interpreter, types[0]);

	private static KValue LoadTyped(string path, KValue defaults, string? envPrefix, Interpreter interpreter, KType type)
	{
		KValue Error(string message) =>
			KernResults.Err(interpreter, interpreter.Types.Prim(PrimKind.Str), KValue.Str(message));

		if (type is not KClassType settings || !TypedConfigBinder.IsRecord(settings))
			return Error($"config: ожидался объявленный type или unit, получен '{type.Canonical}'");
		if (envPrefix is { Length: 0 })
			return Error("config: env_prefix не может быть пустым");

		var values = new Dictionary<string, ConfigSetting>(StringComparer.Ordinal);
		var loaded = Read(path, (text, format) => ReadSettings(text, format, interpreter, values));
		if (!loaded.IsOk)
			return Error(loaded.Err);

		Dictionary<string, ConfigSetting> environment = envPrefix is null ? [] : ReadEnvironment(envPrefix);
		try
		{
			var binder = new TypedConfigBinder(interpreter, values, environment);
			KValue result = binder.Bind(settings, defaults);
			return KernResults.Ok(interpreter, type, result);
		}
		catch (KernPanic failure)
		{
			return Error(failure.Message);
		}
	}

	private static KResult<bool, string> ReadSettings(string text, string format, Interpreter interpreter,
		Dictionary<string, ConfigSetting> values)
	{
		if (format is "kv" or "env")
		{
			foreach (var pair in ParsePairs(text, stripExport: format == "env").Values)
				values[pair.Key] = new ConfigSetting(KValue.Str((string)pair.Value), IsText: true);
			return KResult<bool, string>.Success(true);
		}

		KResult<KValue, string> document = format == "json"
			? ConfigSetting.ParseJson(text)
			: YamlApi.Parse(text, interpreter);
		if (document.IsErr)
			return KResult<bool, string>.Failure(document.Err);
		if (document.Ok.Ref is not KDict root)
			return KResult<bool, string>.Failure("config: ожидался объект верхнего уровня");

		ConfigSetting.Flatten(root, string.Empty, values);
		return KResult<bool, string>.Success(true);
	}

	private static Dictionary<string, ConfigSetting> ReadEnvironment(string prefix)
	{
		var result = new Dictionary<string, ConfigSetting>(StringComparer.Ordinal);
		foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
		{
			if (entry.Key is not string key || !key.StartsWith(prefix, StringComparison.Ordinal) ||
				key.Length == prefix.Length || entry.Value is not string value)
				continue;

			string path = key[prefix.Length..].Replace("__", ".", StringComparison.Ordinal).ToLowerInvariant();
			result[path] = new ConfigSetting(KValue.Str(value), IsText: true);
		}
		return result;
	}
}
