using Kern.Binding.Attributes;
using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Reflection;

/// <summary>Описание поля типа для <c>type.fields</c> (spec round 18).</summary>
[KernType("field_info")]
public sealed class KernFieldInfo(KClassType owner, FieldDef field)
{
	public KClassType Owner { get; } = owner;

	public FieldDef Field { get; } = field;
}

/// <summary>Описание метода для <c>type.get_method</c>.</summary>
[KernType("method_info")]
public sealed class KernMethodInfo(
	KClassType? owner,
	FunctionDef? method,
	RuntimeMethod? runtime = null,
	bool? nativeReceiver = null,
	KType[]? nativeTypeArguments = null,
	int openTypeParameterCount = 0)
{
	public KClassType? Owner { get; } = owner;

	public bool? NativeReceiver { get; } = nativeReceiver;

	public bool HasNativeReceiver => NativeReceiver == true;

	public KType[]? NativeTypeArguments { get; } = nativeTypeArguments;

	public int OpenTypeParameterCount { get; } = openTypeParameterCount;

	/// <summary>Метод из <c>.kbc</c>; null у динамического метода.</summary>
	public FunctionDef? Method { get; } = method;

	/// <summary>Динамический метод, добавленный <c>reflect.define_type</c>.</summary>
	public RuntimeMethod? Runtime { get; } = runtime;
}

/// <summary>Описание свойства (<c>property_info</c>).</summary>
[KernType("property_info")]
public sealed class KernPropertyInfo(
	KClassType? owner,
	PropertyDef? property,
	RuntimeProperty? runtime = null)
{
	public KClassType? Owner { get; } = owner;

	internal KernNativeProperty? Native { get; init; }

	internal string Name => Native?.Name ?? Runtime?.Name ?? Property!.Name;

	/// <summary>Свойство из <c>.kbc</c>; null у динамического свойства.</summary>
	public PropertyDef? Property { get; } = property;

	/// <summary>Динамическое свойство, добавленное <c>reflect.define_type</c>.</summary>
	public RuntimeProperty? Runtime { get; } = runtime;
}

/// <summary>Описание параметра функции (<c>param_info</c>).</summary>
[KernType("param_info")]
public sealed class KernParamInfo(int index, string name, TypeSig type)
{
	public int Index { get; } = index;

	public string Name { get; } = name;

	public TypeSig Type { get; } = type;
}

/// <summary>Описание атрибута (<c>#[entity("users")]</c>).</summary>
[KernType("attribute_info")]
public sealed class KernAttributeInfo(AttributeUse attribute)
{
	public AttributeUse Attribute { get; } = attribute;
}

/// <summary>Члены <c>field_info</c> (Kotlin-стиль: <c>f.name</c>, <c>f.type</c>, <c>f.get(obj)</c>).</summary>
[KernType("field_info")]
public static class FieldInfoApi
{
	[KernProperty]
	public static string Name(KNativeBox self) => Require(self).Field.Name;

	[KernProperty]
	[KernReturn("type")]
	public static KValue Type(Interpreter interpreter, KNativeBox self)
	{
		KernFieldInfo info = Require(self);
		try
		{
			return KValue.Obj(interpreter.Types.FromSig(info.Field.Type, info.Owner));
		}
		catch (InvalidOperationException)
		{
			return KValue.Obj(interpreter.Types.Prim(PrimKind.Object));
		}
	}

	/// <summary><c>get(obj)</c>: значение поля у объекта.</summary>
	[KernMember]
	public static KValue Get(KNativeBox self, KValue target) =>
		RequireTarget(self, target).GetField(Require(self).Field.Slot);

	[KernProperty]
	[KernReturn("list<attribute_info>")]
	public static KValue Attributes(Interpreter interpreter, KNativeBox self)
	{
		var values = Require(self).Field.Attributes
			.Select(attribute => KValue.Obj(new KNativeBox(new KernAttributeInfo(attribute))))
			.ToArray();
		return KValue.Obj(new KList(interpreter.Types.Prim(PrimKind.Object), values));
	}

	private static KernFieldInfo Require(KNativeBox self) => self.Value switch
	{
		KernFieldInfo info => info,
		_ => throw new KernPanic($"field_info: ожидалось описание поля, получено {self.Value.GetType().Name}"),
	};

	private static KObject RequireTarget(KNativeBox self, KValue target) =>
		target.Ref is KObject instance && instance.Type.Definition == Require(self).Owner.Definition
			? instance
			: throw new KernPanic($"field_info.get: ожидался объект типа '{Require(self).Owner.Canonical}'");
}

/// <summary>Члены <c>method_info</c> (C#-стиль: <c>m.call(obj, [args])</c>).</summary>
[KernType("method_info")]
public static partial class MethodInfoApi
{
	[KernProperty]
	public static string Name(KNativeBox self) => Require(self).Runtime?.Name ?? Require(self).Method!.Name;

	/// <summary><c>call(obj, [args])</c>: вызвать метод в VM.</summary>
	[KernMember]
	public static KValue Call(Interpreter interpreter, KNativeBox self, KValue target, KValue arguments)
	{
		KernMethodInfo info = Require(self);
		KValue[] values = ListValues(arguments);
		if (info.Runtime is { } runtime)
		{
			if (runtime.IsStatic)
				return interpreter.RunValue(runtime.Function, values);
			KValue[] instanceCall = new KValue[values.Length + 1];
			instanceCall[0] = target;
			Array.Copy(values, 0, instanceCall, 1, values.Length);
			return interpreter.RunValue(runtime.Function, instanceCall);
		}

		if (info.NativeReceiver == false)
			return InvokeMethod(interpreter, info, values);
		KValue[] call = new KValue[values.Length + 1];
		call[0] = target;
		Array.Copy(values, 0, call, 1, values.Length);
		return InvokeMethod(interpreter, info, call);
	}

	/// <summary>Подставляет собственные аргументы обобщённого нативного метода.</summary>
	[KernMember]
	[KernName("make_generic_method")]
	[KernReturn("method_info")]
	public static KValue MakeGenericMethod(KNativeBox self, [KernParameterType("list<type>")] KValue typeArguments)
	{
		KernMethodInfo info = Require(self);
		if (info.OpenTypeParameterCount == 0)
			throw new KernPanic("make_generic_method: метод не содержит открытых параметров типа");
		if (typeArguments.Ref is not KList supplied || supplied.Count != info.OpenTypeParameterCount)
			throw new KernPanic($"make_generic_method: ожидается аргументов типа: {info.OpenTypeParameterCount}");

		KType[] arguments = [.. info.NativeTypeArguments!, .. supplied.Items.Select(value =>
			value.Ref as KType ?? throw new KernPanic("make_generic_method: ожидался аргумент типа type"))];
		var specialized = TypeMembers.SpecializeNativeMethod(info.Method!, arguments);
		return KValue.Obj(new KNativeBox(new KernMethodInfo(info.Owner, specialized,
			nativeReceiver: info.NativeReceiver, nativeTypeArguments: arguments)));
	}

	private static KValue InvokeMethod(Interpreter interpreter, KernMethodInfo info, KValue[] args)
	{
		if (info.OpenTypeParameterCount != 0)
			throw new KernPanic($"Метод '{info.Method!.Name}' требует подстановки типов через make_generic_method");
		return info.NativeTypeArguments is { } types
			? interpreter.RunNativeMethod(info.Method!, args, types)
			: interpreter.RunValue(KValue.Obj(info.Method!), args);
	}

	private static KernMethodInfo Require(KNativeBox self) => self.Value switch
	{
		KernMethodInfo info => info,
		_ => throw new KernPanic($"method_info: ожидалось описание метода, получено {self.Value.GetType().Name}"),
	};

	private static KValue[] ListValues(KValue arguments) =>
		arguments.Ref is KList list
			? [.. list.Items]
			: throw new KernPanic($"method_info.call: ожидался список аргументов, получено {arguments.TypeName}");
}

/// <summary>Члены <c>attribute_info</c>: имя и аргументы атрибута.</summary>
[KernType("attribute_info")]
public static partial class AttributeInfoApi
{
	[KernProperty]
	public static string Name(KNativeBox self) => Require(self).Attribute.Name;

	[KernProperty]
	[KernReturn("list<object>")]
	public static KValue Args(Interpreter interpreter, KNativeBox self)
	{
		var values = Require(self).Attribute.Args.Select(ToValue).ToArray();
		return KValue.Obj(new KList(interpreter.Types.Prim(PrimKind.Object), values));
	}

	private static KernAttributeInfo Require(KNativeBox self) => self.Value switch
	{
		KernAttributeInfo info => info,
		_ => throw new KernPanic($"attribute_info: ожидался атрибут, получено {self.Value.GetType().Name}"),
	};

	internal static KValue ToValue(KConst value) => value.Kind switch
	{
		KConstKind.Str => KValue.Str(value.AsStr),
		KConstKind.Bool => KValue.Bool(value.AsBool),
		KConstKind.Char => KValue.Char(value.AsChar),
		KConstKind.I64 => KValue.I64(value.AsI64),
		KConstKind.F64 => KValue.F64(value.AsF64),
		KConstKind.Nil => KValue.Nil,
		_ => KValue.None,
	};
}

/// <summary>
/// Члены значения <c>type</c> (spec round 18): <c>name</c>, <c>fields</c>,
/// <c>has_attribute</c>, <c>attribute</c>, <c>get_method</c>, <c>create</c>, <c>get</c>.
/// Значение приходит как <see cref="KType"/> в <c>KValue.Ref</c>.
/// </summary>
[KernType("type", InstanceBindingName = "object")]
public static partial class TypeMembers
{
	[KernProperty]
	public static string Name(KValue self) => Require(self) switch
	{
		KClassType @class => @class.Definition.Name,
		KBuiltinGenericType builtin => builtin.Canonical,
		_ => Require(self).Canonical,
	};

	/// <summary><c>fields</c>: экземплярные поля в порядке раскладки.</summary>
	[KernProperty]
	[KernReturn("list<field_info>")]
	public static KValue Fields(Interpreter interpreter, KValue self)
	{
		var fields = new List<KValue>();
		if (Require(self) is not KClassType @class)
			return KValue.Obj(new KList(interpreter.Types.Prim(PrimKind.Object), fields));
		foreach (FieldDef field in @class.Definition.Fields)
		{
			if ((field.Flags & MemberFlags.Static) != 0 || field.Name.StartsWith("$slot", StringComparison.Ordinal))
				continue;
			fields.Add(KValue.Obj(new KNativeBox(new KernFieldInfo(@class, field))));
		}
		return KValue.Obj(new KList(interpreter.Types.Prim(PrimKind.Object), fields));
	}

	[KernName("has_attribute")]
	[KernMember]
	public static bool HasAttribute(KValue self, string name) =>
		Require(self) is KClassType @class && Attributes(@class).Any(attribute => attribute.Name == name);

	[KernMember]
	[KernReturn("attribute_info?")]
	public static KValue Attribute(KValue self, string name) =>
		Require(self) is KClassType @class && Attributes(@class).FirstOrDefault(attribute => attribute.Name == name) is { } found
			? KValue.Obj(new KNativeBox(new KernAttributeInfo(found)))
			: KValue.Nil;

	[KernName("get_method")]
	[KernMember]
	[KernReturn("method_info?")]
	public static KValue GetMethod(Interpreter interpreter, KValue self, string name)
	{
		var method = ReflectedMethods(interpreter, Require(self))
			.FirstOrDefault(method => (method.Runtime?.Name ?? method.Method!.Name) == name);
		return method is null ? KValue.Nil : BoxMethod(method);
	}

	/// <summary><c>create([args])</c>: создать экземпляр через конструктор (или поля).</summary>
	[KernMember]
	public static KValue Create(Interpreter interpreter, KValue self, KValue arguments)
	{
		KClassType @class = RequireClass(self);
		KValue[] values = arguments.Ref is KList list
			? [.. list.Items]
			: throw new KernPanic($"type.create: ожидался список аргументов, получено {arguments.TypeName}");

		KValue[] fields = new KValue[@class.Definition.Fields.Count];
		Array.Fill(fields, KValue.None);
		var instance = new KObject(@class, fields, @class.Definition.Kind is TypeDefKind.Unit or TypeDefKind.ImmutableUnit);

		if (@class.Definition.Ctors.Count > 0)
		{
			FunctionDef constructor = interpreter.Module.FunctionPool[@class.Definition.Ctors[0]];
			KValue[] call = new KValue[values.Length + 1];
			call[0] = KValue.Obj(instance);
			Array.Copy(values, 0, call, 1, values.Length);
			interpreter.RunValue(KValue.Obj(constructor), call);
			return KValue.Obj(instance);
		}

		if (values.Length != fields.Length)
			throw new KernPanic($"type.create: '{@class.Canonical}' ждёт {fields.Length} значений полей, передано {values.Length}");
		for (var index = 0; index < values.Length; index++)
			instance.SetField(index, values[index]);
		return KValue.Obj(instance);
	}

	/// <summary><c>get(obj, "field")</c>: значение поля или геттера свойства.</summary>
	[KernMember]
	public static KValue Get(Interpreter interpreter, KValue self, KValue target, string name)
	{
		KType type = Require(self);
		if (type is not KClassType @class || target.Ref is not KObject instance)
			return PropertyInfoApi.Get(interpreter, RequireNativeProperty(interpreter, type, name), target);
		foreach (FieldDef field in @class.Definition.Fields)
			if (field.Name == name && (field.Flags & MemberFlags.Static) == 0)
				return instance.GetField(field.Slot);
		if (RuntimeTypeRegistry.Find(@class.Definition) is { } runtime)
			foreach (RuntimeProperty property in runtime.Properties)
				if (property.Name == name && property.Getter is { } getter)
					return interpreter.RunValue(getter, [KValue.Obj(instance)]);
		foreach (TypeDef definition in Layout(interpreter, @class))
		{
			foreach (PropertyDef property in definition.Properties)
				if (property.Name == name && property.Getter >= 0)
					return interpreter.RunValue(
						KValue.Obj(interpreter.Module.FunctionPool[property.Getter]),
						[KValue.Obj(instance)]);
		}

		return PropertyInfoApi.Get(interpreter, RequireNativeProperty(interpreter, type, name), target);
	}

	private static KType Require(KValue self) =>
		self.Ref as KType ?? throw new KernPanic($"type: ожидалось значение типа, получено {self.TypeName}");

	private static KClassType RequireClass(KValue self) =>
		Require(self) as KClassType ?? throw new KernPanic($"type: '{self.Ref}' не является объявленным типом");

	private static IReadOnlyList<AttributeUse> Attributes(KClassType @class) =>
		@class.Definition.Attributes;

	/// <summary>Тип, его предки (родители раньше потомков) и динамические члены.</summary>
	internal static IEnumerable<TypeDef> Layout(Interpreter interpreter, KClassType @class)
	{
		var visited = new HashSet<string>(StringComparer.Ordinal);
		var result = new List<TypeDef>();
		Walk(interpreter, @class, visited, result);
		return result;
	}

	private static void Walk(
		Interpreter interpreter,
		KClassType @class,
		HashSet<string> visited,
		List<TypeDef> result)
	{
		if (!visited.Add(@class.Definition.FullName))
			return;
		foreach (TypeSig parent in @class.Definition.Parents)
		{
			try
			{
				if (interpreter.Types.FromSig(parent, @class) is KClassType parentType)
					Walk(interpreter, parentType, visited, result);
			}
			catch (InvalidOperationException)
			{
				// Повреждённый/неизвестный родитель пропускаем, как в type.parents.
			}
		}

		result.Add(@class.Definition);
	}
}
