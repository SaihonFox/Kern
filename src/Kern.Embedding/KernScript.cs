using System.Diagnostics;
using Kern.Binding.Catalog;
using Kern.Binding.Marshalling;
using Kern.Bytecode;
using Kern.Compiler.CodeGen;
using Kern.Compiler.Native;
using Kern.Compiler.Semantics;
using Kern.Compiler.Semantics.Binding;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;
using Kern.Vm.Execution;
using Kern.Vm.Native;
using Kern.Vm.Values;

namespace Kern.Embedding;

public sealed record KernLimits(TimeSpan? Timeout = null, long? AllocationBytes = null, long? Instructions = null);

public sealed class KernCompilationException(IReadOnlyList<Diagnostic> diagnostics)
	: Exception(string.Join(Environment.NewLine, diagnostics.Where(d => d.IsError).Select(d => $"{d.Code} {d.Message}")))
{
	public IReadOnlyList<Diagnostic> Diagnostics { get; } = diagnostics;
}

public sealed class KernLimitException(string message) : Exception(message);

/// <summary>Один экземпляр скрипта. Вызовы и доступ к переменным выполняются последовательно.</summary>
public sealed class KernScript
{
	private readonly Interpreter _vm;
	private readonly Dictionary<string, (Type Type, object Initial)> _variables;
	private readonly KernLimits? _limits;
	private bool _aborted;
	private int _running;
	public IReadOnlyList<Diagnostic> Diagnostics { get; }

	internal KernScript(string source, NativeCatalog catalog, INativeResolver resolver,
		Dictionary<string, (Type Type, object Initial)> variables, KernLimits? limits)
	{
		if (limits?.Timeout <= TimeSpan.Zero || limits?.AllocationBytes <= 0 || limits?.Instructions <= 0)
			throw new ArgumentOutOfRangeException(nameof(limits));
		_limits = limits;
		_variables = variables;
		var diagnostics = new List<Diagnostic>();
		Diagnostics = diagnostics.AsReadOnly();
		var parsed = Parser.Parse(source);
		Check(parsed.Diagnostics);
		var (table, symbols) = SymbolTable.Collect(parsed.Tree);
		Check(symbols);
		var (module, declarations) = DeclarationCollector.Collect(parsed.Tree, table, "main",
			primes: null, external: null, NativeSymbolBuilder.CreateTypeSymbols(catalog));
		Check(declarations);
		var imported = NativeSymbolBuilder.Import(module, catalog, out var problems);
		if (problems.Count != 0)
			throw new ArgumentException(string.Join(Environment.NewLine, problems));
		var bound = new Binder(imported, table).Bind();
		Check(bound.Diagnostics);
		var generated = new CodeGenerator().Generate(bound);
		Check(generated.Diagnostics);
		_vm = new Interpreter(generated.Module, resolver);

		void Check(IEnumerable<Diagnostic> items)
		{
			diagnostics.AddRange(items);
			if (diagnostics.Any(d => d.IsError))
				throw new KernCompilationException(Diagnostics);
		}
	}

	public T Get<T>(string name) => (T)_variables[name].Initial;

	public void Set<T>(string name, T value) where T : notnull
	{
		ArgumentNullException.ThrowIfNull(value);
		if (_variables[name].Type != typeof(T))
			throw new ArgumentException($"Несовместимый тип переменной '{name}'.", nameof(value));
		_variables[name] = (typeof(T), value);
	}

	public T Call<T>(string function, params object?[] args) => KMarshal.To<T>(Call(function, args));

	public KValue Call(string function, params object?[] args)
	{
		if (Interlocked.Exchange(ref _running, 1) != 0)
			throw new InvalidOperationException("Скрипт уже выполняется.");
		try
		{
			if (_aborted)
				throw new InvalidOperationException("После превышения лимита создайте новый экземпляр скрипта.");
			var budget = _limits is null ? null : new Budget(_limits);
			_vm.Debugger = budget;
			try
			{
				if (!_vm.Module.TryFindFunction(function, args.Length, out int index) ||
					_vm.Module.FunctionPool[index].IsNative || _vm.Module.FunctionPool[index].OwnerType >= 0)
					throw new ArgumentException($"Функция '{function}' не найдена.", nameof(function));
				var entry = _vm.Module.FunctionPool[index];
				KValue[] values = [.. args.Select(KMarshal.FromObject)];
				for (int i = 0; i < values.Length; i++)
				{
					if (entry.ParamTypes[i] is TypeSig.PrimSig expected &&
						!_vm.MatchesNativeMemberType(values[i], _vm.Types.FromSig(expected)))
						throw new ArgumentException($"Аргумент {i + 1} функции '{function}' должен иметь тип {expected.Canonical}.", nameof(args));
				}
				var result = _vm.Run(index, values);
				if (budget?.ShouldPauseWhileIdle() == true)
					throw new DebugAbortedException();
				return result;
			}
			catch (DebugAbortedException) when (budget?.Error is not null)
			{
				_aborted = true;
				throw new KernLimitException(budget.Error);
			}
		}
		finally
		{
			_vm.Debugger = null;
			Volatile.Write(ref _running, 0);
		}
	}

	private sealed class Budget(KernLimits limits) : IDebugHook
	{
		private readonly long _start = Stopwatch.GetTimestamp();
		private readonly long _allocated = GC.GetAllocatedBytesForCurrentThread();
		private long _steps;
		public string? Error { get; private set; }

		public bool ShouldPause(FunctionDef function, int offset, int? line, int frameCount)
		{
			if (++_steps > limits.Instructions)
				Error = "Превышен лимит инструкций.";
			return ShouldPauseWhileIdle();
		}

		public bool ShouldPauseWhileIdle()
		{
			if (Stopwatch.GetElapsedTime(_start) >= limits.Timeout)
				Error = "Превышено время выполнения.";
			if (GC.GetAllocatedBytesForCurrentThread() - _allocated > limits.AllocationBytes)
				Error = "Превышен лимит выделения памяти.";
			return Error is not null;
		}

		public bool Pause(DebugPauseInfo pause) => false;
	}
}
