using System.Reflection;
using System.Text;
using Kern.Binding.Catalog;
using Kern.Binding.Resolution;
using Kern.Vm.Types;
using Kern.Cli.Infrastructure;

namespace Kern.Cli.Build;

internal static partial class NativeCompiler
{
	/// <summary>Закрываем CLR-вызовы при публикации. В хосте остаётся обычный вызов C#.</summary>
	private static bool TryAppendClr(StringBuilder output, CompiledProgram program, string key,
		NativeFunctionDescriptor? descriptor, Specializations known, out string? reason)
	{
		reason = null;
		MethodBase? member = (MethodBase?)descriptor?.Method ?? descriptor?.Constructor;
		if (descriptor is null || member?.DeclaringType is not { } owner)
		{
			reason = "NativeAOT: нет описания CLR для " + key;
			return false;
		}
		if (!member.ContainsGenericParameters &&
			!member.GetParameters().Any(p => p.ParameterType.IsByRef || p.ParameterType.IsAssignableTo(typeof(Delegate))) &&
			!(member is MethodInfo info && info.ReturnType.IsAssignableTo(typeof(Delegate))))
			return true;

		var module = program.Module;
		var used = UsedNativeFunctions(module).ToArray();
		var cases = new HashSet<string>();
		int arity = owner.GetGenericArguments().Length;
		foreach (int index in used.Where(i => module.FunctionPool[i].NativeKey == key))
		{
			foreach (var arguments in known.For(index))
			{
				bool receiverOnly = arguments.Length == 0 && arity > 0 &&
					member is MethodInfo { IsStatic: false, IsGenericMethod: false };
				IEnumerable<KType[]> instances = receiverOnly
					? used.Where(i => module.FunctionPool[i].NativeKey?.Split('|')[0] == key.Split('|')[0])
						.SelectMany(known.For).Where(types => types.Length >= arity).Select(types => types[..arity])
					: [arguments];
				foreach (var sigs in instances)
				{
					Type?[] types;
					try
					{
						types = [.. sigs.Select(NativeResolver.ClrType)];
					}
					catch (ArgumentException ex)
					{
						reason = $"NativeAOT: невозможно закрыть тип для {key}: {ex.Message}";
						return false;
					}
					if (types.Any(t => t == null) || types.Length != arity + descriptor.MethodGenericParameters.Count)
					{
						reason = $"NativeAOT: нет статической generic-специализации для {key}";
						return false;
					}

					try
					{
						var closed = arity == 0 ? owner : owner.MakeGenericType(types[..arity]!);
						MethodBase target = arity == 0 ? member : (MethodBase)closed.GetMemberWithSameMetadataDefinitionAs(member);
						if (target is MethodInfo { IsGenericMethodDefinition: true } method)
							target = method.MakeGenericMethod(types[arity..]!);
						var code = DirectCall(target);
						if (code == null)
						{
							reason = $"NativeAOT: неподдерживаемая CLR-сигнатура {target.Name}";
							return false;
						}
						var predicate = receiverOnly
							? $"args[0].Ref is KNativeBox {{ Value: {ClrName(closed)} }}"
							: string.Join(" && ", new[] { $"types.Length == {sigs.Length}" }
								.Concat(sigs.Select((sig, i) => $"types[{i}].Canonical == {Literal(sig.Canonical)}")));
						cases.Add($"if ({predicate}) {{ {code} }}");
					}
					catch (ArgumentException)
					{
						reason = $"NativeAOT: требуется динамическая generic-специализация для {key}";
						return false;
					}
				}
			}
		}

		if (cases.Count == 0)
		{
			reason = $"NativeAOT: получатель generic-типа {owner.Name} неизвестен";
			return false;
		}

		output.AppendLine($"table.Add({Literal(key)}, {descriptor.SignatureParameterCount}, static (vm, args, types) => {{");
		foreach (var branch in cases) output.AppendLine(branch);
		output.AppendLine("throw new Kern.Vm.Execution.KernPanic(\"Нет статической специализации CLR-вызова\"); });");
		return true;
	}
}
