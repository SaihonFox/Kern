using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Reflection;

public static partial class TypeMembers
{
	private static IEnumerable<KernMethodInfo> ReflectedMethods(Interpreter interpreter, KType type)
	{
		var seen = new HashSet<FunctionDef>();
		if (type is KClassType @class)
		{
			foreach (TypeDef definition in Layout(interpreter, @class))
				foreach (int index in definition.Methods)
				{
					FunctionDef method = interpreter.Module.FunctionPool[index];
					if (seen.Add(method))
						yield return new KernMethodInfo(@class, method);
				}
			if (RuntimeTypeRegistry.Find(@class.Definition) is { } runtime)
				foreach (RuntimeMethod method in runtime.Methods)
					yield return new KernMethodInfo(@class, null, method);
		}

		foreach (var method in ReflectedNativeMembers(interpreter, type, "m", "kern.native_method"))
			if (seen.Add(method.Method!))
				yield return method;
	}

	private static IEnumerable<KernMethodInfo> ReflectedNativeMembers(
		Interpreter interpreter, KType type, string kind, string attributeName)
	{
		string owner = type is KClassType nativeClass ? nativeClass.Definition.Name : type.Canonical.Split('<')[0];
		foreach (FunctionDef function in interpreter.Module.FunctionPool)
		{
			if (!function.IsNative || function.NativeKey?.Split('|') is not [var name, _, var memberKind, _, _] ||
				name != owner || memberKind != kind)
				continue;
			var metadata = function.Attributes.FirstOrDefault(attribute => attribute.Name == attributeName);
			if (metadata?.Args.Count != 2 || function.NativeTypeArgs >= 0)
				continue;

			bool receiver = metadata.Args[0].AsBool;
			long arity = metadata.Args[1].AsI64;
			KType[] arguments = type switch
			{
				KBuiltinGenericType builtin => builtin.TypeArgs,
				KClassType native => native.TypeArgs,
				_ => [],
			};
			if (arity == 0)
			{
				if (!receiver || function.ParamTypes is [var self, ..] &&
					interpreter.Types.FromSig(self).Canonical == type.Canonical)
					yield return new KernMethodInfo(type as KClassType, function, nativeReceiver: receiver);
			}
			else if (arity >= arguments.Length)
			{
				var specialized = SpecializeNativeMethod(function, arguments);
				if (receiver && (specialized.ParamTypes.Length == 0 ||
					interpreter.Types.FromSig(specialized.ParamTypes[0]).Canonical != type.Canonical))
					continue;
				yield return new KernMethodInfo(type as KClassType, specialized, nativeReceiver: receiver,
					nativeTypeArguments: arguments, openTypeParameterCount: checked((int)arity - arguments.Length));
			}
		}
	}

	internal static FunctionDef SpecializeNativeMethod(FunctionDef method, KType[] arguments)
	{
		TypeSig Close(TypeSig signature) => signature switch
		{
			TypeSig.ParamSig { Scope: 0 } parameter when (uint)parameter.Index < (uint)arguments.Length => KTypeSignature.From(arguments[parameter.Index]),
			TypeSig.NamedSig named => named with { Args = [.. named.Args.Select(Close)] },
			TypeSig.NullableSig nullable => new TypeSig.NullableSig(Close(nullable.Inner)),
			TypeSig.TupleSig tuple => tuple with { Items = [.. tuple.Items.Select(Close)] },
			TypeSig.UnionSig union => union with { Members = [.. union.Members.Select(Close)] },
			TypeSig.FuncSig function => new TypeSig.FuncSig([.. function.Params.Select(Close)], Close(function.Return)),
			_ => signature,
		};

		return new FunctionDef
		{
			Name = method.Name,
			NativeKey = method.NativeKey,
			Flags = method.Flags,
			ParamTypes = [.. method.ParamTypes.Select(Close)],
			ReturnType = Close(method.ReturnType),
			Attributes = method.Attributes,
		};
	}

	private static KValue BoxMethod(KernMethodInfo method) => KValue.Obj(new KNativeBox(method));
}
