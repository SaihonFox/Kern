using Kern.Binding.Attributes;
using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Reflection;

/// <summary>
/// Динамический тип, собранный <c>reflect.define_type</c> (spec round 18): поля задаются
/// во время выполнения, <c>build()</c> возвращает значение <c>type</c>.
/// </summary>
[KernType("type_builder")]
public sealed class KernTypeBuilder(string name)
{
	private sealed class BuilderField(string fieldName, KType type)
	{
		public string Name { get; } = fieldName;
		public KType Type { get; } = type;
		public List<AttributeUse> Attributes { get; } = [];
	}

	private readonly List<BuilderField> _fields = [];
	private readonly List<AttributeUse> _attributes = [];
	private readonly List<string> _generics = [];
	private readonly List<KType> _parents = [];
	private readonly List<RuntimeMethod> _methods = [];
	private readonly List<RuntimeProperty> _properties = [];
	private bool _unit;
	private TypeDef? _definition;
	private KClassType? _type;

	public string TypeName { get; } = name;

	public KernTypeBuilder AsUnit()
	{
		_unit = true;
		return this;
	}

	/// <summary>Добавить generic-параметр динамического типа.</summary>
	public KernTypeBuilder AddGeneric(string name)
	{
		if (_definition is not null)
			throw new KernPanic("type_builder: generic нельзя добавить после build()");
		if (name.Length == 0 || _generics.Contains(name))
			throw new KernPanic($"type_builder: недопустимый generic-параметр '{name}'");
		_generics.Add(name);
		return this;
	}

	/// <summary>Добавить родителя динамического типа.</summary>
	public KernTypeBuilder AddParent(KType type)
	{
		if (_definition is not null)
			throw new KernPanic("type_builder: родителя нельзя добавить после build()");
		_parents.Add(type);
		return this;
	}

	public KernTypeBuilder AddField(string fieldName, KType type)
	{
		if (_definition is not null)
			throw new KernPanic("type_builder: поле нельзя добавить после build()");
		_fields.Add(new BuilderField(fieldName, type));
		return this;
	}

	/// <summary>Добавить метод динамического типа; тело — Kern-функция.</summary>
	public KernTypeBuilder AddMethod(
		string methodName,
		IReadOnlyList<KType> parameters,
		KType returnType,
		KValue function,
		bool isStatic)
	{
		if (_definition is not null)
			throw new KernPanic("type_builder: метод нельзя добавить после build()");
		_methods.Add(new RuntimeMethod(methodName, parameters, returnType, function, isStatic));
		return this;
	}

	/// <summary>Добавить свойство динамического типа (геттер и, возможно, сеттер).</summary>
	public KernTypeBuilder AddProperty(
		string propertyName,
		KType type,
		KValue? getter,
		KValue? setter)
	{
		if (_definition is not null)
			throw new KernPanic("type_builder: свойство нельзя добавить после build()");
		_properties.Add(new RuntimeProperty(propertyName, type, getter, setter));
		return this;
	}

	/// <summary>Добавить атрибут последнему полю (<c>field_attribute("column")</c>).</summary>
	public KernTypeBuilder FieldAttribute(string attribute)
	{
		if (_fields.Count == 0)
			throw new KernPanic("type_builder: field_attribute без поля");
		_fields[^1].Attributes.Add(new AttributeUse(attribute));
		return this;
	}

	/// <summary>Добавить атрибут типу.</summary>
	public KernTypeBuilder AddAttribute(string attribute, IReadOnlyList<KConst> arguments)
	{
		_attributes.Add(new AttributeUse(attribute, [.. arguments]));
		return this;
	}

	public KClassType Build(TypeFactory types) => Build(types, null);

	internal KClassType Build(TypeFactory types, TypeDef? stored)
	{
		if (_type is not null)
			return _type;

		var definition = new TypeDef
		{
			Name = TypeName,
			FullName = TypeName,
			Kind = _unit ? TypeDefKind.Unit : TypeDefKind.Class,
			Attributes = [.. _attributes],
			GenericParams = [.. _generics],
			Parents = [.. _parents.Select(KTypeSignature.From)],
		};

		// Поля родителей копируются в раскладку динамического типа (как у скомпилированного
		// наследника в codegen): свои поля идут после унаследованных.
		var seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (KType parent in _parents)
		{
			if (parent is not KClassType parentClass)
				continue;
			foreach (FieldDef field in parentClass.Definition.Fields)
			{
				if ((field.Flags & MemberFlags.Static) != 0 ||
					field.Name.StartsWith("$slot", StringComparison.Ordinal) ||
					!seen.Add(field.Name))
					continue;
				definition.Fields.Add(new FieldDef
				{
					Name = field.Name,
					Slot = definition.Fields.Count,
					Type = field.Type,
					Attributes = [.. field.Attributes],
				});
			}
		}

		foreach (BuilderField field in _fields)
		{
			if (!seen.Add(field.Name))
				throw new KernPanic($"type_builder: поле '{field.Name}' уже есть у родителя");
			definition.Fields.Add(new FieldDef
			{
				Name = field.Name,
				Slot = definition.Fields.Count,
				Type = KTypeSignature.From(field.Type),
				Attributes = [.. field.Attributes],
			});
		}

		// Скомпилированный тип доступен до вызова build(). Не добавляем его повторно.
		if (stored is { Flags: var flags } && flags.HasFlag(MemberFlags.Generated))
		{
			if (definition.Kind != stored.Kind ||
				!definition.GenericParams.SequenceEqual(stored.GenericParams) ||
				!definition.Parents.Select(p => p.Canonical).SequenceEqual(stored.Parents.Select(p => p.Canonical)) ||
				!definition.Fields.Select(f => (f.Name, f.Type.Canonical)).SequenceEqual(
					stored.Fields.Select(f => (f.Name, f.Type.Canonical))))
				throw new KernPanic($"type_builder: несовместимое повторное объявление '{TypeName}'");
			definition = stored;
		}

		_definition = definition;
		RuntimeMembers members = RuntimeTypeRegistry.For(definition);
		members.Methods.AddRange(_methods);
		members.Properties.AddRange(_properties);
		_type = types.Named(definition);
		return _type;
	}
}

/// <summary>Члены <c>type_builder</c>.</summary>
[KernType("type_builder")]
public static class TypeBuilderApi
{
	[KernName("as_unit")]
	[KernMember]
	[KernReturn("type_builder")]
	public static KValue AsUnit(KNativeBox self) => KValue.Obj(new KNativeBox(Require(self).AsUnit()));

	/// <summary><c>generic(name)</c>: добавить generic-параметр.</summary>
	[KernMember]
	[KernReturn("type_builder")]
	public static KValue Generic(KNativeBox self, string name) =>
		KValue.Obj(new KNativeBox(Require(self).AddGeneric(name)));

	/// <summary><c>parent(type)</c>: добавить родителя.</summary>
	[KernMember]
	[KernReturn("type_builder")]
	public static KValue Parent(KNativeBox self, KValue type) =>
		KValue.Obj(new KNativeBox(Require(self).AddParent(RequireType(type))));

	/// <summary><c>field(name, type)</c>: добавить поле; возвращает builder.</summary>
	[KernMember]
	[KernReturn("type_builder")]
	public static KValue Field(KNativeBox self, string name, KValue type) =>
		KValue.Obj(new KNativeBox(Require(self).AddField(name, RequireType(type))));

	/// <summary><c>field_attribute(name)</c>: атрибут последнего поля.</summary>
	[KernName("field_attribute")]
	[KernMember]
	[KernReturn("type_builder")]
	public static KValue FieldAttribute(KNativeBox self, string name) =>
		KValue.Obj(new KNativeBox(Require(self).FieldAttribute(name)));

	/// <summary><c>method(name, params, return_type, function)</c>: экземплярный метод.</summary>
	[KernMember]
	[KernReturn("type_builder")]
	public static KValue Method(
		KNativeBox self,
		string name,
		KValue parameters,
		KValue returnType,
		KValue function)
	{
		KType[] types = Types(parameters);
		return KValue.Obj(new KNativeBox(
			Require(self).AddMethod(name, types, RequireType(returnType), function, isStatic: false)));
	}

	/// <summary><c>static_method(name, params, return_type, function)</c>.</summary>
	[KernName("static_method")]
	[KernMember]
	[KernReturn("type_builder")]
	public static KValue StaticMethod(
		KNativeBox self,
		string name,
		KValue parameters,
		KValue returnType,
		KValue function)
	{
		KType[] types = Types(parameters);
		return KValue.Obj(new KNativeBox(
			Require(self).AddMethod(name, types, RequireType(returnType), function, isStatic: true)));
	}

	/// <summary><c>property(name, type, getter)</c>: свойство только для чтения.</summary>
	[KernMember]
	[KernReturn("type_builder")]
	public static KValue Property(KNativeBox self, string name, KValue type, KValue getter) =>
		KValue.Obj(new KNativeBox(Require(self).AddProperty(name, RequireType(type), getter, null)));

	/// <summary><c>property(name, type, getter, setter)</c>.</summary>
	[KernName("property")]
	[KernMember]
	[KernReturn("type_builder")]
	public static KValue PropertyWithSetter(
		KNativeBox self,
		string name,
		KValue type,
		KValue getter,
		KValue setter) =>
		KValue.Obj(new KNativeBox(Require(self).AddProperty(name, RequireType(type), getter, setter)));

	/// <summary><c>attribute(name[, args])</c>: атрибут типа.</summary>
	[KernMember]
	[KernReturn("type_builder")]
	public static KValue Attribute(KNativeBox self, string name) =>
		KValue.Obj(new KNativeBox(Require(self).AddAttribute(name, [])));

	[KernMember]
	[KernName("attribute")]
	[KernReturn("type_builder")]
	public static KValue AttributeArgs(KNativeBox self, string name, KValue arguments)
	{
		var args = new List<KConst>();
		if (arguments.Ref is KList list)
			foreach (KValue item in list.Items)
				args.Add(ToConst(item));
		return KValue.Obj(new KNativeBox(Require(self).AddAttribute(name, args)));
	}

	/// <summary><c>build()</c>: зафиксировать тип и вернуть значение <c>type</c>.</summary>
	[KernMember]
	[KernReturn("type")]
	public static KValue Build(Interpreter interpreter, KNativeBox self)
	{
		var builder = Require(self);
		KClassType type = builder.Build(interpreter.Types, interpreter.Module.FindType(builder.TypeName));
		if (!interpreter.Module.TypePool.Contains(type.Definition))
			interpreter.Module.TypePool.Add(type.Definition);
		return KValue.Obj(type);
	}

	private static KernTypeBuilder Require(KNativeBox self) => self.Value switch
	{
		KernTypeBuilder builder => builder,
		_ => throw new KernPanic($"type_builder: ожидался построитель типа, получено {self.Value.GetType().Name}"),
	};

	private static KType RequireType(KValue value) =>
		value.Ref as KType ?? throw new KernPanic($"type_builder.field: ожидался тип, получено {value.TypeName}");

	private static KType[] Types(KValue value) =>
		value.Ref is KList list
			? [.. list.Items.Select(RequireType)]
			: throw new KernPanic($"type_builder.method: ожидался список типов параметров, получено {value.TypeName}");

	private static KConst ToConst(KValue value) => value.Kind switch
	{
		ValueKind.Str => KConst.Str(value.AsStr),
		ValueKind.Bool => KConst.Bool(value.AsBool),
		ValueKind.Char => KConst.Char(value.AsChar),
		ValueKind.I8 or ValueKind.I16 or ValueKind.I32 or ValueKind.I64 => KConst.I64(value.AsI64),
		ValueKind.U8 or ValueKind.U16 or ValueKind.U32 or ValueKind.U64 => KConst.I64((long)value.AsU64),
		ValueKind.F16 or ValueKind.F32 or ValueKind.F64 => KConst.F64(value.AsF64),
		ValueKind.Nil => KConst.Nil,
		_ => KConst.Str(Kern.Binding.Formatting.KernFormat.Value(value)),
	};
}

/// <summary>
/// <c>kern.reflection</c> (spec round 18): <c>reflect.define_type</c> и поиск типов по
/// атрибуту. Рефлексия времени выполнения для существующих типов — члены значения
/// <c>type</c> (<see cref="TypeMembers"/>).
/// </summary>
[KernType("reflect")]
public static class ReflectApi
{
	/// <summary><c>reflect.define_type("Name")</c>: начать построение типа.</summary>
	[KernStatic]
	[KernMember]
	[KernName("define_type")]
	[KernReturn("type_builder")]
	public static KValue DefineType(string name) => KValue.Obj(new KNativeBox(new KernTypeBuilder(name)));

	/// <summary><c>reflect.types_with_attribute("entity")</c>: типы модуля с атрибутом.</summary>
	[KernStatic]
	[KernMember]
	[KernName("types_with_attribute")]
	[KernReturn("list<type>")]
	public static KValue TypesWithAttribute(Interpreter interpreter, string name)
	{
		var types = new List<KValue>();
		foreach (TypeDef definition in interpreter.Module.TypePool)
		{
			if (definition.Attributes.Any(attribute => attribute.Name == name))
				types.Add(KValue.Obj(interpreter.Types.Named(definition)));
		}

		return KValue.Obj(new KList(interpreter.Types.Prim(PrimKind.Type), types));
	}

	/// <summary><c>reflect.type_of(value)</c>: значение <c>type</c> для объекта.</summary>
	[KernStatic]
	[KernMember]
	[KernName("type_of")]
	[KernReturn("type")]
	public static KValue TypeOf(Interpreter interpreter, KValue value) => value.Kind switch
	{		ValueKind.Ref when value.Ref is KObject instance => KValue.Obj(instance.Type),
		ValueKind.Ref when value.Ref is KType type => KValue.Obj(type),
		ValueKind.Str => KValue.Obj(interpreter.Types.Prim(PrimKind.Str)),
		ValueKind.Bool => KValue.Obj(interpreter.Types.Prim(PrimKind.Bool)),
		ValueKind.Char => KValue.Obj(interpreter.Types.Prim(PrimKind.Char)),
		ValueKind.I8 => KValue.Obj(interpreter.Types.Prim(PrimKind.I8)),
		ValueKind.I16 => KValue.Obj(interpreter.Types.Prim(PrimKind.I16)),
		ValueKind.I32 => KValue.Obj(interpreter.Types.Prim(PrimKind.I32)),
		ValueKind.I64 => KValue.Obj(interpreter.Types.Prim(PrimKind.I64)),
		ValueKind.U8 => KValue.Obj(interpreter.Types.Prim(PrimKind.U8)),
		ValueKind.U16 => KValue.Obj(interpreter.Types.Prim(PrimKind.U16)),
		ValueKind.U32 => KValue.Obj(interpreter.Types.Prim(PrimKind.U32)),
		ValueKind.U64 => KValue.Obj(interpreter.Types.Prim(PrimKind.U64)),
		ValueKind.F16 => KValue.Obj(interpreter.Types.Prim(PrimKind.F16)),
		ValueKind.F32 => KValue.Obj(interpreter.Types.Prim(PrimKind.F32)),
		ValueKind.F64 => KValue.Obj(interpreter.Types.Prim(PrimKind.F64)),
		_ => KValue.Obj(interpreter.Types.Prim(PrimKind.Object)),
	};

	/// <summary><c>reflect.types()</c>: объявленные типы модуля.</summary>
	[KernStatic]
	[KernMember]
	[KernReturn("list<type>")]
	public static KValue Types(Interpreter interpreter) =>
		KValue.Obj(new KList(
			interpreter.Types.Prim(PrimKind.Type),
			[.. interpreter.Module.TypePool.Select(definition => KValue.Obj(interpreter.Types.Named(definition)))]));

	/// <summary><c>reflect.find_type(name)</c>: тип по полному или короткому имени.</summary>
	[KernStatic]
	[KernMember]
	[KernName("find_type")]
	[KernReturn("type?")]
	public static KValue FindType(Interpreter interpreter, string name)
	{
		foreach (TypeDef definition in interpreter.Module.TypePool)
			if (definition.FullName == name || definition.Name == name)
				return KValue.Obj(interpreter.Types.Named(definition));
		return KValue.Nil;
	}

	/// <summary><c>reflect.functions()</c>: функции уровня модуля, затем нативные функции, использованные модулем.</summary>
	[KernStatic]
	[KernMember]
	[KernReturn("list<method_info>")]
	public static KValue Functions(Interpreter interpreter) =>
		KValue.Obj(new KList(
			interpreter.Types.Prim(PrimKind.Object),
			[.. ModuleFunctions(interpreter).Concat(NativeFunctions(interpreter))
				.Select(method => KValue.Obj(new KNativeBox(new KernMethodInfo(null, method))))]));

	/// <summary>
	/// <c>reflect.find_function(name)</c>: функция модуля с именем. Нативная функция
	/// находится, только если её имя однозначно; перегрузки — через <c>functions()</c>.
	/// </summary>
	[KernStatic]
	[KernMember]
	[KernName("find_function")]
	[KernReturn("method_info?")]
	public static KValue FindFunction(Interpreter interpreter, string name)
	{
		FunctionDef? found = ModuleFunctions(interpreter).FirstOrDefault(function => function.Name == name);
		if (found is null)
		{
			FunctionDef[] natives = [.. NativeFunctions(interpreter).Where(function => function.Name == name).Take(2)];
			if (natives.Length == 1)
				found = natives[0];
		}
		return found is null ? KValue.Nil : KValue.Obj(new KNativeBox(new KernMethodInfo(null, found)));
	}

	/// <summary><c>reflect.functions_with_attribute(name)</c>.</summary>
	[KernStatic]
	[KernMember]
	[KernName("functions_with_attribute")]
	[KernReturn("list<method_info>")]
	public static KValue FunctionsWithAttribute(Interpreter interpreter, string name) =>
		KValue.Obj(new KList(
			interpreter.Types.Prim(PrimKind.Object),
			[.. ModuleFunctions(interpreter).Concat(NativeFunctions(interpreter))
				.Where(function => function.Attributes.Any(attribute => attribute.Name == name))
				.Select(function => KValue.Obj(new KNativeBox(new KernMethodInfo(null, function))))]));

	/// <summary><c>reflect.module_attributes()</c>.</summary>
	[KernStatic]
	[KernMember]
	[KernName("module_attributes")]
	[KernReturn("list<attribute_info>")]
	public static KValue ModuleAttributes(Interpreter interpreter) =>
		KValue.Obj(new KList(
			interpreter.Types.Prim(PrimKind.Object),
			[.. interpreter.Module.Attributes.Select(attribute => KValue.Obj(new KNativeBox(new KernAttributeInfo(attribute))))]));

	private static IEnumerable<FunctionDef> ModuleFunctions(Interpreter interpreter) =>
		interpreter.Module.FunctionPool.Where(function =>
			(function.Flags & MemberFlags.Native) == 0 &&
			function.OwnerType < 0 &&
			!function.Name.StartsWith("<", StringComparison.Ordinal));

	/// <summary>
	/// Нативные функции, на которые ссылается байткод модуля. В пул попадает весь каталог
	/// подключённых модулей, поэтому «использованные» определяются по операндам вызовов.
	/// </summary>
	private static IEnumerable<FunctionDef> NativeFunctions(Interpreter interpreter)
	{
		KbcModule module = interpreter.Module;
		var used = new SortedSet<int>();
		foreach (FunctionDef function in module.FunctionPool)
		{
			if (function.Code.Length == 0)
				continue;
			var offset = 0;
			while (offset < function.Code.Length)
			{
				var op = (OpCode)function.Code[offset];
				int count = OpCodeInfo.OperandCount(op);
				if (count > 0 &&
					op is OpCode.Call or OpCode.CallGeneric or OpCode.CallVirtual or
						OpCode.CallVirtualGeneric or OpCode.CallBase or OpCode.TailCall)
				{
					int target = function.Code[offset + 1];
					if ((uint)target < (uint)module.FunctionPool.Count &&
						(module.FunctionPool[target].Flags & MemberFlags.Native) != 0)
						used.Add(target);
				}
				offset += 1 + count;
			}
		}
		return used.Select(index => module.FunctionPool[index]);
	}
}
