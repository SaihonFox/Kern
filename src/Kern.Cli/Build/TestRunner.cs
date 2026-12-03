using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli.Infrastructure;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Cli.Build;

/// <summary>
/// Запуск <c>#[test]</c>-функций и методов: встроенная задача <c>&lt;цель&gt;:test</c> и команда
/// <c>kernc test</c>. Каждая помеченная функция вызывается без аргументов в своём
/// интерпретаторе; для метода предварительно создаётся приёмник. Паника теста считается
/// ошибкой.
/// </summary>
internal static class TestRunner
{
	public static int Run(
		BuildSession session,
		TargetModel? target,
		TextWriter stdout,
		TextWriter stderr)
	{
		IReadOnlyList<TargetModel> targets = target is not null
			? [target]
			: session.Workspace.Targets;
		var failures = 0;
		var total = 0;
		foreach (TargetModel current in targets)
		{
			BuildTargetResult built = BuildTargetCompiler.Compile(session, current, output: null, write: false);
			if (!built.Compile.Success)
			{
				SourceCompiler.Report(built.Compile, stderr);
				return 1;
			}

			var (targetTotal, targetFailures) = RunTests(built.Compile.Program!, stdout);
			total += targetTotal;
			failures += targetFailures;
		}

		return Report(total, failures, stdout);
	}

	/// <summary>Прогнать тесты уже скомпилированного модуля (одиночный <c>.kern</c>).</summary>
	public static int Run(CompiledProgram program, TextWriter stdout)
	{
		ArgumentNullException.ThrowIfNull(program);
		ArgumentNullException.ThrowIfNull(stdout);

		var (total, failures) = RunTests(program, stdout);
		return Report(total, failures, stdout);
	}

	private static (int Total, int Failures) RunTests(CompiledProgram program, TextWriter stdout)
	{
		var failures = 0;
		var total = 0;
		KbcModule module = program.Module;

		void RunTest(string name, Func<Interpreter, KValue> invoke)
		{
			total++;
			try
			{
				var interpreter = new Interpreter(module, new NativeResolver(program.Catalog));
				_ = Kern.Cli.Commands.RunCommand.WaitForTask(interpreter, invoke(interpreter));
				stdout.WriteLine($"тест {name}: ок");
			}
			catch (KernPanic panic)
			{
				failures++;
				stdout.WriteLine($"тест {name}: ошибка: {panic.Message}");
			}
		}

		for (var index = 0; index < module.FunctionPool.Count; index++)
		{
			FunctionDef function = module.FunctionPool[index];
			if ((function.Flags & MemberFlags.Test) == 0 || function.OwnerType >= 0)
				continue;
			RunTest(function.Name, interpreter => interpreter.Run(index, []));
		}

		foreach (TypeDef definition in module.TypePool)
		{
			// Generic-тип нельзя инстанцировать без аргументов: методы такого типа пропускаем.
			if (definition.GenericParams.Count > 0)
				continue;

			foreach (int methodIndex in definition.Methods)
			{
				FunctionDef method = module.FunctionPool[methodIndex];
				if ((method.Flags & MemberFlags.Test) == 0 || IsGenericMethod(method))
					continue;

				string name = $"{definition.Name}.{method.Name}";
				if ((method.Flags & MemberFlags.Static) != 0)
				{
					RunTest(name, interpreter => interpreter.Run(methodIndex, []));
					continue;
				}

				RunTest(name, interpreter =>
				{
					KValue receiver = CreateReceiver(interpreter, definition);
					return interpreter.RunValue(KValue.Obj(method), [receiver]);
				});
			}
		}

		return (total, failures);
	}

	/// <summary>
	/// Создать приёмник так же, как <c>type.create</c> из рефлексии: поля заполняются
	/// <see cref="KValue.None"/>, затем вызывается первый конструктор «только приёмник».
	/// </summary>
	private static KValue CreateReceiver(Interpreter interpreter, TypeDef definition)
	{
		KClassType type;
		try
		{
			type = interpreter.Types.Named(definition);
		}
		catch (Exception error)
		{
			throw new KernPanic($"не удалось создать экземпляр '{definition.Name}': {error.Message}");
		}

		KValue[] fields = new KValue[definition.Fields.Count];
		Array.Fill(fields, KValue.None);
		var instance = new KObject(
			type,
			fields,
			definition.Kind is TypeDefKind.Unit or TypeDefKind.ImmutableUnit);

		FunctionDef? constructor = definition.Ctors
			.Select(index => interpreter.Module.FunctionPool[index])
			.FirstOrDefault(candidate => candidate.ParamCount == 1);
		if (constructor is not null)
		{
			try
			{
				_ = interpreter.RunValue(KValue.Obj(constructor), KValue.Obj(instance));
			}
			catch (KernPanic)
			{
				throw;
			}
			catch (Exception error)
			{
				throw new KernPanic($"не удалось создать экземпляр '{definition.Name}': {error.Message}");
			}
		}

		return KValue.Obj(instance);
	}

	/// <summary>Метод с собственными generic-параметрами нельзя вызвать без их вывода.</summary>
	private static bool IsGenericMethod(FunctionDef method) =>
		method.ParamTypes.Any(ContainsFunctionTypeParameter)
		|| ContainsFunctionTypeParameter(method.ReturnType);

	private static bool ContainsFunctionTypeParameter(TypeSig signature) => signature switch
	{
		TypeSig.ParamSig { Scope: 1 } => true,
		TypeSig.NamedSig named => named.Args.Any(ContainsFunctionTypeParameter),
		TypeSig.FuncSig function => function.Params.Any(ContainsFunctionTypeParameter)
			|| ContainsFunctionTypeParameter(function.Return),
		TypeSig.TupleSig tuple => tuple.Items.Any(ContainsFunctionTypeParameter),
		TypeSig.NullableSig nullable => ContainsFunctionTypeParameter(nullable.Inner),
		TypeSig.UnionSig union => union.Members.Any(ContainsFunctionTypeParameter),
		_ => false,
	};

	private static int Report(int total, int failures, TextWriter stdout)
	{
		if (total == 0)
		{
			stdout.WriteLine("тестов нет");
			return 0;
		}

		stdout.WriteLine($"тестов: {total}, успешно: {total - failures}, ошибок: {failures}");
		return failures == 0 ? 0 : 1;
	}
}
