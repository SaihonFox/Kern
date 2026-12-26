using Kern.Compiler.Compilation;
using Kern.Compiler.Optimization;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;
using Kern.Core.Text;

namespace Kern.Compiler.CodeGen;

/// <summary>
/// Точка входа генерации: одиночный исходник, мультифайловый <see cref="SourceBundle"/>
/// и карта пакетного происхождения файлов для маркеров <c>kern.package</c>.
/// </summary>
public sealed partial class CodeGenerator
{
	/// <summary>
	/// Генерирует байткод модуля. Если передан <paramref name="source"/>, у функций заполняются
	/// <c>SourceFile</c> (непустой путь) и <c>LineTable</c> (границы операторов).
	/// </summary>
	public CodegenResult Generate(BoundModule module, SourceText? source = null)
	{
		ArgumentNullException.ThrowIfNull(module);
		_bundle = null;
		_source = source;
		_packageSources = new PackageMap();
		return GenerateCore(module);
	}

	/// <summary>
	/// Генерирует байткод мультифайлового модуля: <c>SourceFile</c> — путь файла объявления
	/// функции, <c>LineTable</c> — локальные строки этого файла (см. <see cref="SourceBundle"/>).
	/// <paramref name="packages"/> задаёт пакетное происхождение файлов для маркеров функций.
	/// </summary>
	public CodegenResult Generate(
		BoundModule module,
		SourceBundle sources,
		PackageMap? packages = null)
	{
		ArgumentNullException.ThrowIfNull(module);
		ArgumentNullException.ThrowIfNull(sources);
		_source = null;
		_bundle = sources;
		_packageSources = packages ?? new PackageMap();
		return GenerateCore(module);
	}

	private CodegenResult GenerateCore(BoundModule module)
	{
		_module.Name = module.Symbol.Name;
		_module.Attributes = [.. module.Symbol.Attributes];
		_moduleInitializers.Clear();
		DefineTypes(module);
		DefineDynamicTypes(module);

		foreach (var function in module.Functions)
			Define(function);

		foreach (FunctionSymbol native in module.Symbol.NativeFunctions)
			DefineNative(native);

		DefineProperties(module);
		FinishModuleInitializers();

		foreach (var function in module.Functions)
			EmitFunction(function);

		StackAnalyzer.Compute(_module);
		return new CodegenResult(_module, _diagnostics);
	}

	private string SourceFileFor(BoundFunction function, SourceBundle bundle) =>
		_packageSources.Files.GetValueOrDefault(function.Symbol)
			?? bundle.PathAt(function.Symbol.Declaration?.Span.Start ?? function.Symbol.Owner?.Declaration?.Span.Start ?? 0);

	private PackageProvenance? PackageForFunction(BoundFunction function) =>
		_packageSources.Files.TryGetValue(function.Symbol, out var path)
			? _packageSources.Sources.GetValueOrDefault(path)
			: CurrentPackage();

	private PackageProvenance? PackageForProperty(PropertySymbol property) =>
		_packageSources.Properties.GetValueOrDefault(property);

	private PackageProvenance? CurrentPackage() =>
		_current?.SourceFile is { } path ? _packageSources.Sources.GetValueOrDefault(path) : null;
}
