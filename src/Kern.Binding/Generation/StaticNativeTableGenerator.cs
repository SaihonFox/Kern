using System.Reflection;
using System.Text;
using Kern.Binding.Attributes;
using Kern.Binding.Catalog;
using Kern.Binding.Mapping;
using Kern.Binding.Values;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Native;
using Kern.Vm.Values;

namespace Kern.Binding.Generation;

/// <summary>Результат генерации статической таблицы нативов.</summary>
/// <param name="Source">Готовый C#-файл; пустая строка, если нечего генерировать.</param>
/// <param name="Keys">Ключи, для которых сгенерированы привязки.</param>
/// <param name="Diagnostics">Члены, которые нельзя вызвать без reflection (W2b).</param>
public sealed record NativeTableGenerationResult(
	string Source,
	IReadOnlyList<string> Keys,
	IReadOnlyList<string> Diagnostics);

/// <summary>
/// Генератор статической таблицы нативов для wasm-профиля (W2a). Работает во время
/// сборки: читает <see cref="NativeCatalog"/> через reflection и пишет C# с прямыми
/// вызовами CLR-методов и маршаллингом <see cref="Marshalling.KMarshal"/>. Runtime
/// полученного файла не использует reflection.
/// </summary>
public static class StaticNativeTableGenerator
{
	/// <summary>Профиль поставляемых таблиц. Генератор и тест синхронизации используют один перечень.</summary>
	public static IReadOnlyDictionary<string, NativeTableGenerationResult> RuntimeTables(NativeCatalog catalog) =>
		new Dictionary<string, NativeTableGenerationResult>
		{
			["WasiFileTable"] = Generate(catalog, d => d.Owner == "file", "Kern.Runtime.Core", "WasiFileTable"),
			["CoreNativeTable"] = Generate(catalog, d => d.Owner == "kern.core", "Kern.Runtime.Core", "CoreNativeTable"),
			["JsonToolsTable"] = Generate(catalog, d => d.Owner == "kern.json" && d.Name is "query" or "patch" or "validate_schema",
				"Kern.Runtime.Core", "JsonToolsTable"),
			["StdNativeTable"] = Generate(catalog, d =>
				(d.Owner == "kern.json" && d.Name is not ("query" or "patch" or "validate_schema")) ||
				(d.Owner == "kern.test" && d.Name is "assert" or "assert_eq" or "assert_ne" or "assert_near" or "fail") ||
				!(d.Owner == "kern.num" && d.Name is "svd" or "least_squares_svd" or "pca" or "minimize") && d.Owner is
				"derive_slots" or "peg_grammar" or "kern.ini" or "kern.toml" or "kern.yaml" or
				"string_builder" or "kern.ansi" or "kern.xml" or "xml_node" or "kern.regex" or "regex" or "regex_match" or
				"kern.color" or "rgba_color" or "kern.math" or "kern.uuid" or "kern.num" or "kern.text" or "str" or "char" or
				"task" or "kern.time" or "duration" or "datetime" or
				"local_date" or "local_time" or "time_zone" or "stopwatch" or "kern.random" or "rng",
				"Kern.Runtime.Core", "StdNativeTable", "CreateRuntime", partial: true),
			["StdCollectionsNativeTable"] = Generate(catalog, d => d.Owner is "list" or "array" or "dict",
				"Kern.Runtime.Core", "StdNativeTable", "CreateCollections", partial: true),
		};

	/// <summary>
	/// Сгенерировать таблицу для членов каталога, прошедших <paramref name="filter"/>.
	/// </summary>
	/// <param name="catalog">Каталог нативов, собранный на этапе сборки.</param>
	/// <param name="filter">Какие члены включать; <c>null</c> — все негенерические.</param>
	/// <param name="namespaceName">Пространство имён сгенерированного класса.</param>
	/// <param name="className">Имя сгенерированного статического класса.</param>
	/// <param name="methodName">Имя фабричного метода; у partial-таблиц — своё на каждый файл.</param>
	/// <param name="partial">Объявить класс <c>partial</c> (несколько файлов одной таблицы).</param>
	/// <param name="nativeAot">Для NativeAOT закрывать обёртки VM так же, как NativeResolver.</param>
	/// <param name="emitEmpty">Сгенерировать исходник, даже если список привязок пуст.</param>
	public static NativeTableGenerationResult Generate(
		NativeCatalog catalog,
		Func<NativeFunctionDescriptor, bool>? filter = null,
		string namespaceName = "Kern.Binding.Resolution",
		string className = "GeneratedNativeTable",
		string methodName = "Create",
		bool partial = false,
		bool emitEmpty = false,
		bool nativeAot = false)
	{
		ArgumentNullException.ThrowIfNull(catalog);
		ArgumentException.ThrowIfNullOrEmpty(namespaceName);
		ArgumentException.ThrowIfNullOrEmpty(className);
		ArgumentException.ThrowIfNullOrEmpty(methodName);

		var diagnostics = new List<string>();
		var entries = new List<(string Key, NativeFunctionDescriptor Descriptor)>();
		var seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (NativeFunctionDescriptor descriptor in catalog.Functions)
		{
			if (!descriptor.IsBound || (filter is not null && !filter(descriptor)))
				continue;
			if (!seen.Add(descriptor.NativeKey))
			{
				diagnostics.Add($"натив '{NativeKey.Describe(descriptor.NativeKey)}': ключ встречается дважды");
				continue;
			}

			if (TryDescribeUnsupported(descriptor, out string? reason, nativeAot))
			{
				diagnostics.Add($"натив '{NativeKey.Describe(descriptor.NativeKey)}' не поддержан статической таблицей: {reason}");
				continue;
			}

			if (descriptor.NativeKey.StartsWith("dotnet:", StringComparison.Ordinal))
			{
				diagnostics.Add($"натив '{NativeKey.Describe(descriptor.NativeKey)}': use dotnet недоступен в wasm-профиле");
				continue;
			}

			entries.Add((descriptor.NativeKey, descriptor));
		}

		if (entries.Count == 0 && !emitEmpty)
			return new NativeTableGenerationResult(string.Empty, [], diagnostics);

		entries.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));
		var source = new StringBuilder();
		source.Append("// <auto-generated />\n");
		source.Append("// Сгенерировано Kern.Binding.Generation.StaticNativeTableGenerator; не редактировать вручную.\n");
		source.Append("using Kern.Binding.Resolution;\n");
		source.Append("using Kern.Binding.Marshalling;\n");
		source.Append("using Kern.Vm.Native;\n");
		source.Append("using Kern.Vm.Values;\n\n");
		source.Append("namespace ").Append(namespaceName).Append(";\n\n");
		source.Append("/// <summary>Статическая таблица нативов без reflection (W2).</summary>\n");
		source.Append("public static ").Append(partial ? "partial " : "").Append("class ").Append(className).Append('\n');
		source.Append("{\n");
		source.Append("\t/// <summary>Создать таблицу.</summary>\n");
		source.Append("\tpublic static NativeTable ").Append(methodName).Append("()\n");
		source.Append("\t{\n");
		source.Append("\t\tvar table = new NativeTable();\n");
		foreach ((string key, NativeFunctionDescriptor descriptor) in entries)
			AppendEntry(source, key, descriptor, nativeAot);
		source.Append("\t\treturn table;\n");
		source.Append("\t}\n");
		source.Append("}\n");

		return new NativeTableGenerationResult(
			source.ToString(),
			[.. entries.Select(entry => entry.Key)],
			diagnostics);
	}

	/// <summary>Почему член нельзя вызвать из статической таблицы (W2b).</summary>
	internal static bool TryDescribeUnsupported(NativeFunctionDescriptor descriptor, out string? reason, bool nativeAot = false)
	{
		reason = null;
		MethodInfo? method = descriptor.Method;
		ConstructorInfo? constructor = descriptor.Constructor;
		if (method is null && constructor is null)
		{
			reason = "нет CLR-члена";
			return true;
		}

		if (method is { IsGenericMethodDefinition: true })
		{
			// Параметры типа владельца (list<T>, set<T>) не требуют CLR-инстанцирования:
			// такие члены принимают KValue/KNativeBox, а аргументы типа уже стёрты в ключе.
			// Generic-метод закрывается object'ом, только если T не входит в CLR-подпись
			// (например, random.choice<T> возвращает KValue).
			if (RequiresInstantiation(method) && !(nativeAot && CanEraseWrappers(method)))
			{
				reason = "generic-натив: нужно фиксированное инстанцирование";
				return true;
			}
		}

		Type? declaring = method?.DeclaringType ?? constructor!.DeclaringType;
		if (declaring is null || declaring.ContainsGenericParameters ||
			descriptor.SelfClrType is { ContainsGenericParameters: true })
		{
			reason = "открытый generic-тип";
			return true;
		}

		ParameterInfo[] parameters = constructor?.GetParameters() ?? method!.GetParameters();
		foreach (ParameterInfo parameter in parameters)
		{
			if (parameter.ParameterType.IsByRef)
			{
				reason = "параметр ref/out";
				return true;
			}

			if (typeof(Delegate).IsAssignableFrom(parameter.ParameterType))
			{
				reason = "параметр-делегат";
				return true;
			}

			if (parameter.ParameterType.IsPointer)
			{
				reason = "параметр-указатель";
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// Нужно ли настоящее инстанцирование generic-метода: true, если параметр типа
	/// встречается в CLR-подписи (параметр/результат). Иначе метод можно закрыть
	/// <c>object</c>'ом — тело таких нативов работает через <c>KValue</c>.
	/// </summary>
	public static bool RequiresInstantiation(MethodInfo method)
	{
		if (ContainsGenericParameter(method.ReturnType))
			return true;
		foreach (ParameterInfo parameter in method.GetParameters())
			if (ContainsGenericParameter(parameter.ParameterType))
				return true;
		return false;
	}

	// Как и NativeResolver, передаём настоящие типы через KernTypeArgs.
	// У обёрток замыканий, задач и списков внутри остаётся исходное значение VM.
	private static bool CanEraseWrappers(MethodInfo method) =>
		method.ReturnType == typeof(KValue) &&
		method.GetGenericArguments().All(t => t.GenericParameterAttributes == GenericParameterAttributes.None &&
			t.GetGenericParameterConstraints().Length == 0) &&
		method.GetParameters().All(p => !p.ParameterType.ContainsGenericParameters ||
			p.ParameterType.IsGenericParameter || IsWrapper(p.ParameterType));

	private static bool IsWrapper(Type type)
	{
		if (!type.IsGenericType) return false;
		Type definition = type.GetGenericTypeDefinition();
		return definition == typeof(KFunc<>) || definition == typeof(KFunc<,>) || definition == typeof(KFunc<,,>) ||
			definition == typeof(KAction<>) || definition == typeof(KAction<,>) ||
			definition == typeof(KList<>) || definition == typeof(KTask<>);
	}

	private static bool ContainsGenericParameter(Type type)
	{
		if (type.IsGenericParameter)
			return true;
		if (type.IsArray || type.IsByRef || type.IsPointer)
			return ContainsGenericParameter(type.GetElementType()!);
		return type.IsGenericType &&
			type.GetGenericArguments().Any(ContainsGenericParameter);
	}

	private static void AppendEntry(
		StringBuilder source,
		string key,
		NativeFunctionDescriptor descriptor,
		bool nativeAot)
	{
		MethodInfo? method = descriptor.Method;
		if (method is { IsGenericMethodDefinition: true })
		{
			method = method.MakeGenericMethod(
				[.. method.GetGenericArguments().Select(_ => typeof(object))]);
		}
		ConstructorInfo? constructor = descriptor.Constructor;
		Type returnType = constructor?.DeclaringType ?? method!.ReturnType;
		Type? receiverType = method is { IsStatic: false }
			? descriptor.SelfClrType ?? method.DeclaringType
			: null;
		ParameterInfo[] parameters = constructor?.GetParameters() ?? method!.GetParameters();

		source.Append("\t\ttable.Add(").Append(Literal(key)).Append(", ")
			.Append(descriptor.SignatureParameterCount).Append(", static (interpreter, arguments, typeArguments) =>\n");

		var instance = receiverType is not null;
		// У экземплярного члена arguments[0] — получатель, у остальных — первый параметр.
		var argumentIndex = instance ? 1 : 0;
		var callArguments = new List<string>(parameters.Length);
		foreach (ParameterInfo parameter in parameters)
		{
			if (parameter.GetCustomAttribute<KernTypeArgsAttribute>() is not null)
			{
				callArguments.Add("typeArguments");
				continue;
			}

			if (parameter.ParameterType == typeof(Interpreter))
			{
				callArguments.Add("interpreter");
				continue;
			}

			string argument = "arguments[" + argumentIndex++.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]";
			Type type = parameter.ParameterType;
			callArguments.Add(nativeAot && IsWrapper(type) || type.IsGenericType && type.GetGenericTypeDefinition() == typeof(KFunc<,>)
				? $"new {TypeName(type)}({argument})"
				: $"KMarshal.To<{TypeName(type)}>({argument})");
		}

		string target = instance
			? "KMarshal.To<" + TypeName(receiverType!) + ">(arguments[0])"
			: TypeName(method?.DeclaringType ?? constructor!.DeclaringType!);

		string call;
		if (descriptor.Kind == NativeMemberKind.Constructor && constructor is not null)
		{
			call = "new " + TypeName(constructor.DeclaringType!) + "(" +
				string.Join(", ", callArguments) + ")";
		}
		else if (IsSpecialName(method!))
		{
			// use dotnet-свойство: get_X()/set_X() компилируются в доступ к свойству.
			call = descriptor.Kind == NativeMemberKind.PropertySet
				? target + "." + PropertyName(method!) + " = " + callArguments[0]
				: target + "." + PropertyName(method!);
		}
		else
		{
			// Закрытый generic-метод вызывается с явными аргументами типа:
			// вывести их из KValue-параметров нельзя (`random.choice<object>`).
			string name = method!.Name;
			if (method.IsGenericMethod)
			{
				name += "<" + string.Join(", ", method.GetGenericArguments().Select(TypeName)) + ">";
			}

			call = target + "." + name + "(" + string.Join(", ", callArguments) + ")";
		}

		if (returnType == typeof(void) || descriptor.Kind == NativeMemberKind.PropertySet)
			source.Append("\t\t\t{ ").Append(call).Append("; return KValue.Void; });\n");
		else
			source.Append("\t\t\t").Append(ConvertReturn(call, returnType)).Append(");\n");
	}

	private static string ConvertReturn(string call, Type returnType)
	{
		if (returnType == typeof(KValue))
			return call;
		if (returnType == typeof(KTask))
			return "KMarshal.FromKTask(" + call + ")";
		if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(KResult<,>))
		{
			Type[] arguments = returnType.GetGenericArguments();
			string? success = NativeResultTypeName(arguments[0]);
			string? error = NativeResultTypeName(arguments[1]);
			string metadata = success is null && error is null
				? "" : ", " + (success is null ? "null" : Literal(success)) +
					", " + (error is null ? "null" : Literal(error));
			string marshal = metadata.Length == 0 ? "FromKResult" : "FromNamedKResult";
			return "KMarshal." + marshal + "<" + TypeName(arguments[0]) + ", " + TypeName(arguments[1]) +
				">(" + call + ", interpreter" + metadata + ")";
		}

		if (returnType == typeof(Task))
			return "KMarshal.FromTask(" + call + ", interpreter.Scheduler)";
		if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
			return "KMarshal.FromTask<" + TypeName(returnType.GetGenericArguments()[0]) + ">(" + call + ")";
		return "KMarshal.From<" + TypeName(returnType) + ">(" + call + ")";
	}

	private static string PropertyName(MethodInfo method) =>
		method.Name.StartsWith("get_", StringComparison.Ordinal) ||
		method.Name.StartsWith("set_", StringComparison.Ordinal)
			? method.Name[4..]
			: method.Name;

	private static bool IsSpecialName(MethodInfo method) =>
		method.IsSpecialName &&
		(method.Name.StartsWith("get_", StringComparison.Ordinal) ||
		 method.Name.StartsWith("set_", StringComparison.Ordinal));

	// Маршаллинг WASM не использует CLR-рефлексию во время выполнения.
	private static string? NativeResultTypeName(Type type) =>
		TypeMapping.NativeAttribute(type) is { GenericArity: 0 } attribute ? attribute.Name : null;

	private static string Literal(string text) =>
		"\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

	/// <summary>C#-имя CLR-типа для сгенерированного кода.</summary>
	internal static string TypeName(Type type)
	{
		if (type == typeof(void))
			return "void";
		if (type == typeof(bool))
			return "bool";
		if (type == typeof(char))
			return "char";
		if (type == typeof(sbyte))
			return "sbyte";
		if (type == typeof(short))
			return "short";
		if (type == typeof(int))
			return "int";
		if (type == typeof(long))
			return "long";
		if (type == typeof(byte))
			return "byte";
		if (type == typeof(ushort))
			return "ushort";
		if (type == typeof(uint))
			return "uint";
		if (type == typeof(ulong))
			return "ulong";
		if (type == typeof(float))
			return "float";
		if (type == typeof(double))
			return "double";
		if (type == typeof(string))
			return "string";
		if (type == typeof(object))
			return "object";
		if (type == typeof(decimal))
			return "decimal";

		Type? nullable = Nullable.GetUnderlyingType(type);
		if (nullable is not null)
			return TypeName(nullable) + "?";
		if (type.IsArray)
			return TypeName(type.GetElementType()!) + "[]";
		if (type.IsGenericType)
		{
			string definition = type.GetGenericTypeDefinition().FullName!;
			int tick = definition.IndexOf('`');
			if (tick >= 0)
				definition = definition[..tick];
			return "global::" + definition.Replace('+', '.') + "<" +
				string.Join(", ", type.GetGenericArguments().Select(TypeName)) + ">";
		}

		return "global::" + (type.FullName ?? type.Name).Replace('+', '.');
	}
}
