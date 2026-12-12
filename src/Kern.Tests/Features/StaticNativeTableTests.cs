using Kern.Binding.Catalog;
using Kern.Binding.Generation;
using Kern.Binding.Resolution;
using Kern.Runtime.Core;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Native;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// W2: статическая таблица нативов и wasm-политика линковки без reflection.
/// Проверяются генератор, <see cref="StaticNativeResolver"/>, диагностика
/// неподдержанных членов и <see cref="NativeLinkPolicy"/>.
/// </summary>
public sealed class StaticNativeTableTests
{
	[Fact]
	public void Static_profile_executes_std_and_cli_fallback_is_lazy()
	{
		var table = CoreNativeTable.Create();
		table.AddRange(StdNativeTable.Create());
		const string source = """
			fun solve_fit() -> f64 num.least_squares([[1.0], [1.0]], [2.0, 4.0])[0]
			""";
		var module = StdPipeline.Compile(source).Module;
		var vm = new Interpreter(module, new StaticNativeResolver(table));
		Assert.Equal(3.0, vm.Run("solve_fit").AsF64, 12);

		int created = 0;
		var resolver = new Kern.Cli.Infrastructure.ProgramNatives(() =>
		{
			created++;
			return new NativeResolver(StdPipeline.Catalog());
		});
		Assert.True(resolver.TryResolve("kern.core|print|m|1|object", out _));
		Assert.Equal(0, created);
		Assert.False(resolver.TryResolve("missing", out _));
		Assert.False(resolver.TryResolve("missing_again", out _));
		Assert.Equal(1, created);
	}

	[Fact]
	public void Generated_tables_match_the_runtime_catalog()
	{
		NativeCatalog catalog = StdPipeline.Catalog();
		var keys = new List<string>();
		foreach (var (name, file) in StaticNativeTableGenerator.RuntimeTables(catalog))
		{
			Assert.Empty(file.Diagnostics);
			string path = Path.Combine(RepositoryRoot(), "src", "Kern.Runtime", "Core", name + ".g.cs");
			Assert.Equal(file.Source, File.ReadAllText(path).ReplaceLineEndings("\n"));
			keys.AddRange(file.Keys);
		}

		Assert.Contains("kern.core|println|m|1|", keys);
		Assert.Contains("kern.math|sqrt|m|1|f64", keys);
		Assert.Contains("kern.num|least_squares|m|1|object,object", keys);
		Assert.Contains("kern.uuid|new|m|1|", keys);
		Assert.Contains("kern.text|slug|m|1|str", keys);
		Assert.Contains("str|len|g|1|str", keys);
		Assert.Contains("list|len|g|1|list<object>", keys);
		Assert.Contains("kern.time|sleep|m|1|i32", keys);
		Assert.Contains("kern.random|choice|m|1|list<T>", keys);
		Assert.Contains("rng|next_i32|m|1|rng,i32", keys);
	}

	[Fact]
	public void Static_resolver_runs_core_natives_without_reflection()
	{
		NativeCatalog catalog = StdPipeline.Catalog();
		var interpreter = new Interpreter(
			StdPipeline.Compile("fun run_it() -> str { format(42) }", catalog).Module,
			new StaticNativeResolver(CoreNativeTable.Create()));

		Assert.Equal(KValue.Str("42"), interpreter.Run("run_it"));
	}

	[Fact]
	public void Static_resolver_reports_missing_binding()
	{
		var resolver = new StaticNativeResolver(CoreNativeTable.Create());

		Assert.False(resolver.TryResolve("kern.core|missing|m|1|", out _));
		Assert.True(resolver.TryResolve("kern.core|print|m|1|object", out NativeBinding binding));
		Assert.Equal(1, binding.ParameterCount);
		Assert.Equal(CoreNativeTable.Create().Count, resolver.Count);
	}

	[Fact]
	public void Static_resolver_panics_on_unlinked_native()
	{
		const string source = """
			fun main() -> i32 {
				match yaml.parse("a: 1") {
					Ok(_) => 1
					Err(_) => 0
				}
			}
			""";

		NativeCatalog catalog = StdPipeline.Catalog();
		var interpreter = new Interpreter(
			StdPipeline.Compile(source, catalog).Module,
			new StaticNativeResolver(CoreNativeTable.Create()));

		KernPanic panic = Assert.Throws<KernPanic>(() => interpreter.Run("main"));
		Assert.Contains("не найдена", panic.Message);
	}

	[Fact]
	public void Generator_reports_generic_and_delegate_members()
	{
		NativeCatalog runtime = NativeCatalog.Scan(typeof(CoreModule).Assembly);
		NativeFunctionDescriptor generic = runtime.Functions.First(
			descriptor => descriptor.Method is { IsGenericMethodDefinition: true } method &&
				StaticNativeTableGenerator.RequiresInstantiation(method));
		NativeTableGenerationResult genericResult = StaticNativeTableGenerator.Generate(
			runtime, descriptor => descriptor.NativeKey == generic.NativeKey);

		Assert.Empty(genericResult.Keys);
		Assert.Contains(genericResult.Diagnostics, message => message.Contains("generic"));

		NativeCatalog tests = NativeCatalog.Scan(typeof(TestDelegateNatives).Assembly);
		NativeFunctionDescriptor delegated = tests.Functions.First(descriptor =>
			descriptor.Owner == "test_delegates" &&
			descriptor.Method is { } method &&
			method.GetParameters().Any(parameter =>
				typeof(Delegate).IsAssignableFrom(parameter.ParameterType)));
		NativeTableGenerationResult delegateResult = StaticNativeTableGenerator.Generate(
			tests, descriptor => descriptor.NativeKey == delegated.NativeKey);

		Assert.Empty(delegateResult.Keys);
		Assert.Contains(delegateResult.Diagnostics, message => message.Contains("делегат"));
	}

	[Fact]
	public void Link_policy_allows_cli_always()
	{
		Assert.Empty(NativeLinkPolicy.Check(
			["kern.reflection|anything|m|1|", "dotnet:System.String|Length|g|0|"],
			descriptors: null,
			table: null,
			target: NativeLinkTarget.Cli));
	}

	[Fact]
	public void Link_policy_flags_reflection_dotnet_and_missing_catalog_for_wasm()
	{
		NativeCatalog catalog = StdPipeline.Catalog();
		Dictionary<string, NativeFunctionDescriptor> descriptors = catalog.Functions
			.GroupBy(descriptor => descriptor.NativeKey, StringComparer.Ordinal)
			.ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

		IReadOnlyList<NativeLinkIssue> issues = NativeLinkPolicy.Check(
			[
				"reflect|define_type|m|1|str",
				"dotnet:System.Math|Abs|m|1|i32",
				"kern.core|missing|m|1|",
			],
			descriptors,
			CoreNativeTable.Create(),
			NativeLinkTarget.Wasm);

		Assert.Contains(issues, issue => issue.Message.Contains("reflection"));
		Assert.Contains(issues, issue => issue.Message.Contains("dotnet"));
		Assert.Contains(issues, issue => issue.Message.Contains("каталоге"));
	}

	[Fact]
	public void Link_policy_flags_generic_delegate_and_missing_table_entry()
	{
		NativeCatalog catalog = StdPipeline.Catalog(typeof(TestDelegateNatives).Assembly);
		Dictionary<string, NativeFunctionDescriptor> descriptors = catalog.Functions
			.GroupBy(descriptor => descriptor.NativeKey, StringComparer.Ordinal)
			.ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

		NativeFunctionDescriptor generic = catalog.Functions.First(
			descriptor => descriptor.Method is { IsGenericMethodDefinition: true } method &&
				StaticNativeTableGenerator.RequiresInstantiation(method));
		NativeFunctionDescriptor delegated = catalog.Functions.First(descriptor =>
			descriptor.Owner == "test_delegates" &&
			descriptor.Method is { } method &&
			method.GetParameters().Any(parameter =>
				typeof(Delegate).IsAssignableFrom(parameter.ParameterType)));
		NativeFunctionDescriptor unlinked = catalog.Functions.First(
			descriptor => descriptor.Owner == "kern.yaml" && descriptor.GenericParameters.Count == 0);

		IReadOnlyList<NativeLinkIssue> issues = NativeLinkPolicy.Check(
			[generic.NativeKey, delegated.NativeKey, unlinked.NativeKey],
			descriptors,
			CoreNativeTable.Create(),
			NativeLinkTarget.Wasm);

		Assert.Contains(issues, issue => issue.Message.Contains("generic"));
		Assert.Contains(issues, issue => issue.Message.Contains("делегат"));
		Assert.Contains(issues, issue => issue.Message.Contains("статической таблице"));
	}

	private static string RepositoryRoot()
	{
		string? current = AppContext.BaseDirectory;
		while (current is not null)
		{
			if (File.Exists(Path.Combine(current, "Kern.slnx")))
				return current;
			current = Path.GetDirectoryName(current);
		}

		throw new InvalidOperationException("не найден корень репозитория (Kern.slnx)");
	}
}
