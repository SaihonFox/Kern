using Kern.Binding.Formatting;
using Kern.Compiler.Lexing;
using Kern.Compiler.Semantics.Binding.Flow;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Overloads;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Semantics.Types.Conversions;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private BoundExpression BindCall(CallExpression call, KernType? hint = null)
	{
		var arguments = new CallArgumentNode[call.Arguments.Count];
		for (var index = 0; index < call.Arguments.Count; index++)
			arguments[index] = new CallArgumentNode(null, call.Arguments[index], call.Arguments[index].Span);
		return BindCall(call.Target, arguments, [], call.Span, hint);
	}

	private BoundExpression BindStructuredCall(StructuredCallExpression call) =>
		BindCall(call.Target, call.Arguments, call.TypeArguments, call.Span);

	private BoundExpression BindGenericCall(GenericCallExpression call, KernType? hint = null)
	{
		var arguments = new CallArgumentNode[call.Arguments.Count];
		for (var index = 0; index < call.Arguments.Count; index++)
			arguments[index] = new CallArgumentNode(null, call.Arguments[index], call.Arguments[index].Span);
		return BindCall(call.Target, arguments, call.TypeArguments, call.Span, hint);
	}

	private BoundExpression BindCall(
		ExpressionNode target,
		IReadOnlyList<CallArgumentNode> arguments,
		IReadOnlyList<TypeSyntax> typeArguments,
		TextSpan span,
		KernType? hint = null)
	{
		if (target is MemberAccessExpression member)
		{
			// `time.sleep(...)`, `kern.json.parse(...)`: имя нативного модуля (`[KernModule]`),
			// а не значение (spec §5).
			if (NativeModuleQualifier(member.Target) is { } nativeModule)
			{
				var moduleFunctions = NativeModuleFunctions(nativeModule, member.Member);
				if (moduleFunctions.Count > 0)
					return BindTargetlessCall(moduleFunctions, member.Member, arguments, typeArguments, span);

				// Тот же короткий сегмент может быть и source-модулем (`kern.ansi` на Kern)
				// или нативным типом (`postgres.connect`): тогда разбирает ветка ниже.
				if (!HasNativeTypeReceiver(member.Target) &&
					!HasSourceModuleReceiver(member.Target))
				{
					Report(
						"KRN2103",
						$"Модуль '{NativeModuleDisplay(member.Target, nativeModule)}' не экспортирует функцию '{member.Member}'",
						member.Span);
					return new BoundErrorExpression(span);
				}
			}

			// `util.parse(...)`: функция source-модуля, импортированного через `use`
			// (spec §5). Локальная переменная и тип с тем же именем важнее модуля.
			if (member.Target is IdentifierExpression sourceTarget &&
				QualifiedModule(sourceTarget.Name) is { } sourceModule)
			{
				var moduleFunctions = sourceModule.GetFunctions(member.Member);
				if (moduleFunctions.Count == 0)
				{
					Report(
						"KRN2103",
						$"Модуль '{sourceTarget.Name}' не экспортирует функцию '{member.Member}'",
						member.Span);
					return new BoundErrorExpression(span);
				}

				return BindTargetlessCall([.. moduleFunctions], member.Member, arguments, typeArguments, span);
			}

			// `T.method(...)`: приёмник — имя типа, а не выражение (M3-D3b). Локальная
			// переменная с тем же именем важнее типа — это решает TypeReceiverOf.
			return TypeReceiverOf(member.Target) is { } staticType
				? BindTypeQualifiedCall(staticType, member, arguments, typeArguments, span)
				: BindMemberCall(member, arguments, typeArguments, span);
		}

		if (target is not IdentifierExpression identifier)
		{
			// Немедленный вызов лямбды (fun(...) ...)(...) или значения в скобках.
			if (target is ParenthesizedExpression or LambdaExpression or SelfExpression)
				return BindValueCall(target, null, arguments, typeArguments, span);

			Report("KRN2109", "Такая цель вызова пока не поддерживается (M3-D)", span);
			return new BoundErrorExpression(span);
		}

		// Локальная или захваченная переменная функционального типа важнее одноимённой функции.
		if (_scope.Lookup(identifier.Name) is { } variable && variable.Type is FunctionType)
			return BindValueCall(identifier, variable, arguments, typeArguments, span);

		// `channel<i32> ch(2)` / `set<i32> s()`: targetless-вызов имени generic-нативного
		// контейнера, тип и аргументы generic берутся из подсказки объявления (spec §16).
		if (typeArguments.Count == 0 &&
			TryBindContainerCreation(identifier.Name, hint, arguments, span) is { } container)
		{
			return container;
		}

		// Рефлексия времени компиляции (spec §17/§18): `typeof<T>()`/`nameof<T>()`.
		// Пользовательская функция с тем же именем важнее, если аргументов-типов нет.
		if (TryBindMetaCall(identifier.Name, arguments, typeArguments, span) is { } metaCall)
			return metaCall;

		// Метод своего экземпляра без `$` (spec §8): `hello()`, `area()` внутри тела типа.
		if (TryBindImplicitMemberCall(identifier.Name, arguments, typeArguments, span) is { } implicitCall)
			return implicitCall;

		// Встроенные Ok/Err: значение без синтезированного конструктора (spec §16).
		if (identifier.Name is ResultTypes.OkName or ResultTypes.ErrName &&
			VisibleType(identifier.Name) is { } resultVariant &&
			ResultTypes.IsResultVariant(resultVariant))
		{
			return BindResultConstruction(resultVariant, identifier.Name == ResultTypes.OkName, arguments, span);
		}

		if (VisibleType(identifier.Name) is { } type)
		{
			// Нативные типы (`use dotnet`, `regex`, `streamwriter`): конструктор и фабрика —
			// это нативные функции, а не NewObject. Иначе codegen искал бы байткод
			// конструктора, которого нет (spec §12.10).
			if (type.Kind == Types.SymbolKind.Native &&
				VisibleFunctions(identifier.Name).Any(function => function.NativeSelfType is null))
			{
				return BindNamedCall(identifier.Name, arguments, typeArguments, span);
			}

			return BindConstructorCall(type, arguments, typeArguments, span);
		}

		return BindNamedCall(identifier.Name, arguments, typeArguments, span);
	}

	/// <summary>
	/// Создание generic-нативного контейнера по подсказке типа (<c>set&lt;i32&gt; s()</c>):
	/// находит <c>[KernCtor]</c>-фабрику с тем же именем и типизирует вызов подсказкой,
	/// потому что мост возвращает <c>object</c>, а generic-аргумент знает только binder.
	/// </summary>
	private BoundExpression? TryBindContainerCreation(
		string name,
		KernType? hint,
		IReadOnlyList<CallArgumentNode> arguments,
		TextSpan span)
	{
		IReadOnlyList<KernType>? explicitTypes = hint switch
		{
			BuiltinGenericType builtin when name == BuiltinGenericType.GetCanonicalName(builtin.BuiltinKind)
				=> builtin.Arguments,
			ClassType { Symbol.Kind: Semantics.Types.SymbolKind.Native } native when name == native.Symbol.Name
				=> native.Arguments,
			_ => null,
		};
		if (explicitTypes is null)
			return null;

		var factories = VisibleFunctions(name)
			.Where(function => function.Kind == FunctionKind.Constructor && function.NativeSelfType is null)
			.ToList();
		if (factories.Count == 0)
			return null;

		var (_, callArguments, byCallArgument) = BindArguments(arguments);
		var call = new CallArguments(callArguments, receiverType: null, explicitTypes, span, name);
		var resolution = OverloadResolver.Resolve(factories, call, this);
		if (!resolution.Success)
			return null;

		var ordered = new List<BoundExpression>(resolution.Arguments.Count);
		foreach (var argument in resolution.Arguments)
		{
			if (argument.Argument is null)
				return null;
			var expression = byCallArgument[argument.Argument];
			ordered.Add(ConvertWithConversion(expression, argument.Parameter.Type, argument.Conversion, expression.Span));
		}

		return new BoundCallExpression(resolution.Function!, ordered, hint!, span)
		{
			TypeArguments = resolution.TypeArguments,
		};
	}

	/// <summary>Создание <c>Ok(value)</c>/<c>Err(error)</c> для встроенного result (spec §16).</summary>
	private BoundExpression BindResultConstruction(
		TypeSymbol variant,
		bool isOk,
		IReadOnlyList<CallArgumentNode> arguments,
		TextSpan span)
	{
		if (arguments.Count != 1)
		{
			Report("KRN2101", $"'{variant.Name}' ожидает ровно одно значение", span);
			return new BoundErrorExpression(span);
		}

		var value = BindExpression(arguments[0].Value);
		if (IsError(value.Type))
			return new BoundErrorExpression(span);

		var type = new UnitType(variant, [value.Type], false);
		return new BoundResultConstructionExpression(
			value,
			ResultTypes.FieldOf(variant),
			isOk,
			type,
			span);
	}

	private BoundExpression BindNamedCall(
		string name,
		IReadOnlyList<CallArgumentNode> arguments,
		IReadOnlyList<TypeSyntax> typeArguments,
		TextSpan span)
	{
		if (name is ResultTypes.OkName or ResultTypes.ErrName &&
			VisibleType(name) is { } resultVariant &&
			ResultTypes.IsResultVariant(resultVariant))
		{
			return BindResultConstruction(resultVariant, name == ResultTypes.OkName, arguments, span);
		}

		var candidates = new List<FunctionSymbol>(VisibleFunctions(name));
		// Явный импорт `use kern.json[parse]`: одноимённые нативные функции других модулей
		// не участвуют; без импорта `to_str` по умолчанию берётся из `kern.core` (spec §5/§16).
		var nativeImports = ImportedNativeModules(name);
		if (nativeImports.Count > 0 &&
			candidates.Any(function => function.NativeModuleName is { } module && nativeImports.Contains(module)))
		{
			candidates.RemoveAll(function =>
				function.NativeModuleName is { } module && !nativeImports.Contains(module));
		}
		else if (name == "to_str")
		{
			candidates.RemoveAll(function =>
				function.NativeModuleName is { } module && module != "kern.core");
		}

		var preferred = _module.GetFunctions(name).Where(function => !function.IsNative).ToHashSet();
		// Статические методы своего типа участвуют в том же выборе, что и функции модуля.
		if (_current?.Owner is { } owner)
		{
			var staticMethods = owner.Members.GetFunctions(name).Where(function => function.IsStatic).ToArray();
			candidates.AddRange(staticMethods);
			preferred.UnionWith(staticMethods);
		}
		if (!_module.NativeFunctions.Any(function => function.NativeSelfType is null && function.Name == name))
			candidates.AddRange(BuiltinCatalog.Where(function => function.Name == name));

		return BindTargetlessCall(candidates, name, arguments, typeArguments, span, preferred);
	}

	private BoundExpression BindMemberCall(
		MemberAccessExpression member,
		IReadOnlyList<CallArgumentNode> arguments,
		IReadOnlyList<TypeSyntax> typeArguments,
		TextSpan span)
	{
		var receiver = member.Target is SelfExpression self
			? BindSelf(self)
			: BindExpression(member.Target);
		if (IsError(receiver.Type))
			return new BoundErrorExpression(span);

		// `obj?.method(...)`: при nil результатом становится nil (spec §3).
		if (member.IsConditional && receiver.Type is NullableType nullable)
		{
			return BindConditionalAccess(receiver, nullable, span, temporary =>
				BindMemberCallOn(temporary, member with { IsConditional = false }, arguments, typeArguments, span));
		}

		return BindMemberCallOn(receiver, member, arguments, typeArguments, span);
	}

	private BoundExpression BindMemberCallOn(
		BoundExpression receiver,
		MemberAccessExpression member,
		IReadOnlyList<CallArgumentNode> arguments,
		IReadOnlyList<TypeSyntax> typeArguments,
		TextSpan span)
	{
		// В async ожидание потока приостанавливает только текущую задачу.
		if (_isAsyncFunction && member.Member == "join" && arguments.Count == 0 && typeArguments.Count == 0 &&
			receiver.Type is ClassType { Symbol.Name: "worker", Symbol.Kind: Semantics.Types.SymbolKind.Native })
			return BindAwait(BindMemberCallOn(receiver, member with { Member = "wait" }, arguments, typeArguments, span), span);

		var owner = OwnerOf(receiver.Type);
		var candidates = new List<FunctionSymbol>();
		var fromNative = false;
		if (owner is not null)
		{
			var declared = owner.Members.GetFunctions(member.Member);
			// Статический метод через экземпляр — неверное направление (M3-D3b).
			if (declared.Count > 0 && declared.All(function => function.IsStatic))
			{
				Report(
					"KRN2103",
					$"Статический член '{member.Member}' нельзя вызывать через экземпляр; нужен тип '{owner.Name}'",
					member.Span);
				return new BoundErrorExpression(span);
			}

			candidates.AddRange(declared.Where(function => !function.IsStatic));
		}
		if (candidates.Count == 0)
		{
			fromNative = true;
			candidates.AddRange(NativeMembers(receiver.Type, member.Member)
				.Where(function => function.Kind is not (FunctionKind.Getter or FunctionKind.Setter)));
		}
		if (candidates.Count == 0)
		{
			fromNative = false;
			foreach (var extensions in _moduleScope.FindExtensionsFor(receiver.Type))
				candidates.AddRange(extensions.GetFunctions(member.Member));
		}
		if (candidates.Count == 0)
		{
			// B6b1/B8a/B8c: протоколы hash/compare/clone идут после обычных и нативных членов, но до KRN2103.
			if (TryBindProtocolMember(receiver, member.Member, arguments, span) is { } protocol)
				return protocol;
			if (owner is null)
				Report("KRN2103", $"У типа '{receiver.Type}' нет методов", member.Span);
			else
				Report("KRN2103", $"Неизвестный метод '{member.Member}' у типа '{receiver.Type}'" + ClrHint(owner, member.Member, false), member.Span);
			return new BoundErrorExpression(span);
		}

		// Только одновыраженческая фабрика DI получает результат из явного <T>.
		if (receiver.Type is ClassType { Symbol.Name: "container", Symbol.Kind: Semantics.Types.SymbolKind.Native } &&
			member.Member is "singleton" or "transient" or "scoped" && typeArguments.Count == 1)
		{
			arguments = arguments.Select((arg, index) =>
				(arg.Name == "factory" || arg.Name is null && index == 0) &&
				arg.Value is LambdaExpression { ReturnType: null, HasExpressionBody: true, IsAsync: false } lambda
					? arg with { Value = lambda with { ReturnType = typeArguments[0] } }
					: arg).ToArray();
		}
		var (boundArguments, callArguments, byCallArgument) = BindArguments(arguments);
		IReadOnlyList<KernType>? explicitTypes = null;
		if (typeArguments.Count > 0)
			explicitTypes = _resolver.ResolveAll(typeArguments, _typeScope);

		var call = new CallArguments(callArguments, receiver.Type, explicitTypes, span, member.Member);
		var resolution = OverloadResolver.Resolve(candidates, call, this);
		if (!resolution.Success)
		{
			ReportCallFailure(resolution.Diagnostics, ClrHint(owner, member.Member, false, arguments.Count));
			return new BoundErrorExpression(span);
		}

		var ordered = new List<BoundExpression>(resolution.Arguments.Count);
		// Мост `set<T>` описывает элемент как object; строгий T даёт binder (spec §16).
		KernType? nativeElement = fromNative && receiver.Type is BuiltinGenericType nativeReceiver
			? BuiltinMemberSignatures.ElementParameterType(nativeReceiver, member.Member)
			: null;
		for (var index = 0; index < resolution.Arguments.Count; index++)
		{
			BoundArgument argument = resolution.Arguments[index];
			if (argument.IsExpanded)
			{
				// CLR `params T[]`: несколько аргументов собираются в массив.
				BoundExpression? packed = BindExpandedArgument(resolution, ref index, byCallArgument, span);
				if (packed is null)
					return new BoundErrorExpression(span);
				ordered.Add(packed);
				continue;
			}

			if (argument.Argument is null)
			{
				if (argument.Parameter.Passing == ParameterPassing.Ref)
				{
					Report(
						"KRN2101",
						$"Параметр '{argument.Parameter.Name}' объявлен как '*' (ref): аргумент обязателен",
						span);
					return new BoundErrorExpression(span);
				}
				if (BindDefaultArgument(argument.Parameter, span) is not { } defaultValue)
				{
					Report("KRN2108", $"У параметра '{argument.Parameter.Name}' нет значения по умолчанию", span);
					return new BoundErrorExpression(span);
				}

				ordered.Add(defaultValue);
				continue;
			}

			var expression = byCallArgument[argument.Argument];
			if (argument.Parameter.Passing != ParameterPassing.Value)
			{
				if (!TryBindPassingArgument(expression, argument, out BoundExpression bound))
					return new BoundErrorExpression(span);
				ordered.Add(bound);
				continue;
			}
			if (nativeElement is not null &&
				argument.Parameter.Type is PrimitiveType { Primitive: PrimitiveKind.Object })
			{
				ordered.Add(Convert(expression, nativeElement, expression.Span));
				continue;
			}

			ordered.Add(ConvertWithConversion(expression, argument.Parameter.Type, argument.Conversion, expression.Span));
		}

		WarnDeprecated(resolution.Function!, span);
		RecordCapabilities(resolution.Function!, span);
		var returnType = CallResultType(resolution.Function!, resolution.ReturnType);
		if (fromNative && receiver.Type is BuiltinGenericType builtin)
		{
			var nativeArgumentTypes = new List<KernType>(resolution.Arguments.Count);
			foreach (var argument in resolution.Arguments)
				if (argument.Argument is { } callArgument)
					nativeArgumentTypes.Add(callArgument.Type);

			var substituted = BuiltinMemberSignatures.ResolveReturnType(
				builtin,
				member.Member,
				nativeArgumentTypes,
				out string? substitutionError);
			if (substitutionError is not null)
			{
				Report("KRN2102", substitutionError, span);
				return new BoundErrorExpression(span);
			}

			if (substituted is not null)
				returnType = substituted;
		}

		if (receiver.Type is ClassType { Symbol.Kind: Kern.Compiler.Semantics.Types.SymbolKind.Native })
			returnType = SubstituteNativeReturn(returnType, receiver.Type);

		// Выбор родителя $[A]foo — статическая привязка именно к реализации A: без
		// динамического поиска по наследникам (иначе селектор мог бы «переехать»).
		var isParentSelection = owner is not null && owner.Members.IsParentSelection(resolution.Function!);
		var boundCall = new BoundCallExpression(
			resolution.Function!,
			ordered,
			returnType,
			span,
			receiver)
		{
			Virtual = IsVirtualCall(receiver, resolution.Function!) && !isParentSelection,
			TypeArguments = resolution.TypeArguments,
		};

		// `reflect.define_type(...)...build()`: если вся цепочка константна и декларативна,
		// сохраняем тип в .kbc (см. DynamicTypeCollector). Иначе — runtime-only, как раньше.
		CollectDynamicType(boundCall);
		return boundCall;
	}

	private BoundExpression BindConstructorCall(
		TypeSymbol type,
		IReadOnlyList<CallArgumentNode> arguments,
		IReadOnlyList<TypeSyntax> typeArguments,
		TextSpan span)
	{
		var candidates = new List<FunctionSymbol>(type.Members.Constructors);
		if (candidates.Count == 0)
		{
			Report("KRN2103", $"У типа '{type.Name}' нет конструктора" + ClrHint(type, type.Name, true), span);
			return new BoundErrorExpression(span);
		}

		var (_, callArguments, byCallArgument) = BindArguments(arguments);
		IReadOnlyList<KernType>? explicitTypes = typeArguments.Count > 0
			? _resolver.ResolveAll(typeArguments, _typeScope)
			: null;
		var constructedArguments = type.GenericParameters.Count == 0
			? []
			: explicitTypes ?? InferConstructorTypeArguments(type, callArguments);
		var instanceType = Instantiate(type, constructedArguments);

		var call = new CallArguments(callArguments, null, explicitTypes, span, type.Name);

		// Проверяем вызов по конструкторам с подставленными выведенными аргументами,
		// а в bound-узел кладём исходный символ (у него есть байткод).
		var resolvedCandidates = candidates;
		var substituted = new List<FunctionSymbol>();
		if (type.GenericParameters.Count > 0 &&
			constructedArguments.All(argument => !(argument is ErrorType)))
		{
			var map = new Dictionary<string, KernType>(StringComparer.Ordinal);
			for (var index = 0; index < type.GenericParameters.Count && index < constructedArguments.Count; index++)
				map[type.GenericParameters[index].Name] = constructedArguments[index];
			foreach (var candidate in candidates)
				substituted.Add(SubstituteConstructor(candidate, map));
			resolvedCandidates = substituted;
		}

		var resolution = OverloadResolver.Resolve(resolvedCandidates, call, this);
		if (!resolution.Success)
		{
			// Один generic-конструктор и позиционные аргументы: связываем напрямую после
			// подстановки выведенных аргументов (resolver не всегда принимает выведенный T).
			if (substituted.Count == 1 && callArguments.Count == substituted[0].Parameters.Count &&
				TryBindGenericConstructorArguments(substituted[0], callArguments, byCallArgument) is { } manual)
			{
				WarnDeprecatedType(type, span);
				return new BoundObjectCreationExpression(type, candidates[0], manual, instanceType, span);
			}

			_diagnostics.AddRange(resolution.Diagnostics);
			return new BoundErrorExpression(span);
		}

		var constructor = resolution.Function!;
		if (substituted.Count > 0)
		{
			var position = substituted.IndexOf(constructor);
			if (position >= 0)
				constructor = candidates[position];
		}

		var ordered = BindResolvedArguments(resolution, byCallArgument, span);
		if (ordered is null)
			return new BoundErrorExpression(span);

		RecordCapabilities(constructor, span);
		WarnDeprecatedType(type, span);
		return new BoundObjectCreationExpression(type, constructor, ordered, instanceType, span);
	}

	private (
		List<BoundExpression> Bound,
		List<CallArgument> Calls,
		Dictionary<CallArgument, BoundExpression> ByCallArgument) BindArguments(
		IReadOnlyList<CallArgumentNode> arguments)
	{
		var bound = new List<BoundExpression>(arguments.Count);
		var calls = new List<CallArgument>(arguments.Count);
		var map = new Dictionary<CallArgument, BoundExpression>(ReferenceEqualityComparer.Instance);
		foreach (var argument in arguments)
		{
			var expression = BindExpression(argument.Value);
			var constant = (expression as BoundLiteralExpression)?.Numeric;
			var callArgument = argument.Name is null
				? CallArgument.Positional(expression.Type, constant, argument.Span)
				: CallArgument.Named(argument.Name, expression.Type, constant, argument.Span);
			bound.Add(expression);
			calls.Add(callArgument);
			map[callArgument] = expression;
		}

		return (bound, calls, map);
	}

	/// <summary>
	/// Аргументы в порядке параметров с учётом <c>&amp;T</c>/<c>*T</c> (spec §6).
	/// <c>null</c> — ошибка уже добавлена в диагностики.
	/// </summary>
	private List<BoundExpression>? BindResolvedArguments(
		OverloadResolution resolution,
		Dictionary<CallArgument, BoundExpression> byCallArgument,
		TextSpan span)
	{
		var ordered = new List<BoundExpression>(resolution.Arguments.Count);
		for (var index = 0; index < resolution.Arguments.Count; index++)
		{
			BoundArgument argument = resolution.Arguments[index];
			if (argument.IsExpanded)
			{
				BoundExpression? packed = BindExpandedArgument(resolution, ref index, byCallArgument, span);
				if (packed is null)
					return null;
				ordered.Add(packed);
				continue;
			}

			if (argument.Argument is null)
			{
				if (argument.Parameter.Passing == ParameterPassing.Ref)
				{
					Report(
						"KRN2101",
						$"Параметр '{argument.Parameter.Name}' объявлен как '*' (ref): аргумент обязателен",
						span);
					return null;
				}
				if (BindDefaultArgument(argument.Parameter, span) is not { } defaultValue)
				{
					Report("KRN2108", $"У параметра '{argument.Parameter.Name}' нет значения по умолчанию", span);
					return null;
				}

				ordered.Add(defaultValue);
				continue;
			}

			if (!TryBindPassingArgument(byCallArgument[argument.Argument], argument, out BoundExpression bound))
				return null;
			ordered.Add(bound);
		}

		return ordered;
	}

	/// <summary>
	/// Собрать расширенную форму CLR <c>params T[]</c>: аргументы одного параметра пакуются
	/// в array-литерал <c>array&lt;T&gt;</c>. <paramref name="index"/> остаётся на последнем
	/// аргументе группы (цикл вызывающего сделает <c>index++</c>).
	/// </summary>
	private BoundExpression? BindExpandedArgument(
		OverloadResolution resolution,
		ref int index,
		Dictionary<CallArgument, BoundExpression> byCallArgument,
		TextSpan span)
	{
		int parameterIndex = resolution.Arguments[index].ParameterIndex;
		KernType element = ExpandedElementType(resolution.Arguments[index].Parameter.Type);
		var items = new List<BoundCollectionItem>();
		for (; index < resolution.Arguments.Count; index++)
		{
			BoundArgument argument = resolution.Arguments[index];
			if (!argument.IsExpanded || argument.ParameterIndex != parameterIndex)
				break;
			if (argument.Argument is null)
				break;

			var expression = byCallArgument[argument.Argument];
			items.Add(new BoundCollectionItem(
				ConvertWithConversion(expression, element, argument.Conversion, expression.Span),
				IsSpread: false));
		}

		index--;
		return new BoundCollectionLiteral(
			items,
			new BuiltinGenericType(BuiltinGenericKind.Array, [element]),
			span);
	}

	/// <summary>Тип элемента расширяемого параметра (<c>array&lt;T&gt;</c>/<c>list&lt;T&gt;</c>).</summary>
	private static KernType ExpandedElementType(KernType type) =>
		type is BuiltinGenericType
		{
			BuiltinKind: BuiltinGenericKind.Array or BuiltinGenericKind.List,
			Arguments.Count: 1
		} generic
			? generic.Arguments[0]
			: type;

	/// <summary>
	/// Проверка маркера аргумента против способа передачи параметра и приведение типа.
	/// </summary>
	private bool TryBindPassingArgument(
		BoundExpression expression,
		BoundArgument argument,
		out BoundExpression result)
	{
		ParameterSymbol parameter = argument.Parameter;
		switch (parameter.Passing)
		{
			case ParameterPassing.Ref:
				if (expression is not BoundReferenceArgumentExpression { Mutable: true } reference)
				{
					Report(
						"KRN2101",
						$"Параметр '{parameter.Name}' объявлен как '*{parameter.Type}' (ref): передайте '*переменная' или '*поле'",
						expression.Span);
					result = new BoundErrorExpression(expression.Span);
					return false;
				}
				if (!reference.Operand.Type.Equals(parameter.Type))
				{
					Report(
						"KRN2101",
						$"ref-аргумент '{parameter.Name}' должен иметь тип '{parameter.Type}', получено '{reference.Operand.Type}'",
						reference.Span);
					result = new BoundErrorExpression(reference.Span);
					return false;
				}
				result = reference;
				return true;

			case ParameterPassing.In:
				if (expression is BoundReferenceArgumentExpression { Mutable: true })
				{
					Report(
						"KRN2101",
						$"Параметр '{parameter.Name}' объявлен как '&{parameter.Type}' (in): используйте '&', а не '*'",
						expression.Span);
					result = new BoundErrorExpression(expression.Span);
					return false;
				}
				var value = expression is BoundReferenceArgumentExpression inArgument
					? inArgument.Operand
					: expression;
				result = ConvertWithConversion(value, parameter.Type, argument.Conversion, value.Span);
				return true;

			default:
				if (expression is BoundReferenceArgumentExpression)
				{
					Report(
						"KRN2101",
						$"Параметр '{parameter.Name}' не объявлен как '&'/'*': уберите маркер аргумента",
						expression.Span);
					result = new BoundErrorExpression(expression.Span);
					return false;
				}
				result = ConvertWithConversion(expression, parameter.Type, argument.Conversion, expression.Span);
				return true;
		}
	}
}
