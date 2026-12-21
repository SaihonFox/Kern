using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Vm.Values;

namespace Kern.Runtime.Parse;

[KernType("peg_grammar")]
public sealed class KernPeg
{
	private readonly PegGrammar _grammar;
	private KernPeg(string source) => _grammar = new PegGrammar(source);

	/// <summary>Проверяет и компилирует текст правил PEG один раз.</summary>
	[KernStatic]
	public static KResult<KernPeg, string> Compile(string grammar)
	{
		try { return KResult<KernPeg, string>.Success(new KernPeg(grammar)); }
		catch (FormatException error) { return KResult<KernPeg, string>.Failure(error.Message); }
	}

	/// <summary>Возвращает позицию после совпавшего фрагмента.</summary>
	[KernMember]
	public static KResult<int, string> Read(KNativeBox self, string text, int pos)
	{
		try { return KResult<int, string>.Success(((KernPeg)self.Value)._grammar.Run(text, pos)); }
		catch (FormatException error) { return KResult<int, string>.Failure(error.Message); }
	}
}
