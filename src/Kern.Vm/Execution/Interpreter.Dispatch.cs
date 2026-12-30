using Kern.Bytecode;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

/// <summary>
/// Динамический диспатч методов класса (spec §8) и общая настройка кадра вызова.
/// <para>
/// <c>Call</c> и <c>CallVirtual</c> обязаны идти одним путём: глубина вызовов, окна
/// создания <c>unit!</c> и баланс кадра, который проверяет <c>Ret</c>, не должны
/// расходиться. Поэтому оба опкода вызывают <see cref="BeginCall"/>.
/// </para>
/// <para>
/// Кэш вызовов принадлежит экземпляру интерпретатора. Fork разделяет только данные модуля и типов.
/// </para>
/// </summary>
public sealed partial class Interpreter
{
	private KType[]? FrameTypeArguments(FunctionDef function, KValue[] locals, KType[]? methodArguments)
	{
		if (function.OwnerType < 0 || (function.Flags & MemberFlags.Static) != 0 ||
			locals.Length == 0 || locals[0].Ref is not KObject receiver)
			return methodArguments;

		var definition = _module.TypePool[function.OwnerType];
		if (definition.GenericParams.Count == 0 ||
			FindConstructedOwner(receiver.Type, definition, []) is not { TypeArgs.Length: > 0 } owner)
			return methodArguments;

		return methodArguments is null ? owner.TypeArgs : [.. methodArguments, .. owner.TypeArgs];
	}

	private KClassType? FindConstructedOwner(KClassType type, TypeDef definition, HashSet<TypeDef> visited)
	{
		if (ReferenceEquals(type.Definition, definition))
			return type;
		if (!visited.Add(type.Definition))
			return null;

		foreach (var signature in type.Definition.Parents)
			if (_types.FromSig(signature, type) is KClassType parent &&
				FindConstructedOwner(parent, definition, visited) is { } owner)
				return owner;
		return null;
	}

	/// <summary>Предел обхода родителей: защита от испорченного <c>.kbc</c> с циклом.</summary>
	private const int MaxParentDepth = 32;

	/// <summary>
	/// Найти ближайшее переопределение метода по типу получателя: собственные методы
	/// <see cref="TypeDef.Methods"/>, затем родители с подставленными аргументами
	/// дженерика. Совпадение — имя и число параметров статической цели (spec §8:
	/// динамический диспатч по имени/арности). Нет совпадения — вызывается статическая цель.
	/// </summary>
	private FunctionDef ResolveVirtualTarget(FunctionDef caller, int pc, FunctionDef target, KValue receiver)
	{
		if (receiver.Ref is not KObject instance || instance.Type is not KClassType runtime)
			return target;
		var cache = _virtualSites ??= new VirtualSite[64];
		ref VirtualSite site = ref cache[pc & 63];
		if (site.Caller == caller && site.Pc == pc && ReferenceEquals(site.Runtime, runtime) && site.Target == target)
			return site.Method;
		var method = FindVirtualMethod(runtime, target.Name, target.ParamCount, 0) ?? target;
		site = new VirtualSite(caller, pc, runtime, target, method);
		return method;
	}

	private readonly record struct VirtualSite(FunctionDef Caller, int Pc, KClassType Runtime,
		FunctionDef Target, FunctionDef Method);

	private VirtualSite[]? _virtualSites;

	private FunctionDef? FindVirtualMethod(KClassType type, string name, int parameterCount, int depth)
	{
		if (depth >= MaxParentDepth)
			return null;

		foreach (int index in type.Definition.Methods)
		{
			if ((uint)index >= (uint)_module.FunctionPool.Count)
				continue;
			FunctionDef candidate = _module.FunctionPool[index];
			if (candidate.Name != name || candidate.ParamTypes.Length != parameterCount)
				continue;
			if ((candidate.Flags & MemberFlags.Static) != 0)
				continue;
			return candidate;
		}

		foreach (TypeSig parent in type.Definition.Parents)
		{
			KType resolved;
			try
			{
				resolved = _types.FromSig(parent, type);
			}
			catch (InvalidOperationException)
			{
				continue;
			}

			if (resolved is KClassType baseType &&
				FindVirtualMethod(baseType, name, parameterCount, depth + 1) is { } found)
				return found;
		}

		return null;
	}

	/// <summary>
	/// Подготовить кадр вызова: проверки арности и базы, нативные вызовы, предел глубины,
	/// окно создания <c>unit!</c>, сохранение кадра вызывающего и перенос аргументов в
	/// локальные слоты вызываемого. Возвращает <c>Function = null</c>, если вызов нативный
	/// и уже выполнен (тогда цикл просто продолжается).
	/// </summary>
	private CallStart BeginCall(
		FunctionDef callee,
		int argc,
		FunctionDef caller,
		KValue[] callerLocals,
		KValue[]? callerCaptures,
		int callerPc,
		int callerStackBase,
		ref OperandStack stack,
		ref Frame[] frames,
		ref int frameCount,
		KType[]? typeArgs = null, KType[]? callTypeArgs = null)
	{
		if (argc != callee.ParamCount)
			throw new KernPanic(
				$"функция '{callee.Name}' ожидает {callee.ParamCount} аргументов, передано {argc}");
		int callBase = stack.Count - argc;
		if (callBase < callerStackBase)
			throw new KernPanic($"вызов '{callee.Name}': аргументы заходят ниже базы кадра");
		long profileStart = Profiler?.StartCall(
			callee,
			frameCount > 0 ? frames[frameCount - 1].ProfileStart : 0) ?? 0;
		KValue[]? memoArguments = null;
		if (CanMemoize(callee))
		{
			memoArguments = new KValue[argc];
			stack.CopyTo(callBase, memoArguments, argc);
			var key = new MemoKey(callee, memoArguments);
			if (_memo.TryGetValue(key, out KValue cached))
			{
				stack.Truncate(callBase);
				stack.Push(MemoValue(cached));
				Profiler?.EndCall(callee, profileStart);
				return default;
			}
		}
		if (callee.IsNative)
		{
			InvokeNative(callee, argc, ref stack, callTypeArgs);
			Profiler?.EndCall(callee, profileStart);
			return default;
		}
		if (frameCount == frames.Length)
		{
			if (frames.Length >= MaxCallDepth)
				throw new KernPanic("переполнение стека вызовов");
			Array.Resize(ref frames, Math.Min(frames.Length * 2, MaxCallDepth));
		}
		if (frameCount >= MaxCallDepth)
			throw new KernPanic("переполнение стека вызовов");
		// Вызов конструктора неизменяемого unit открывает окно создания:
		// его пролог, цепочка и тело заполняют поля будущего значения.
		// Окно открывается только после проверок глубины и сразу
		// запоминается в кадре вызывающего: иначе отказ по глубине или
		// паника оставили бы объект записываемым навсегда.
		KObject? construction = null;
		if (argc > 0 &&
			IsImmutableUnitConstructor(callee) &&
			stack.At(callBase).Ref is KObject constructed)
		{
			constructed.BeginConstruction();
			construction = constructed;
		}
		frames[frameCount++] = new Frame(caller, callerLocals, callerCaptures, callerPc, callerStackBase, construction, memoArguments, profileStart, typeArgs);

		KValue[] calleeLocals = AllocateLocals(callee);
		stack.CopyTo(callBase, calleeLocals, argc);
		stack.Truncate(callBase);
		return new CallStart(callee, calleeLocals, callBase);
	}

	// Даже при загрузке готового байткода переход не должен обходить границы пакетов,
	// разрешения, конструкторы, мемоизацию или специальную диспетчеризацию.
	private KValue[] TransferTailFrame(FunctionDef caller, FunctionDef callee, int argc,
		ref OperandStack stack, int stackBase, KValue[] previous)
	{
		if (!ReferenceEquals(caller, callee) &&
			(!caller.CanTransferTailFrame || !callee.CanTransferTailFrame || caller.ReturnType != callee.ReturnType))
			throw new KernPanic($"TailCall: недопустимый переход из '{caller.Name}' в '{callee.Name}'");
		if (argc != callee.ParamCount)
			throw new KernPanic($"TailCall '{callee.Name}': argc={argc}, параметров {callee.ParamCount}");
		if (stack.Count - argc != stackBase)
			throw new KernPanic($"нарушен баланс стека перед TailCall в '{callee.Name}': " +
				$"глубина {stack.Count}, ожидалось {stackBase + argc}");

		// Только короткие тела без адреса локального слота. Совпадение операнда
		// с номером RefLocal даёт консервативный отказ от повторного использования.
		bool reuse = Debugger is null && previous.Length == callee.LocalCount &&
			caller.Code.Length <= 128 && !caller.Code.AsSpan().Contains((int)OpCode.RefLocal);
		KValue[] locals = reuse ? previous : AllocateLocals(callee);
		if (reuse)
			locals.AsSpan(argc).Clear();
		stack.CopyTo(stackBase, locals, argc);
		stack.Truncate(stackBase);
		return locals;
	}

	/// <summary>
	/// Результат <see cref="BeginCall"/>: новый кадр (<see cref="Function"/> = null —
	/// нативный вызов уже выполнен, кадр не создавался).
	/// </summary>
	private readonly struct CallStart(
		FunctionDef? function,
		KValue[]? locals,
		int stackBase)
	{
		public FunctionDef? Function { get; } = function;

		public KValue[]? Locals { get; } = locals;

		/// <summary>База стека вызываемого кадра (адрес слота получателя).</summary>
		public int StackBase { get; } = stackBase;
	}
}
