namespace Kern.Compiler.Semantics.Types.Conversions;

/// <summary>
/// Поставщик пользовательских неявных конверсий (spec §3/§10): binder ищет
/// <c>op Owner.:>(S) -&gt; T</c> и сообщает о наличии кандидатов.
/// Неоднозначность диагностируется при связывании выбранного вызова.
/// </summary>
public interface IUserConversionProvider
{
	bool HasConversion(KernType source, KernType target);
}
