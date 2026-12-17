using System.Reflection;
using System.Text;
using Kern.Binding.Catalog;
using Kern.Bytecode;
using Kern.Cli.Infrastructure;
using Kern.Vm.Values;

namespace Kern.Cli.Build;

internal static partial class NativeCompiler
{
	/// <summary>Закрываем CLR-вызовы при публикации. В хосте остаётся обычный вызов C#.</summary>
	private static bool TryAppendClr(StringBuilder output, CompiledProgram program, string key,
		NativeFunctionDescriptor? descriptor, out string? reason)
	{
		reason = null;
		MethodBase? member = (MethodBase?)descriptor?.Method ?? descriptor?.Constructor;
		if (descriptor is null || member?.DeclaringType is not { } owner)
		{
			reason = "NativeAOT: нет описания CLR для " + key;
			return false;
		}
		if (!member.ContainsGenericParameters && !member.GetParameters().Any(p => p.ParameterType.IsAssignableTo(typeof(Delegate))))
			return true;

		var module = program.Module;
		var used = UsedNativeFunctions(module).Select(i => module.FunctionPool[i]).ToArray();
		var cases = new HashSet<string>();
		int arity = owner.GetGenericArguments().Length;
		foreach (var call in used.Where(fn => fn.NativeKey == key))
		{
			// У свойства экземпляра аргументы хранятся на конструкторе типа.
			var instances = call.NativeTypeArgs < 0 && arity > 0 && member is MethodInfo { IsStatic: false, IsGenericMethod: false }
				? used.Where(f => f.NativeTypeArgs >= 0 && f.NativeKey?.Split('|')[0] == key.Split('|')[0])
				: [call];
			foreach (var fn in instances)
			{
				int[] ids = fn.NativeTypeArgs < 0 ? [] : module.TypeSigListPool[fn.NativeTypeArgs];
				var sigs = ids.Select(i => module.TypeSigPool[i]).ToArray();
				if (call != fn) sigs = sigs.Take(arity).ToArray();
				Type?[] types = [.. sigs.Select(sig => StaticClrType(sig, program))];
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
					var predicate = call != fn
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

	private static Type? StaticClrType(TypeSig sig, CompiledProgram program) => sig switch
	{
		TypeSig.PrimSig p => p.Kind switch
		{
			PrimKind.Bool => typeof(bool), PrimKind.Char => typeof(char), PrimKind.Str => typeof(string),
			PrimKind.I8 => typeof(sbyte), PrimKind.I16 => typeof(short), PrimKind.I32 => typeof(int), PrimKind.I64 => typeof(long),
			PrimKind.U8 => typeof(byte), PrimKind.U16 => typeof(ushort), PrimKind.U32 => typeof(uint), PrimKind.U64 => typeof(ulong),
			PrimKind.F16 => typeof(Half), PrimKind.F32 => typeof(float), PrimKind.F64 => typeof(double),
			PrimKind.Object => typeof(object), PrimKind.Type => typeof(Kern.Vm.Types.KType),
			_ => null
		},
		TypeSig.NamedSig { Args.Length: 0 } named when program.Module.TypePool.Any(t => t.FullName == named.FullName)
			=> typeof(KObject),
		_ => null
	};

	private static string ClrName(Type type)
	{
		if (type.IsArray && type.GetArrayRank() == 1) return ClrName(type.GetElementType()!) + "[]";
		string name = (type.FullName ?? "").Split('`')[0].Replace('+', '.');
		if (name.Length == 0 || !name.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '.'))
			throw new ArgumentException("Неверное имя CLR-типа");
		return "global::" + name + (!type.IsGenericType ? "" :
			"<" + string.Join(", ", type.GetGenericArguments().Select(ClrName)) + ">");
	}

	private static string? DirectCall(MethodBase target)
	{
		var owner = ClrName(target.DeclaringType!);
		var instance = target is MethodInfo { IsStatic: false };
		var receiver = instance ? $"KMarshal.To<{owner}>(args[0])" : owner;
		var parameters = new List<string>();
		int i = instance ? 1 : 0;
		foreach (var p in target.GetParameters())
		{
			string arg = $"args[{i++}]";
			Type type = p.ParameterType;
			if (type.IsByRef || type.IsPointer) return null;
			if (!type.IsAssignableTo(typeof(Delegate)))
				parameters.Add($"KMarshal.To<{ClrName(type)}>({arg})");
			else
			{
				var invoke = type.GetMethod("Invoke")!;
				string[] names = [.. invoke.GetParameters().Select((_, n) => $"x{n}")];
				string inputs = string.Concat(names.Select(n => $", KMarshal.FromObject({n})"));
				string body = $"vm.RunValue({arg}{inputs})";
				if (invoke.ReturnType != typeof(void))
					body = $"KMarshal.To<{ClrName(invoke.ReturnType)}>({body})";
				parameters.Add($"new {ClrName(type)}(({string.Join(", ", names)}) => {body})");
			}
		}

		string args = string.Join(", ", parameters);
		if (target is ConstructorInfo)
			return $"return KMarshal.FromHandle(new {owner}({args}));";
		var method = (MethodInfo)target;
		if (!method.Name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') || method.ReturnType.IsAssignableTo(typeof(Delegate)))
			return null;
		string call;
		if (method.IsSpecialName)
		{
			if (method.Name.StartsWith("get_") && parameters.Count == 0)
				call = receiver + ".@" + method.Name[4..];
			else if (method.Name.StartsWith("set_") && parameters.Count == 1)
				call = receiver + ".@" + method.Name[4..] + " = " + args;
			else return null;
		}
		else
		{
			string generic = !method.IsGenericMethod ? "" :
				"<" + string.Join(", ", method.GetGenericArguments().Select(ClrName)) + ">";
			call = $"{receiver}.@{method.Name}{generic}({args})";
		}
		if (method.ReturnType == typeof(void)) return call + "; return KValue.Void;";
		return DotnetCatalog.IsImportedClr(method.ReturnType)
			? $"return KMarshal.FromHandle({call});" : $"return KMarshal.FromReturn({call});";
	}
}
