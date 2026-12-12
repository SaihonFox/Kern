using Kern.Binding.Catalog;
using Kern.Binding.Generation;
using Kern.Vm.Native;

namespace Kern.Binding.Resolution;

/// <summary>Целевой профиль линковки нативов.</summary>
public enum NativeLinkTarget
{
	/// <summary>Обычный CLI: доступен полный reflection-резолвер.</summary>
	Cli,

	/// <summary>WASM: только статическая таблица, без reflection.</summary>
	Wasm,
}

/// <summary>Одна проблема линковки нативов.</summary>
/// <param name="Key">Ключ привязки, если он известен.</param>
/// <param name="Message">Русское сообщение для пользователя.</param>
public sealed record NativeLinkIssue(string Key, string Message);

/// <summary>
/// Проверка, что программа слинкуется с выбранным профилем (W2b/W2c). Для wasm
/// запрещены <c>kern.reflection</c>/<c>type</c>, <c>use dotnet</c>, generic-нативы,
/// <c>ref</c>/<c>out</c> и делегаты, а каждый используемый натив обязан быть в
/// статической таблице.
/// </summary>
public static class NativeLinkPolicy
{
	/// <summary>
	/// Проверить используемые ключи. <paramref name="descriptors"/> может быть пустым —
	/// тогда проверяются только имена ключей и наличие привязок в таблице.
	/// </summary>
	public static IReadOnlyList<NativeLinkIssue> Check(
		IEnumerable<string> usedKeys,
		IReadOnlyDictionary<string, NativeFunctionDescriptor>? descriptors,
		NativeTable? table,
		NativeLinkTarget target)
	{
		ArgumentNullException.ThrowIfNull(usedKeys);
		var issues = new List<NativeLinkIssue>();
		if (target == NativeLinkTarget.Cli)
			return issues;

		var seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (string key in usedKeys)
		{
			if (string.IsNullOrEmpty(key) || !seen.Add(key))
				continue;
			string description = NativeKey.Describe(key);
			if (key.StartsWith("kern.reflection", StringComparison.Ordinal) ||
				key.StartsWith("reflect|", StringComparison.Ordinal) ||
				key.StartsWith("type_builder|", StringComparison.Ordinal) ||
				key.StartsWith("type|", StringComparison.Ordinal))
			{
				issues.Add(new NativeLinkIssue(
					key,
					$"kern.reflection/type недоступен в wasm-профиле: '{description}'"));
				continue;
			}

			if (key.StartsWith("kern.time|sleep|", StringComparison.Ordinal) ||
				key.StartsWith("kern.core|delay|", StringComparison.Ordinal))
			{
				issues.Add(new NativeLinkIssue(key, $"таймер '{description}' недоступен в wasm-профиле"));
				continue;
			}

			if (key.StartsWith("dotnet:", StringComparison.Ordinal))
			{
				issues.Add(new NativeLinkIssue(
					key,
					$"use dotnet недоступен в wasm-профиле: '{description}'"));
				continue;
			}

			NativeFunctionDescriptor? descriptor =
				descriptors is not null && descriptors.TryGetValue(key, out NativeFunctionDescriptor? found)
					? found
					: null;
			if (descriptors is not null && descriptor is null)
			{
				issues.Add(new NativeLinkIssue(
					key,
					$"натив '{description}' отсутствует в каталоге: нечем сгенерировать статическую привязку"));
				continue;
			}

			if (descriptor is not null && StaticNativeTableGenerator.TryDescribeUnsupported(descriptor, out string? reason))
			{
				issues.Add(new NativeLinkIssue(
					key,
					$"натив '{description}' не поддержан в wasm-профиле: {reason}"));
				continue;
			}

			if (table is not null && !table.TryGet(key, out _))
			{
				issues.Add(new NativeLinkIssue(
					key,
					$"натив '{description}' не найден в статической таблице wasm-профиля"));
			}
		}

		return issues;
	}
}
