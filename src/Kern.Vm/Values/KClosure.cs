using Kern.Bytecode;
using Kern.Vm.Types;

namespace Kern.Vm.Values;

/// <summary>Замыкание: функция, захваченные значения и аргументы типов объемлющего кадра.</summary>
public sealed class KClosure
{
	public KClosure(FunctionDef function, KValue[] captures)
		: this(function, captures, null)
	{
	}

	internal KClosure(FunctionDef function, KValue[] captures, KType[]? typeArgs)
	{
		Function = function ?? throw new ArgumentNullException(nameof(function));
		Captures = captures ?? throw new ArgumentNullException(nameof(captures));
		TypeArgs = typeArgs;
	}

	public FunctionDef Function { get; }

	public KValue[] Captures { get; }
	internal KType[]? TypeArgs { get; }

	public override string ToString() => $"closure({Function.Name})";
}
