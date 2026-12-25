using System.Reflection;
using System.Runtime.CompilerServices;
using Kern.Binding.Attributes;
using Kern.Binding.Catalog;
using Kern.Binding.Marshalling;
using Kern.Binding.Values;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Native;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Binding.Resolution;

/// <summary>Пути вызова нативных членов: рефлексионный и его маршаллинг.</summary>
public sealed partial class NativeResolver
{
	/// <summary>
	/// Рефлексионный вызов: <c>ref</c>/<c>out</c> с записью обратно в ячейку, делегаты CLR
	/// как обёртки Kern-функций и закрытие открытых generic-типов аргументами вызова.
	/// Используется, когда скомпилированный делегат невозможен или невыгоден (spec §12.10).
	/// </summary>
	private static NativeBinding BuildReflection(NativeFunctionDescriptor descriptor)
	{
		if (descriptor.Field is { } field)
			return BuildField(descriptor, field);

		ConstructorInfo? constructor = descriptor.Constructor;
		MethodInfo? method = descriptor.Method;
		if (constructor is null && method is null)
			throw new KernPanic(
				$"native '{Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey)}': нет CLR-члена");
		Type? declaring = method?.DeclaringType ?? constructor!.DeclaringType;
		bool openGeneric = declaring?.IsGenericTypeDefinition == true;
		bool instance = constructor is null && !method!.IsStatic;
		Type? selfType = instance ? descriptor.SelfClrType ?? declaring : null;
		string description = Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey);
		int ownerArity = descriptor.GenericParameters.Count - descriptor.MethodGenericParameters.Count;

		return new NativeBinding
		{
			ParameterCount = descriptor.SignatureParameterCount,
			Invoke = (interpreter, arguments, typeArguments) =>
			{
				try
				{
					MethodInfo? callMethod = method;
					ConstructorInfo? callConstructor = constructor;
					Type? receiverType = selfType;
					if (openGeneric)
					{
						Type[] genericArguments = OwnerGenericArguments(
							descriptor, typeArguments, arguments, instance, ownerArity);
						Type closed = declaring!.MakeGenericType(genericArguments);
						receiverType = instance ? closed : null;
						callMethod = method is null ? null : CloseMethod(method, closed);
						callConstructor = constructor is null ? null : CloseConstructor(constructor, closed);
						if ((method is not null && callMethod is null) ||
							(constructor is not null && callConstructor is null))
						{
							throw new KernPanic(
								$"нативный вызов '{description}': не удалось закрыть generic-тип '{closed}'");
						}
					}

					if (callMethod is { IsGenericMethodDefinition: true })
					{
						if (descriptor.MethodGenericParameters.Count > 0)
						{
							if (!RuntimeFeature.IsDynamicCodeSupported)
							{
								throw new KernPanic(
									$"нативный вызов '{description}': generic-метод не поддерживается в NativeAOT");
							}

							callMethod = callMethod.MakeGenericMethod(
								MethodGenericArguments(descriptor, typeArguments, ownerArity));
						}
						else
						{
							// Нативная обёртка Kern: реальные аргументы не нужны, тело
							// работает с `KValue`/`KList<T>`; закрываем как раньше `object`.
							callMethod = callMethod.MakeGenericMethod(
								[.. callMethod.GetGenericArguments().Select(_ => typeof(object))]);
						}
					}

					var argumentIndex = 0;
					object? target = null;
					if (instance)
						target = KMarshal.To(arguments[argumentIndex++], receiverType!);

					ParameterInfo[] parameters = callConstructor?.GetParameters() ?? callMethod!.GetParameters();
					var callArguments = new object?[parameters.Length];
					var byRefTargets = new List<(int Index, IValueCell Cell, Type Element)>();
					for (var index = 0; index < parameters.Length; index++)
					{
						ParameterInfo parameter = parameters[index];
						if (parameter.ParameterType == typeof(Kern.Vm.Execution.Interpreter))
						{
							callArguments[index] = interpreter;
							continue;
						}

						if (parameter.GetCustomAttribute<KernTypeArgsAttribute>() is not null)
						{
							callArguments[index] = typeArguments;
							continue;
						}

						Type parameterType = parameter.ParameterType;
						if (parameterType.IsByRef)
						{
							Type element = parameterType.GetElementType()!;
							KValue cellValue = arguments[argumentIndex++];
							if (cellValue.Ref is not IValueCell cell)
							{
								throw new KernPanic(
									$"нативный вызов '{description}': параметр '{parameter.Name}' объявлен как ref/out — передайте '*переменная' или '*поле'");
							}

							callArguments[index] = InitialCellValue(cell.Get(), element);
							byRefTargets.Add((index, cell, element));
							continue;
						}

						callArguments[index] = ConvertArgument(
							arguments[argumentIndex++], parameterType, interpreter, description);
					}

					object? result = callConstructor is not null
						? callConstructor.Invoke(callArguments)
						: callMethod!.Invoke(target, callArguments);
					foreach (var (index, cell, element) in byRefTargets)
						cell.Set(callArguments[index] is null
							? DefaultValue(element)
							: KMarshal.FromObject(callArguments[index]));

					Type returnType = callConstructor?.DeclaringType ?? callMethod!.ReturnType;
					return MarshalReturn(descriptor, interpreter, result, returnType);
				}
				catch (KernPanic)
				{
					throw;
				}
				catch (TargetInvocationException exception) when (exception.InnerException is not null)
				{
					throw new KernPanic(
						$"нативный вызов '{description}' завершился ошибкой: {exception.InnerException.Message}",
						exception.InnerException);
				}
				catch (Exception exception)
				{
					throw new KernPanic(
						$"нативный вызов '{description}' завершился ошибкой: {exception.Message}",
						exception);
				}
			},
		};
	}

	/// <summary>
	/// Чтение статического поля/константы CLR: значение получается рефлексией и
	/// маршаллится тем же путём, что возврат нативного метода.
	/// </summary>
	private static NativeBinding BuildField(NativeFunctionDescriptor descriptor, FieldInfo field)
	{
		string description = Kern.Vm.Native.NativeKey.Describe(descriptor.NativeKey);
		return new NativeBinding
		{
			ParameterCount = 0,
			Invoke = (interpreter, _, _) =>
			{
				try
				{
					object? result = field.GetValue(null);
					return MarshalReturn(descriptor, interpreter, result, field.FieldType);
				}
				catch (KernPanic)
				{
					throw;
				}
				catch (Exception exception)
				{
					throw new KernPanic(
						$"нативный вызов '{description}' завершился ошибкой: {exception.Message}",
						exception);
				}
			},
		};
	}

	private static KValue MarshalReturn(
		NativeFunctionDescriptor descriptor,
		Interpreter interpreter,
		object? result,
		Type returnType)
	{
		if (returnType == typeof(void))
			return KValue.Void;
		if (result is null)
			return KValue.Nil;
		if (result is Delegate resultDelegate)
			return WrapDelegate(interpreter, resultDelegate);
		if (result is KTask task)
			return KMarshal.FromKTask(task);
		if (result is INativeResult nativeResult)
			return KMarshal.FromNativeResult(nativeResult, interpreter);
		// Задачи (`Task`, `Task<T>`, `ValueTask`) маршаллятся в `task<T>` до проверки
		// импортированного handle: иначе импортированный `Task` стал бы обычным боксом.
		if (typeof(Task).IsAssignableFrom(returnType) || returnType == typeof(ValueTask) ||
			(returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(ValueTask<>)))
			return KMarshal.FromReturn(result, returnType);
		if (IsDotnetHandle(descriptor, returnType) || DotnetCatalog.IsImportedClr(result.GetType()))
			return KMarshal.FromHandle(result);
		return KMarshal.FromReturn(result);
	}

	/// <summary>Начальное значение ref/out-параметра: содержимое ячейки или default(T).</summary>
	private static object? InitialCellValue(KValue value, Type element) =>
		value.Kind is ValueKind.None or ValueKind.Void or ValueKind.Nil
			? DefaultValue(element)
			: KMarshal.To(value, element);

	private static KValue DefaultValue(Type type) =>
		type.IsValueType ? KMarshal.FromObject(Activator.CreateInstance(type)) : KValue.Nil;

	/// <summary>
	/// Kern-значение → CLR-аргумент. Делегат CLR получает обёртку Kern-функции; остальные
	/// типы идут обычным маршаллингом (spec §12.4).
	/// </summary>
	private static object? ConvertArgument(
		KValue value,
		Type target,
		Interpreter interpreter,
		string description)
	{
		if (!typeof(Delegate).IsAssignableFrom(target))
			return KMarshal.To(value, target);

		// Делегат, пришедший из CLR, передаём дальше как есть (spec §12.10).
		if (value.Ref is KClrDelegate clrDelegate)
			return clrDelegate.Value;

		if (value.Ref is not (KClosure or Kern.Bytecode.FunctionDef))
		{
			throw new KernPanic(
				$"нативный вызов '{description}': ожидался делегат '{target.Name}', получено {value.TypeName}");
		}

		if (!RuntimeFeature.IsDynamicCodeSupported)
			throw new KernPanic($"нативный вызов '{description}': делегаты CLR не поддержаны в NativeAOT");
		return DelegateAdapter.Create(value, target, interpreter);
	}

	/// <summary>
	/// Делегат CLR → вызываемое значение Kern (spec §12.10): BCL вернул
	/// <c>Func&lt;…&gt;</c>/<c>Action&lt;…&gt;</c>, и его можно звать как функцию.
	/// </summary>
	private static KValue WrapDelegate(Interpreter interpreter, Delegate value) =>
		KValue.Obj(new KClrDelegate(value, (current, arguments) => InvokeDelegate(current, value, arguments)));

	private static KValue InvokeDelegate(Interpreter interpreter, Delegate value, KValue[] arguments)
	{
		MethodInfo invoke = value.GetType().GetMethod("Invoke")
			?? throw new KernPanic($"делегат '{value.GetType().Name}' не имеет метода Invoke");
		ParameterInfo[] parameters = invoke.GetParameters();
		if (parameters.Length != arguments.Length)
		{
			throw new KernPanic(
				$"делегат '{value.GetType().Name}' ожидает {parameters.Length} аргументов, передано {arguments.Length}");
		}

		string description = $"делегат '{value.GetType().Name}'";
		var callArguments = new object?[parameters.Length];
		for (var index = 0; index < parameters.Length; index++)
			callArguments[index] = ConvertArgument(arguments[index], parameters[index].ParameterType, interpreter, description);

		object? result;
		try
		{
			result = invoke.Invoke(value, callArguments);
		}
		catch (TargetInvocationException exception) when (exception.InnerException is not null)
		{
			throw new KernPanic(
				$"нативный вызов '{description}' завершился ошибкой: {exception.InnerException.Message}",
				exception.InnerException);
		}

		if (invoke.ReturnType == typeof(void))
			return KValue.Void;
		if (result is Delegate nested)
			return WrapDelegate(interpreter, nested);
		return KMarshal.FromReturn(result);
	}
}
