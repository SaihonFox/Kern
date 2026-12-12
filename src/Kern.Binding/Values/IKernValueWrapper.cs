using Kern.Vm.Values;

namespace Kern.Binding.Values;

/// <summary>
/// Обёртка типизированного Kern-значения (<c>KList&lt;T&gt;</c>, <c>KArray&lt;T&gt;</c>,
/// <c>KDict&lt;K,V&gt;</c>) для маршаллинга без reflection: в wasm-профиле нельзя
/// вызвать <c>GetGenericTypeDefinition</c>, но можно проверить интерфейс.
/// </summary>
internal interface IKernValueWrapper
{
	KValue Value { get; }
}
