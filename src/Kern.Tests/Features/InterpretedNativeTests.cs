using Kern.Binding.Resolution;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Интерпретируемые нативные делегаты — путь NativeAOT, где нет динамической генерации
/// кода: expression-дерево строится без <c>MakeGenericMethod</c>. Результаты должны
/// совпадать со скомпилированным путём, включая void, handle-типы и паники.
/// </summary>
[Collection("timing")]
public sealed class InterpretedNativeTests
{
	private const string Source = """
		fun mean_value() -> f64 mean([1.0, 2.0, 3.0])
		fun length() -> i32 "hello".len
		fun milliseconds() -> i64 duration.parse("90s").total_ms
		fun greeting() { println("aot") }
		fun sparse_bad() -> sparse_matrix sparse(2, 2, [[2.0, 0.0, 1.0]])
		""";

	[Fact]
	public void Interpreted_delegates_match_compiled_ones()
	{
		var module = StdPipeline.Compile(Source).Module;
		var catalog = StdPipeline.Catalog();
		var compiled = new Interpreter(module, new NativeResolver(catalog));
		var interpreted = new Interpreter(module, new NativeResolver(catalog, interpretOnly: true));

		Assert.Equal(2.0, compiled.Run("mean_value").AsF64);
		Assert.Equal(2.0, interpreted.Run("mean_value").AsF64);
		Assert.Equal(5, interpreted.Run("length").AsI32);
		Assert.Equal(90_000L, interpreted.Run("milliseconds").AsI64);
		Assert.Equal(KValue.Void, interpreted.Run("greeting"));
	}

	[Fact]
	public void Interpreted_delegates_report_panics()
	{
		Kern.Bytecode.KbcModule module = StdPipeline.Compile(Source).Module;
		var interpreted = new Interpreter(
			module,
			new NativeResolver(StdPipeline.Catalog(), interpretOnly: true));

		KernPanic panic = Assert.Throws<KernPanic>(() => interpreted.Run("sparse_bad"));
		Assert.Contains("вне диапазона", panic.Message, StringComparison.Ordinal);
	}
}
