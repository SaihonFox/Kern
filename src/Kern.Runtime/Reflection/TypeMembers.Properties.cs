using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Reflection;

internal sealed record KernNativeProperty(string Name, KType Owner, KType Type, KernMethodInfo? Getter, KernMethodInfo? Setter);

public static partial class TypeMembers
{
	private static IEnumerable<KernPropertyInfo> ReflectedProperties(Interpreter interpreter, KType type)
	{
		var seen = new HashSet<string>(StringComparer.Ordinal);
		if (type is KClassType owner)
		{
			foreach (var definition in Layout(interpreter, owner))
				foreach (var property in definition.Properties)
				{
					seen.Add(property.Name);
					yield return new KernPropertyInfo(owner, property);
				}

			if (RuntimeTypeRegistry.Find(owner.Definition) is { } runtime)
				foreach (var property in runtime.Properties)
				{
					seen.Add(property.Name);
					yield return new KernPropertyInfo(owner, null, property);
				}
		}

		foreach (var property in ReflectedNativeProperties(interpreter, type))
			if (seen.Add(property.Name))
				yield return new KernPropertyInfo(type as KClassType, null) { Native = property };
	}

	private static IEnumerable<KernNativeProperty> ReflectedNativeProperties(Interpreter interpreter, KType type)
	{
		const string attribute = "kern.native_property";
		var getters = ReflectedNativeMembers(interpreter, type, "g", attribute);
		var setters = ReflectedNativeMembers(interpreter, type, "s", attribute);
		foreach (var group in getters.Concat(setters)
			.Where(accessor => accessor.OpenTypeParameterCount == 0)
			.GroupBy(accessor => (accessor.Method!.Name, accessor.HasNativeReceiver)))
		{
			int offset = group.Key.HasNativeReceiver ? 1 : 0;
			var getter = group.FirstOrDefault(accessor => accessor.Method!.ParamTypes.Length == offset);
			var setter = group.FirstOrDefault(accessor => accessor.Method!.ParamTypes.Length == offset + 1);
			var signature = getter?.Method!.ReturnType ?? setter?.Method!.ParamTypes[offset];
			if (signature is not null)
				yield return new KernNativeProperty(group.Key.Name, type, interpreter.Types.FromSig(signature), getter, setter);
		}
	}

	private static KNativeBox RequireNativeProperty(Interpreter interpreter, KType type, string name)
	{
		var property = ReflectedNativeProperties(interpreter, type).FirstOrDefault(property => property.Name == name);
		return property is not null
			? new KNativeBox(new KernPropertyInfo(type as KClassType, null) { Native = property })
			: throw new KernPanic($"type: у '{type.Canonical}' нет поля или свойства '{name}'");
	}

	private static KValue BoxProperty(KernPropertyInfo property) => KValue.Obj(new KNativeBox(property));
}
