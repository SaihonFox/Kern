using Kern.Bytecode;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Semantics.Overloads;

namespace Kern.Compiler.CodeGen;

/// <summary>
/// Определения пулов модуля: типы, их поля/слоты, функции и нативные привязки.
/// Отделено от <c>CodeGenerator.cs</c>, чтобы эмиссия инструкций и описания символов
/// не разрастались в один файл.
/// </summary>
public sealed partial class CodeGenerator
{
	private readonly Dictionary<TypeSymbol, IReadOnlyList<FieldSymbol>> _instanceLayouts =
		new(ReferenceEqualityComparer.Instance);

	/// <summary>Следующий модульный слот экземплярного поля класса (см. <see cref="ClassFieldSlot"/>).</summary>
	private int _nextClassFieldSlot;

	/// <summary>Native-функция в байткоде: пустое тело, флаг Native и ключ привязки (spec §12).</summary>
	private void DefineNative(FunctionSymbol symbol)
	{
		if (_functionIndices.ContainsKey(symbol) || symbol.NativeKey is null)
			return;

		string? reflectionAttribute = symbol.NativeSelfType is not null || symbol.NativeOwnerType is not null
			? symbol.Kind switch
			{
				FunctionKind.Function => "kern.native_method",
				FunctionKind.Getter or FunctionKind.Setter => "kern.native_property",
				_ => null,
			}
			: null;
		bool reflects = reflectionAttribute is not null;
		var typeParameters = reflects ? symbol.GenericParameters : null;
		var builtin = reflects ? symbol.NativeSelfType as BuiltinGenericType : null;
		var parameterTypes = new List<TypeSig>();
		if (symbol.NativeSelfType is { } self)
			parameterTypes.Add(TypeSigMap.From(self, _module.Name, typeParameters));
		var elementParameter = builtin is null ? null : BuiltinMemberSignatures.ElementParameterType(builtin, symbol.Name);
		parameterTypes.AddRange(symbol.Parameters.Select(parameter =>
			TypeSigMap.From(parameter.Type.Equals(PrimitiveType.Object) && elementParameter is not null
				? elementParameter : parameter.Type, _module.Name, typeParameters)));

		var returnType = symbol.ReturnType ?? PrimitiveType.Void;
		if (builtin is not null && symbol.Kind != FunctionKind.Setter)
			returnType = BuiltinMemberSignatures.ResolveReturnType(builtin, symbol.Name, [], out _) ?? returnType;

		var definition = new FunctionDef
		{
			Name = symbol.Name,
			ParamTypes = [.. parameterTypes],
			ReturnType = TypeSigMap.From(returnType, _module.Name, typeParameters),
			LocalCount = 0,
			MaxStack = 0,
			Flags = MemberFlags.Native | MemberFlags.Static,
			NativeKey = symbol.NativeKey,
		};
		if (reflectionAttribute is not null)
			definition.Attributes.Add(new AttributeUse(
				reflectionAttribute, KConst.Bool(symbol.NativeSelfType is not null), KConst.I64(symbol.GenericParameters.Count)));
		AddCapabilities(definition, symbol);
		AddParameterNames(definition, symbol);
		_functionIndices[symbol] = _module.AddFunction(definition);
	}

	private static void AddCapabilities(FunctionDef definition, FunctionSymbol symbol)
	{
		foreach (string capability in symbol.NativeCapabilities)
		{
			var requirement = new AttributeUse("kern.capability", KConst.Str(capability));
			foreach (var path in symbol.NativePaths)
				if (path.Capability == capability)
					requirement.Args.Add(KConst.I64(path.Index));
			definition.Attributes.Add(requirement);
		}
	}

	private void DefineTypes(BoundModule module)
	{
		foreach (var type in module.Symbol.Types.Values)
		{
			var definition = new TypeDef
			{
				Name = type.Name,
				FullName = TypeSigMap.FullName(type, _module.Name),
				Kind = type.Kind switch
				{
					SymbolKind.Unit => TypeDefKind.Unit,
					SymbolKind.ImmutableUnit => TypeDefKind.ImmutableUnit,
					_ => TypeDefKind.Class
				},
				GenericParams = [.. type.GenericParameterNames],
				Flags = type.IsAbstract ? MemberFlags.Abstract : MemberFlags.None
			};
			definition.Attributes = [.. type.Attributes];

			// Собственные статические поля и статические backing-поля живут в модульном пуле,
			// унаследованные статические члены не наследуются (spec §8).
			foreach (var field in type.Members.OwnFields)
				if (field.IsStatic)
					DefineStaticField(field);

			foreach (var property in type.Members.OwnProperties)
				if (property.BackingField is { IsStatic: true } staticBacking)
					DefineStaticField(staticBacking);

			// Раскладка экземпляра: все предки в топологическом порядке (каждый предок раньше
			// своих потомков, без повторов), затем собственные поля и backing-поля автосвойств.
			// У класса слоты полей модульные (см. ClassFieldSlot): тело метода родителя
			// компилируется один раз и должно находить свои поля в любом наследнике.
			var layout = InstanceLayout(type);
			if (type.IsValueType)
			{
				// unit не наследуется: слоты плотные, по индексу в раскладке.
				foreach (var field in layout)
				{
					var slot = definition.Fields.Count;
					definition.Fields.Add(CreateInstanceField(field, slot, type.GenericParameters));
					_fieldSlots[field] = slot;
				}
			}
			else
			{
				var slots = new int[layout.Count];
				var size = 0;
				for (var index = 0; index < layout.Count; index++)
				{
					slots[index] = ClassFieldSlot(layout[index]);
					if (slots[index] >= size)
						size = slots[index] + 1;
				}

				var bySlot = new FieldDef?[size];
				for (var index = 0; index < layout.Count; index++)
					bySlot[slots[index]] = CreateInstanceField(layout[index], slots[index]);
				for (var slot = 0; slot < size; slot++)
					definition.Fields.Add(bySlot[slot] ?? CreateSlotPadding(slot));
			}

			// Параметры типа владельца остаются в подписи родителя (ParamSig), чтобы VM
			// подставляла аргументы наследника при проверке `is Base<T>` (spec §8/§14).
			definition.Parents =
				[.. type.Bases.Select(baseType => TypeSigMap.From(baseType, _module.Name, type.GenericParameters))];

			_typeDefs[type] = definition;
			_typeIndices[type] = _module.AddType(definition);
		}
	}

	private static void AddParameterNames(FunctionDef definition, FunctionSymbol symbol)
	{
		if (symbol.Parameters.Count > 0 &&
			!definition.Attributes.Any(attribute => attribute.Name == "kern.param_names"))
		{
			definition.Attributes.Add(new AttributeUse(
				"kern.param_names",
				KConst.Str(string.Join(",", symbol.Parameters.Select(parameter => parameter.Name)))));
		}
	}

	/// <summary>
	/// Порядок слотов экземпляра: все предки в топологическом порядке (см.
	/// <see cref="Inheritance.Ancestors"/>), затем собственные поля и backing-поля автосвойств.
	/// Для одиночного наследования это прежний порядок «родитель → наследник»; при нескольких
	/// родителях их части идут в порядке объявления, общий предок — один раз (ромб отвергается
	/// отдельной диагностикой).
	/// </summary>
	private IReadOnlyList<FieldSymbol> InstanceLayout(TypeSymbol type)
	{
		if (_instanceLayouts.TryGetValue(type, out var cached))
			return cached;

		var layout = new List<FieldSymbol>();
		foreach (var ancestor in Inheritance.Ancestors(type))
			AddOwnFields(layout, ancestor);
		AddOwnFields(layout, type);

		_instanceLayouts[type] = layout;
		return layout;
	}

	private static void AddOwnFields(List<FieldSymbol> layout, TypeSymbol type)
	{
		foreach (var field in type.Members.OwnFields)
			if (!field.IsStatic)
				layout.Add(field);

		foreach (var property in type.Members.OwnProperties)
			if (!property.IsStatic && property.BackingField is { } backing)
				layout.Add(backing);
	}

	private FieldDef CreateInstanceField(
		FieldSymbol field, int slot, IReadOnlyList<TypeParameterType>? typeParameters = null) => new()
	{
		Name = field.Name,
		Type = TypeSigMap.From(field.Type, _module.Name, typeParameters),
		Slot = slot,
		Flags = field.IsRequired ? MemberFlags.Readonly : MemberFlags.None,
		Attributes = [.. field.Attributes]
	};

	/// <summary>
	/// Модульный слот экземплярного поля класса. Методы родителей компилируются один раз, поэтому
	/// один и тот же <see cref="FieldSymbol"/> обязан занимать один и тот же индекс в объекте
	/// любого наследника: при нескольких независимых родителях их части не могут начинаться с 0.
	/// Объект выделяет слоты до максимального, промежутки заполняются заглушками
	/// (<see cref="CreateSlotPadding"/>), чтобы <c>TypeDef.Fields.Count</c> оставался размером
	/// массива полей в VM (изменений VM не требуется).
	/// </summary>
	private int ClassFieldSlot(FieldSymbol field)
	{
		if (_fieldSlots.TryGetValue(field, out var existing))
			return existing;

		var slot = _nextClassFieldSlot++;
		_fieldSlots[field] = slot;
		return slot;
	}

	/// <summary>Пустой слот между полями разных родителей: держит размер массива объекта.</summary>
	private static FieldDef CreateSlotPadding(int slot) => new()
	{
		Name = $"$slot{slot}",
		Slot = slot,
		Flags = MemberFlags.Priv | MemberFlags.Padding
	};

	private void DefineTestCases(FunctionSymbol symbol, FunctionDef definition)
	{
		definition.Flags |= MemberFlags.Test;
		var parameters = symbol.Owner is { } owner
			? owner.GenericParameters.Concat(symbol.GenericParameters).ToArray()
			: symbol.GenericParameters.ToArray();
		if (symbol.Parameters.Count != 0 && !symbol.Attributes.Any(a => a.Name == "test_case"))
		{
			Report("KRN2101", $"Тест '{symbol.Name}' с параметрами требует #[test_case(...)]", symbol.Declaration?.Span ?? default);
			return;
		}
		if (symbol.Parameters.Any(p => p.Type is TypeParameterType or NullableType { Underlying: TypeParameterType }))
		{
			Report("KRN2101", "#[test_case] требует конкретных типов параметров", symbol.Declaration?.Span ?? default);
			return;
		}
		if (symbol.IsExtension || symbol.IsAbstract || symbol.Parameters.Any(p => p.Passing != ParameterPassing.Value))
		{
			Report("KRN2101", $"Тест '{symbol.Name}' должен иметь тело и принимать аргументы по значению", symbol.Declaration?.Span ?? default);
			return;
		}

		foreach (var types in symbol.TestCases)
		{
			if (types.Count != parameters.Length)
			{
				Report("KRN2101", $"Тест '{symbol.Name}' ожидает аргументов типа: {parameters.Length}, передано: {types.Count}", symbol.Declaration?.Span ?? default);
				continue;
			}
			if (types.Count == 0)
				continue;
			if (!GenericInference.SatisfiesExplicitConstraints(parameters, types))
			{
				Report("KRN2101", $"Аргументы типа нарушают ограничения теста '{symbol.Name}'", symbol.Declaration?.Span ?? default);
				continue;
			}

			int index = _module.InternTypeSigList(types.Select(type => TypeSigMap.From(type, _module.Name)));
			definition.Attributes.Add(new AttributeUse(AttributeUse.TestTypeArguments, KConst.I64(index)));
		}
	}

	/// <summary>
	/// Функция в пуле: имя, подпись, флаги и владелец. Инициализатор типа получает
	/// уникальное имя <c>Type.&lt;static-init&gt;</c> (Q15b), модульный
	/// <c>&lt;static-init&gt;</c> — языковое и индекс <see cref="KbcModule.StaticInit"/>.
	/// </summary>
	private void Define(BoundFunction function)
	{
		var typeInitializer = function.Symbol is { Name: "<static-init>", Owner: not null };
		var definition = new FunctionDef
		{
			Name = typeInitializer
				? $"{function.Symbol.Owner!.Name}.<static-init>"
				: function.Symbol.Name,
			ParamTypes = [.. function.Parameters.Select(parameter => TypeSigMap.From(parameter.Symbol.Type, _module.Name))],
			ReturnType = function.Symbol.IsAsync
				? TypeSigMap.From(
					new BuiltinGenericType(BuiltinGenericKind.Task, [function.ReturnType]), _module.Name)
				: TypeSigMap.From(function.ReturnType, _module.Name),
			LocalCount = Math.Max(function.LocalCount, function.Parameters.Count),
			MaxStack = 256,
			Flags = function.Symbol.Owner is null ? MemberFlags.Static : MemberFlags.None,
			Attributes = [.. function.Symbol.Attributes]
		};

		if (function.Symbol.Kind == FunctionKind.Constructor)
			definition.Flags |= MemberFlags.Ctor;
		if (function.Symbol.IsStatic)
			definition.Flags |= MemberFlags.Static;
		if (function.Symbol.IsAsync)
			definition.Flags |= MemberFlags.Async;
		if (function.IsGenerator)
			definition.Flags |= MemberFlags.Generator;
		if (function.Symbol.IsAbstract)
			definition.Flags |= MemberFlags.Abstract;
		if (function.Symbol.Attributes.Any(attribute => attribute.Name == "test"))
			DefineTestCases(function.Symbol, definition);
		else if (function.Symbol.Attributes.Any(attribute => attribute.Name == "test_case"))
			Report("KRN2101", "#[test_case] требует #[test]", function.Symbol.Declaration?.Span ?? default);
		if (!function.Symbol.IsAccessor && function.Symbol.Attributes.Any(attribute => attribute.Name == "memo"))
		{
			if (function.Symbol.Parameters.Any(parameter => parameter.Passing != ParameterPassing.Value))
				Report(
					"KRN2101",
					$"функция '{function.Symbol.Name}': #[memo] несовместим с параметрами '&'/'*'",
					function.Symbol.Declaration?.Span ?? default);
			else
				definition.Flags |= MemberFlags.Memo;
		}

		// HTTP-прокси (spec round 10): путь `{id}` ссылается на имена параметров, а в
		// FunctionDef имён нет — добавляем служебный атрибут рядом с #[get]/#[post].
		AddParameterNames(definition, function.Symbol);
		if (function.Symbol.Kind == FunctionKind.Getter)
			definition.Flags |= MemberFlags.Getter;
		else if (function.Symbol.Kind == FunctionKind.Setter)
			definition.Flags |= MemberFlags.Setter;
		else if (function.Symbol.Kind == FunctionKind.Init)
			definition.Flags |= MemberFlags.Init;

		if (PackageForFunction(function) is { } package)
			package.ApplyTo(definition);

		var index = _module.AddFunction(definition);
		_functionIndices[function.Symbol] = index;
		if (function.Symbol.Owner is { } owner && _typeIndices.TryGetValue(owner, out var typeIndex))
		{
			definition.OwnerType = typeIndex;
			if (function.Symbol.Kind == FunctionKind.Constructor)
				_typeDefs[owner].Ctors.Add(index);
			else
				_typeDefs[owner].Methods.Add(index);
		}

		if (function.Symbol.Name == "<static-init>" && function.Symbol.Owner is null)
			_moduleInitializers.Add(index);
		else if (function.Symbol.Name == "main" && function.Symbol.Owner is null)
			_module.EntryPoint = index;
	}

	/// <summary>
	/// Модульный <c>&lt;static-init&gt;</c>: у каждого файла может быть свой инициализатор
	/// со своим пакетным происхождением. Если их несколько, VM получает оболочку без маркера
	/// пакета, которая вызывает все инициализаторы в порядке привязки модулей.
	/// </summary>
	private void FinishModuleInitializers()
	{
		if (_moduleInitializers.Count == 0)
			return;
		if (_moduleInitializers.Count == 1)
		{
			_module.StaticInit = _moduleInitializers[0];
			return;
		}

		var code = new List<int>(_moduleInitializers.Count * 4 + 2);
		foreach (int index in _moduleInitializers)
		{
			code.Add((int)OpCode.Call);
			code.Add(index);
			code.Add(0);
			code.Add((int)OpCode.Pop);
		}
		code.Add((int)OpCode.PushVoid);
		code.Add((int)OpCode.Ret);

		var wrapper = new FunctionDef
		{
			Name = "<static-init>",
			Flags = MemberFlags.Static,
			ParamTypes = [],
			ReturnType = TypeSig.Void,
			LocalCount = 0,
			MaxStack = 4,
			Code = [.. code],
		};
		_module.StaticInit = _module.AddFunction(wrapper);
	}
}
