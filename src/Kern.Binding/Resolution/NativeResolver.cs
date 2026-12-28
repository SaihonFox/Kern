using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kern.Binding.Attributes;
using Kern.Binding.Catalog;
using Kern.Binding.Marshalling;
using Kern.Binding.Values;
using Kern.Bytecode;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Native;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Binding.Resolution;

/// <summary>
/// Резолвер нативных привязок: <c>NativeKey</c> → скомпилированный делегат.
/// Делегаты строятся через <see cref="Expression"/> (spec §12.9), без
/// <see cref="MethodBase.Invoke(object, object[])"/> на каждом вызове.
/// </summary>
public sealed partial class NativeResolver : INativeResolver
{
	private static readonly MethodInfo ToMethod = typeof(KMarshal)
		.GetMethods(BindingFlags.Public | BindingFlags.Static)
		.Single(method => method.Name == nameof(KMarshal.To) && method.IsGenericMethodDefinition);

	private static readonly MethodInfo FromMethod = typeof(KMarshal)
		.GetMethods(BindingFlags.Public | BindingFlags.Static)
		.Single(method => method.Name == nameof(KMarshal.From) && method.IsGenericMethodDefinition);

	private static readonly MethodInfo FromTaskMethod = typeof(KMarshal)
		.GetMethods(BindingFlags.Public | BindingFlags.Static)
		.Single(method => method.Name == nameof(KMarshal.FromTask) && method.IsGenericMethodDefinition);

	private static readonly MethodInfo FromPlainTaskMethod = typeof(KMarshal)
		.GetMethod(nameof(KMarshal.FromTask), [typeof(Task)])!;

	private static readonly MethodInfo FromHandleMethod = typeof(KMarshal)
		.GetMethod(nameof(KMarshal.FromHandle), [typeof(object)])!;

	private static readonly MethodInfo FromKTaskMethod = typeof(KMarshal)
		.GetMethod(nameof(KMarshal.FromKTask))!;

	private static readonly MethodInfo FromKResultMethod = typeof(KMarshal)
		.GetMethods(BindingFlags.Public | BindingFlags.Static)
		.Single(method => method.Name == nameof(KMarshal.FromKResult));

	private static readonly MethodInfo WrapDelegateMethod = typeof(NativeResolver)
		.GetMethod(nameof(WrapDelegate), BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly MethodInfo ToNonGenericMethod = typeof(KMarshal)
		.GetMethod(nameof(KMarshal.To), [typeof(KValue), typeof(Type)])!;

	private static readonly MethodInfo FromReturnMethod = typeof(KMarshal)
		.GetMethod(nameof(KMarshal.FromReturn), [typeof(object)])!;

	private readonly Dictionary<string, NativeFunctionDescriptor> _descriptors = new(StringComparer.Ordinal);
	private readonly Dictionary<string, NativeBinding> _cache = new(StringComparer.Ordinal);
	private readonly Lock _gate = new();
	private readonly List<string> _diagnostics = [];
	private readonly bool _interpretOnly;

	public NativeResolver(NativeCatalog catalog)
	{
		ArgumentNullException.ThrowIfNull(catalog);
		foreach (NativeFunctionDescriptor descriptor in catalog.Functions)
		{
			if (descriptor.Method is null && descriptor.Constructor is null && descriptor.Field is null)
				continue;
			// Generic-метод закрывается в Build (реальные аргументы приходят через
			// `[KernTypeArgs]`), поэтому здесь он допустим.

			if (!_descriptors.TryAdd(descriptor.NativeKey, descriptor))
				_diagnostics.Add($"native '{Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey)}': ключ встречается несколько раз");
		}
	}

	/// <summary>
	/// Принудительно интерпретируемые делегаты (как в NativeAOT, где нет
	/// динамической генерации кода). Нужен тестам: обычный хост компилирует
	/// expression-деревья в IL.
	/// </summary>
	public NativeResolver(NativeCatalog catalog, bool interpretOnly)
		: this(catalog) => _interpretOnly = interpretOnly;

	public IReadOnlyList<string> Diagnostics => _diagnostics;

	/// <summary>Сколько привязок зарегистрировано (для диагностики/тестов).</summary>
	public int Count => _descriptors.Count;

	public bool TryResolve(string key, out NativeBinding binding)
	{
		ArgumentException.ThrowIfNullOrEmpty(key);
		lock (_gate)
		{
			if (_cache.TryGetValue(key, out NativeBinding? cached))
			{
				binding = cached;
				return true;
			}

			if (!_descriptors.TryGetValue(key, out NativeFunctionDescriptor? descriptor))
			{
				if (!TryBuildDotnet(key, out descriptor))
				{
					binding = null!;
					return false;
				}
			}

			NativeBinding built = Build(descriptor);
			if (descriptor.Capabilities.Count != 0)
				built = new NativeBinding
				{
					Invoke = built.Invoke,
					ParameterCount = built.ParameterCount,
					Requirements = RequirementsOf(descriptor),
				};
			_cache[key] = built;
			binding = built;
			return true;
		}
	}

	/// <summary>
	/// Резервный путь для <c>use dotnet...</c>: в <c>.kbc</c> хранится только ключ
	/// <c>dotnet:&lt;тип&gt;|имя|…</c>, поэтому тип и метод находятся рефлексией при первом вызове.
	/// </summary>
	private static bool TryBuildDotnet(string key, out NativeFunctionDescriptor descriptor)
	{
		descriptor = null!;
		if (!key.StartsWith("dotnet:", StringComparison.Ordinal))
			return false;
		string[] parts = key.Split('|');
		if (parts.Length != 5)
			return false;
		string typeName = parts[0]["dotnet:".Length..];
		string name = parts[1];
		NativeMemberKind kind = parts[2] switch
		{
			"g" => NativeMemberKind.PropertyGet,
			"s" => NativeMemberKind.PropertySet,
			"c" => NativeMemberKind.Constructor,
			_ => NativeMemberKind.Method,
		};
		int expected = parts[4].Length == 0 ? 0 : parts[4].Split(',').Length;

		Type? type = DotnetCatalog.FindType(typeName);
		if (type is null)
			return false;
		string ownerName = DotnetCatalog.SimpleTypeName(type);
		IReadOnlyList<string>? typeParameters = type.IsGenericTypeDefinition
			? [.. type.GetGenericArguments().Select(argument => argument.Name)]
			: null;

		if (kind == NativeMemberKind.Constructor)
		{
			foreach (ConstructorInfo constructor in type.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
			{
				if (constructor.GetParameters().Length != expected)
					continue;
				if (!DotnetCatalog.TryBuildConstructor(constructor, type, ownerName, typeParameters,
					out NativeFunctionDescriptor? candidate))
					continue;
				if (candidate!.NativeKey != key)
					continue;
				descriptor = candidate;
				return true;
			}
			return false;
		}

		if (kind == NativeMemberKind.PropertyGet)
		{
			foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
			{
				if (!DotnetCatalog.TryBuildField(field, type, ownerName, typeParameters,
					out NativeFunctionDescriptor? candidate))
					continue;
				if (candidate!.NativeKey != key || candidate.Name != name)
					continue;
				descriptor = candidate;
				return true;
			}
		}

		foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance))
		{
			if (method.DeclaringType == typeof(object))
				continue;
			if (kind == NativeMemberKind.PropertyGet && !method.Name.StartsWith("get_", StringComparison.Ordinal))
				continue;
			if (kind == NativeMemberKind.PropertySet && !method.Name.StartsWith("set_", StringComparison.Ordinal))
				continue;
			if (kind == NativeMemberKind.Method && method.IsSpecialName)
				continue;
			int parameterCount = method.GetParameters().Length;
			if (parameterCount != expected && !(method.IsStatic == false && parameterCount + 1 == expected))
				continue;

			NativeFunctionDescriptor? candidate;
			bool built = method.IsStatic
				? DotnetCatalog.TryBuild(method, type, ownerName, typeParameters, kind, out candidate)
				: DotnetCatalog.TryBuildInstance(method, type, ownerName, typeParameters, kind, out candidate);
			if (!built)
				continue;
			if (candidate!.Name != name && !method.Name.Equals(name, StringComparison.Ordinal))
				continue;
			if (candidate.NativeKey != key)
				continue;
			descriptor = candidate;
			return true;
		}
		return false;
	}

	private static AttributeUse[] RequirementsOf(NativeFunctionDescriptor descriptor)
	{
		var paths = descriptor.Method?.GetCustomAttributes<KernCapabilityAttribute>(inherit: false)
			.Where(a => a.PathArgument >= 0).ToArray() ?? [];
		return [.. descriptor.Capabilities.Select(name => new AttributeUse("kern.capability",
			[KConst.Str(name), .. paths.Where(a => a.Name == name).Select(a => KConst.I64(a.PathArgument))]))];
	}

	private NativeBinding Build(NativeFunctionDescriptor descriptor)
	{
		if (descriptor.Field is not null)
			return BuildReflection(descriptor);
		Type? declaring = descriptor.Method?.DeclaringType ?? descriptor.Constructor?.DeclaringType;
		bool openGeneric = declaring?.IsGenericTypeDefinition == true;
		// Generic-метод, импортированный из BCL, закрывается реальными аргументами
		// вызова, поэтому заранее скомпилировать делегат нельзя — только рефлексионный
		// путь (spec §12.10). Нативные обёртки Kern закрывают свой generic `object`-ом.
		bool importedGenericMethod = descriptor.Method is { IsGenericMethodDefinition: true } &&
			descriptor.MethodGenericParameters.Count > 0;
		if (!RuntimeFeature.IsDynamicCodeSupported || _interpretOnly)
			return BuildInterpreted(descriptor);
		if (openGeneric || importedGenericMethod || NeedsReflection(descriptor))
			return BuildReflection(descriptor);

		ConstructorInfo? constructor = descriptor.Constructor;
		MethodInfo? method = descriptor.Method;
		if (constructor is null && method is null)
			throw new InvalidOperationException(
				$"native '{Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey)}' не имеет CLR-метода");

		if (method is { IsGenericMethodDefinition: true })
		{
			// Реальные аргументы типа приходят через `[KernTypeArgs]`; закрытие `object`
			// нужно только чтобы построить вызываемый delegate (сам T в теле не используется).
			method = method.MakeGenericMethod([.. method.GetGenericArguments().Select(_ => typeof(object))]);
		}

		ParameterInfo[] parameters = constructor is not null ? constructor.GetParameters() : method!.GetParameters();
		Type? selfType = constructor is null && !method!.IsStatic
			? descriptor.SelfClrType ?? method.DeclaringType
			: null;

		ParameterExpression interpreter = Expression.Parameter(typeof(Interpreter), "interpreter");
		ParameterExpression arguments = Expression.Parameter(typeof(KValue[]), "arguments");
		ParameterExpression typeArguments = Expression.Parameter(typeof(KType[]), "typeArguments");

		Expression? receiver = null;
		var argumentIndex = 0;
		if (selfType is not null)
		{
			receiver = Expression.Call(
				ToMethod.MakeGenericMethod(selfType),
				Expression.ArrayIndex(arguments, Expression.Constant(0)));
			argumentIndex = 1;
		}

		var callArguments = new List<Expression>(parameters.Length);
		foreach (ParameterInfo parameter in parameters)
		{
			if (parameter.ParameterType == typeof(Interpreter))
			{
				callArguments.Add(interpreter);
				continue;
			}

			if (parameter.GetCustomAttribute<KernTypeArgsAttribute>() is not null)
			{
				callArguments.Add(typeArguments);
				continue;
			}

			Expression raw = Expression.ArrayIndex(arguments, Expression.Constant(argumentIndex++));
			callArguments.Add(Expression.Call(ToMethod.MakeGenericMethod(parameter.ParameterType), raw));
		}

		if (argumentIndex != descriptor.SignatureParameterCount)
			throw new InvalidOperationException(
				$"native '{Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey)}': ожидалось {descriptor.SignatureParameterCount} аргументов, метод принимает {argumentIndex}");

		Expression call = constructor is not null
			? Expression.New(constructor, callArguments)
			: receiver is null
				? Expression.Call(method!, callArguments)
				: Expression.Call(receiver, method!, callArguments);
		Type returnType = constructor is not null ? constructor.DeclaringType! : method!.ReturnType;
		Expression body = ConvertReturn(call, returnType, interpreter, IsDotnetHandle(descriptor, returnType));
		var compiled = Expression.Lambda<NativeInvoke>(body, interpreter, arguments, typeArguments).Compile();

		return new NativeBinding
		{
			ParameterCount = argumentIndex,
			Invoke = (currentInterpreter, values, typeArgs) =>
			{
				try
				{
					return compiled(currentInterpreter, values, typeArgs);
				}
				catch (KernPanic)
				{
					throw;
				}
				catch (Exception exception)
				{
					throw new KernPanic(
						$"нативный вызов '{Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey)}' завершился ошибкой: {exception.Message}",
						exception);
				}
			},
		};
	}

	/// <summary>
	/// Нужен ли рефлексионный путь вместо скомпилированного делегата: <c>ref</c>/<c>out</c>
	/// параметры, делегаты CLR и открытые generic-типы (их нельзя закрыть до вызова).
	/// </summary>
	private static bool NeedsReflection(NativeFunctionDescriptor descriptor)
	{
		// `ValueTask`/`ValueTask<T>` не выражаются деревом выражений: их результат
		// маршаллится через `KMarshal.FromReturn(value, type)` в рефлексионном пути.
		Type? returnType = descriptor.Method?.ReturnType;
		if (returnType == typeof(ValueTask) ||
			returnType is { IsGenericType: true } &&
			returnType.GetGenericTypeDefinition() == typeof(ValueTask<>))
			return true;

		ParameterInfo[] parameters = descriptor.Constructor?.GetParameters() ?? descriptor.Method?.GetParameters() ?? [];
		foreach (ParameterInfo parameter in parameters)
		{
			if (parameter.ParameterType.IsByRef)
				return true;
			if (typeof(Delegate).IsAssignableFrom(parameter.ParameterType))
				return true;
		}

		return false;
	}

	/// <summary>
	/// Делегат для окружений без динамической генерации кода (NativeAOT): то же
	/// expression-дерево, но без <c>MakeGenericMethod</c> — конверсии идут через
	/// необобщённый <see cref="KMarshal.To(KValue, Type)"/> и <see cref="KMarshal.FromReturn(object)"/>,
	/// а дерево компилируется интерпретатором. Члены, которым нужны ref/out, делегаты,
	/// открытые generic-типы, async-результаты или <c>use dotnet</c>, остаются на
	/// рефлексионном пути.
	/// </summary>
	private NativeBinding BuildInterpreted(NativeFunctionDescriptor descriptor)
	{
		MethodInfo? method = descriptor.Method;
		if (descriptor.Constructor is not null || descriptor.Field is not null || method is null ||
			method.IsGenericMethodDefinition ||
			method.DeclaringType?.IsGenericTypeDefinition == true ||
			NeedsReflection(descriptor) ||
			!InterpretedReturnSupported(descriptor, method.ReturnType))
			return BuildReflection(descriptor);

		Type? selfType = method.IsStatic ? null : descriptor.SelfClrType ?? method.DeclaringType;
		ParameterExpression interpreter = Expression.Parameter(typeof(Interpreter), "interpreter");
		ParameterExpression arguments = Expression.Parameter(typeof(KValue[]), "arguments");
		ParameterExpression typeArguments = Expression.Parameter(typeof(KType[]), "typeArguments");

		var argumentIndex = 0;
		Expression? receiver = null;
		if (selfType is not null)
		{
			receiver = Expression.Convert(
				Expression.Call(
					ToNonGenericMethod,
					Expression.ArrayIndex(arguments, Expression.Constant(0)),
					Expression.Constant(selfType)),
				selfType);
			argumentIndex = 1;
		}

		var callArguments = new List<Expression>();
		foreach (ParameterInfo parameter in method.GetParameters())
		{
			if (parameter.ParameterType == typeof(Interpreter))
			{
				callArguments.Add(interpreter);
				continue;
			}

			if (parameter.GetCustomAttribute<KernTypeArgsAttribute>() is not null)
			{
				callArguments.Add(typeArguments);
				continue;
			}

			callArguments.Add(Expression.Convert(
				Expression.Call(
					ToNonGenericMethod,
					Expression.ArrayIndex(arguments, Expression.Constant(argumentIndex++)),
					Expression.Constant(parameter.ParameterType)),
				parameter.ParameterType));
		}

		if (argumentIndex != descriptor.SignatureParameterCount)
			throw new InvalidOperationException(
				$"native '{Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey)}': ожидалось {descriptor.SignatureParameterCount} аргументов, метод принимает {argumentIndex}");

		Expression call = receiver is null
			? Expression.Call(method, callArguments)
			: Expression.Call(receiver, method, callArguments);
		Expression body = method.ReturnType == typeof(void)
			? Expression.Block(call, Expression.Constant(KValue.Void))
			: Expression.Call(FromReturnMethod, Expression.Convert(call, typeof(object)));
		var compiled = Expression.Lambda<NativeInvoke>(body, interpreter, arguments, typeArguments)
			.Compile(preferInterpretation: true);

		return new NativeBinding
		{
			ParameterCount = argumentIndex,
			Invoke = (currentInterpreter, values, typeArgs) =>
			{
				try
				{
					return compiled(currentInterpreter, values, typeArgs);
				}
				catch (KernPanic)
				{
					throw;
				}
				catch (Exception exception)
				{
					throw new KernPanic(
						$"нативный вызов '{Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey)}' завершился ошибкой: {exception.Message}",
						exception);
				}
			},
		};
	}

	/// <summary>Результат, который интерпретируемый делегат конвертирует без generic-вызовов.</summary>
	private static bool InterpretedReturnSupported(NativeFunctionDescriptor descriptor, Type returnType) =>
		!typeof(Delegate).IsAssignableFrom(returnType) &&
		returnType != typeof(KTask) &&
		!typeof(Task).IsAssignableFrom(returnType) &&
		returnType != typeof(ValueTask) &&
		!(returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(ValueTask<>)) &&
		!(returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(KResult<,>)) &&
		!IsDotnetHandle(descriptor, returnType);

	/// <summary>Результат — объект импортированного <c>use dotnet</c>-типа (нативный handle).</summary>
	private static bool IsDotnetHandle(NativeFunctionDescriptor descriptor, Type returnType) =>
		!typeof(Delegate).IsAssignableFrom(returnType) &&
		!typeof(Task).IsAssignableFrom(returnType) &&
		returnType != typeof(KTask) &&
		returnType != typeof(ValueTask) &&
		!(returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(ValueTask<>)) &&
		!(returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(KResult<,>)) &&
		descriptor.NativeKey.StartsWith("dotnet:", StringComparison.Ordinal) &&
		DotnetCatalog.IsImportedClr(returnType);

	/// <summary>
	/// Аргументы открытого generic-типа-владельца: первые reified-типы вызова либо
	/// фактические аргументы получателя (<c>List&lt;i32&gt;.ConvertAll</c>).
	/// </summary>
	private static Type[] OwnerGenericArguments(
		NativeFunctionDescriptor descriptor,
		KType[] typeArguments,
		KValue[] arguments,
		bool instance,
		int arity)
	{
		if (arity == 0)
			return [];

		if (typeArguments.Length >= arity)
			return MapClrArguments(descriptor, typeArguments, 0, arity);

		if (instance && arguments.Length > 0)
		{
			object? receiver = arguments[0].Ref is KNativeBox box ? box.Value : arguments[0].Ref;
			Type? actual = receiver?.GetType();
			if (actual is { IsGenericType: true } && actual.GetGenericArguments().Length == arity)
				return actual.GetGenericArguments();
		}

		throw new KernPanic(
			$"нативный вызов '{Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey)}': " +
			"не удалось определить аргументы открытого generic-типа");
	}

	/// <summary>Аргументы generic-метода: reified-типы вызова после аргументов владельца.</summary>
	private static Type[] MethodGenericArguments(
		NativeFunctionDescriptor descriptor,
		KType[] typeArguments,
		int ownerArity)
	{
		int arity = descriptor.MethodGenericParameters.Count;
		if (arity == 0)
			return [];

		if (typeArguments.Length >= ownerArity + arity)
			return MapClrArguments(descriptor, typeArguments, ownerArity, arity);

		throw new KernPanic(
			$"нативный вызов '{Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey)}': " +
			"не удалось определить аргументы generic-метода");
	}

	private static Type[] MapClrArguments(
		NativeFunctionDescriptor descriptor,
		KType[] typeArguments,
		int offset,
		int count)
	{
		var result = new Type[count];
		for (var index = 0; index < count; index++)
		{
			KType argument = typeArguments[offset + index];
			result[index] = ClrType(argument) ?? throw new KernPanic(
				$"нативный вызов '{Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey)}': " +
				$"generic-аргумент '{argument.Canonical}' не имеет CLR-представления");
		}

		return result;
	}

	/// <summary>Reified-тип VM → CLR-тип (для закрытия generic-типов <c>use dotnet</c>).</summary>
	internal static Type? ClrType(KType type) => type switch
	{
		KPrimType primitive => primitive.Prim switch
		{
			PrimKind.Bool => typeof(bool),
			PrimKind.Char => typeof(char),
			PrimKind.Str => typeof(string),
			PrimKind.I8 => typeof(sbyte),
			PrimKind.I16 => typeof(short),
			PrimKind.I32 => typeof(int),
			PrimKind.I64 => typeof(long),
			PrimKind.U8 => typeof(byte),
			PrimKind.U16 => typeof(ushort),
			PrimKind.U32 => typeof(uint),
			PrimKind.U64 => typeof(ulong),
			PrimKind.F16 => typeof(Half),
			PrimKind.F32 => typeof(float),
			PrimKind.F64 => typeof(double),
			PrimKind.Object => typeof(object),
			PrimKind.Type => typeof(KType),
			_ => null,
		},
		KClassType @class => CloseClass(@class),
		KNullableType nullable => ClrType(nullable.Inner) is { IsValueType: true } inner
			? typeof(Nullable<>).MakeGenericType(inner)
			: null,
		KBuiltinGenericType builtin => CloseBuiltin(builtin),
		_ => null,
	};

	/// <summary>
	/// Пользовательский тип Kern в роли аргумента открытого generic-типа CLR: в CLR он
	/// непрозрачный объект VM (<see cref="KObject"/>), поэтому <c>List&lt;Point&gt;</c>
	/// закрывается как <c>List&lt;KObject&gt;</c>, а значения остаются объектами Kern.
	/// </summary>
	private static Type? UserObjectType(KClassType @class) =>
		@class.Definition.Kind is TypeDefKind.Class or TypeDefKind.Unit or TypeDefKind.ImmutableUnit
			? typeof(KObject)
			: null;

	private static Type? CloseClass(KClassType type)
	{
		Type? definition = DotnetCatalog.FindImportedType(type.Definition.Name);
		if (definition is null)
			return UserObjectType(type);
		if (!definition.IsGenericTypeDefinition)
			return definition;
		return CloseGeneric(definition, type.TypeArgs);
	}

	private static Type? CloseBuiltin(KBuiltinGenericType builtin)
	{
		Type definition = builtin.Builtin switch
		{
			BuiltinGenericKind.List => typeof(KList<>),
			BuiltinGenericKind.Array => typeof(KArray<>),
			BuiltinGenericKind.Dict => typeof(KDict<,>),
			_ => null!,
		};
		return definition is null ? null : CloseGeneric(definition, builtin.TypeArgs);
	}

	private static Type? CloseGeneric(Type definition, KType[] types)
	{
		if (types.Length != definition.GetGenericArguments().Length)
			return null;
		var arguments = new Type[types.Length];
		for (var index = 0; index < arguments.Length; index++)
		{
			if (ClrType(types[index]) is not { } argument)
				return null;
			arguments[index] = argument;
		}

		return definition.MakeGenericType(arguments);
	}

	/// <summary>Метод закрытого generic-типа: тот же metadata token, что у открытого определения.</summary>
	private static MethodInfo? CloseMethod(MethodInfo open, Type closed)
	{
		foreach (MethodInfo candidate in closed.GetMethods(
			BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
		{
			if (candidate.MetadataToken == open.MetadataToken &&
				candidate.Module == open.Module &&
				candidate.Name == open.Name)
				return candidate;
		}

		return null;
	}

	private static ConstructorInfo? CloseConstructor(ConstructorInfo open, Type closed)
	{
		foreach (ConstructorInfo candidate in closed.GetConstructors(
			BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
		{
			if (candidate.MetadataToken == open.MetadataToken && candidate.Module == open.Module)
				return candidate;
		}

		return null;
	}

	private static Expression ConvertReturn(
		Expression call,
		Type returnType,
		ParameterExpression interpreter,
		bool handle = false)
	{
		if (returnType == typeof(void))
			return Expression.Block(call, Expression.Constant(KValue.Void));

		if (handle)
			return Expression.Call(FromHandleMethod, Expression.Convert(call, typeof(object)));

		if (returnType == typeof(KTask))
		{
			return Expression.Call(
				FromKTaskMethod,
				Expression.Convert(call, typeof(KTask)));
		}

		if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(KResult<,>))
		{
			// `result<T,E>` в Kern — union `Ok<T>`/`Err<E>` (spec §16): reified-типы
			// создаются в пуле интерпретатора, которому и передаётся результат.
			Type[] arguments = returnType.GetGenericArguments();
			return Expression.Call(
				FromKResultMethod.MakeGenericMethod(arguments),
				call,
				interpreter);
		}

		if (returnType == typeof(Task))
			return Expression.Call(FromPlainTaskMethod, Expression.Convert(call, typeof(Task)));

		if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
		{
			Type resultType = returnType.GetGenericArguments()[0];
			return Expression.Call(
				FromTaskMethod.MakeGenericMethod(resultType),
				Expression.Convert(call, typeof(Task<>).MakeGenericType(resultType)));
		}

		if (typeof(Delegate).IsAssignableFrom(returnType))
		{
			// Делегат CLR → вызываемое значение Kern (spec §12.10).
			return Expression.Call(
				WrapDelegateMethod,
				interpreter,
				Expression.Convert(call, typeof(Delegate)));
		}

		return Expression.Call(FromMethod.MakeGenericMethod(returnType), call);
	}
}
