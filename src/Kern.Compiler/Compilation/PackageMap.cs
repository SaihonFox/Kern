using Kern.Compiler.Semantics.Declarations;

namespace Kern.Compiler.Compilation;

/// <summary>
/// Происхождение символов проекта по пакетам: функции и свойства из файлов пакетов.
/// Символы сравниваются по ссылке (перегрузки и одноимённые типы разных файлов различны).
/// </summary>
public sealed class PackageMap
{
	internal Dictionary<FunctionSymbol, string> Files { get; } = new(ReferenceEqualityComparer.Instance);
	internal Dictionary<PropertySymbol, PackageProvenance> Properties { get; } = new(ReferenceEqualityComparer.Instance);
	internal Dictionary<string, PackageProvenance> Sources { get; } = new(StringComparer.Ordinal);
}
