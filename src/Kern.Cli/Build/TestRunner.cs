using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli.Infrastructure;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Cli.Build;

/// <summary>
/// Запуск <c>#[test]</c>-функций и методов: встроенная задача <c>&lt;цель&gt;:test</c> и команда
/// <c>kernc test</c>. Каждый набор аргументов запускается в своём
/// интерпретаторе; для метода предварительно создаётся приёмник. Паника теста считается
/// ошибкой.
/// </summary>
internal static partial class TestRunner
{
	public static int Run(
		BuildSession session,
		TargetModel? target,
		TextWriter stdout,
		TextWriter stderr,
		CapabilityPolicy? policy = null)
	{
		IReadOnlyList<TargetModel> targets = target is not null
			? [target]
			: session.Workspace.Targets;
		var failures = 0;
		var total = 0;
		foreach (TargetModel current in targets)
		{
			BuildTargetResult built = BuildTargetCompiler.Compile(session, current, output: null, write: false);
			if (session.Verbose || !built.Compile.Success)
				SourceCompiler.Report(built.Compile, stderr);
			if (!built.Compile.Success)
			{
				return 1;
			}

			var (targetTotal, targetFailures) = RunTests(built.Compile.Program!, stdout, policy);
			total += targetTotal;
			failures += targetFailures;
		}

		return Report(total, failures, stdout);
	}

	/// <summary>Прогнать тесты уже скомпилированного модуля (одиночный <c>.kern</c>).</summary>
	public static int Run(CompiledProgram program, TextWriter stdout, CapabilityPolicy? policy = null)
	{
		ArgumentNullException.ThrowIfNull(program);
		ArgumentNullException.ThrowIfNull(stdout);

		var (total, failures) = RunTests(program, stdout, policy);
		return Report(total, failures, stdout);
	}

	private static (int Total, int Failures) RunTests(CompiledProgram program, TextWriter stdout, CapabilityPolicy? policy)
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
				if (policy is not null)
					interpreter.Capabilities = policy;
				_ = Kern.Cli.Commands.RunCommand.WaitForTask(interpreter, invoke(interpreter));
				stdout.WriteLine($"тест {name}: ок");
			}
			catch (KernPanic panic)
			{
				failures++;
				stdout.WriteLine($"тест {name}: ошибка: {panic.Message}");
			}
		}

		for (int index = 0; index < module.FunctionPool.Count; index++)
		{
			FunctionDef test = module.FunctionPool[index];
			if ((test.Flags & MemberFlags.Test) == 0)
				continue;
			TypeDef? owner = test.OwnerType >= 0 ? module.TypePool[test.OwnerType] : null;
			string name = owner is null ? test.Name : $"{owner.Name}.{test.Name}";
			var cases = test.Attributes.Where(attribute => attribute.Name == AttributeUse.TestTypeArguments)
				.Select(attribute => module.TypeSigListPool[(int)attribute.Args[0].AsI64])
				.DefaultIfEmpty([]);
			var rows = test.Attributes.Where(a => a.Name == "test_case").ToArray();
			foreach (int[] signatures in cases)
			for (int row = 0; row < Math.Max(1, rows.Length); row++)
			{
				string label = signatures.Length == 0 ? name
					: $"{name}<{string.Join(", ", signatures.Select(item => module.TypeSigPool[item].Canonical))}>";
				AttributeUse? data = rows.Length == 0 ? null : rows[row];
				if (data is not null)
					label += $"[test_case {row + 1}]";
				RunTest(label, interpreter =>
				{
					KType[] types = [.. signatures.Select(item => interpreter.Types.FromSig(module.TypeSigPool[item]))];
					int ownerCount = owner?.GenericParams.Count ?? 0;
					if (types.Length < ownerCount)
						throw new KernPanic($"для '{name}' требуется явный список аргументов типа");
					KValue[] args = owner is not null && (test.Flags & MemberFlags.Static) == 0
						? [CreateReceiver(interpreter, owner, types[..ownerCount])]
						: [];
					return interpreter.Run(index, Arguments(test, data, args), types[ownerCount..]);
				});
			}
		}

		return (total, failures);
	}

	/// <summary>
	/// Создать приёмник так же, как <c>type.create</c> из рефлексии: поля заполняются
	/// <see cref="KValue.None"/>, затем вызывается первый конструктор «только приёмник».
	/// </summary>
	private static KValue CreateReceiver(Interpreter interpreter, TypeDef definition, KType[] types)
	{
		KClassType type;
		try
		{
			type = interpreter.Types.Named(definition, types);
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
