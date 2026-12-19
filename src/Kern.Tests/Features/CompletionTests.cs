using Kern.Binding.Catalog;
using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli.Build;
using Kern.Cli.Infrastructure;
using Kern.Runtime.Core;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class CompletionTests
{
	[Fact]
	public void Nameof_checks_member_names_without_reading_the_receiver()
	{
		Assert.Equal("age:age:describe:describe:greet", StdPipeline.Run("""
			unit person(i32 age) {
				pub fun describe() -> i32 $age
			}
			fun greet() -> str "hi"
			fun inspect() -> str {
				person p
				nameof(p.age) + ":" + nameof(person.age) + ":" + nameof(p.describe) + ":" + nameof(person.describe) + ":" + nameof(greet)
			}
			""", "inspect").AsStr);
		Assert.Null(StdPipeline.CompileOrNull("unit user(i32 id)\nfun f() -> str nameof(user.missing)", out var errors));
		Assert.Contains(errors, d => d.Code == "KRN2103");
	}

	[Fact]
	public void Async_join_uses_await_and_keeps_result()
	{
		const string source = """
			async fun probe() -> i32 {
				worker<i32> w = thread.spawn(fun -> i32 42)
				match w.join() {
					Ok(n) => n
					Err(_) => -1
				}
			}
			""";
		var module = StdPipeline.Compile(source).Module;
		var fn = module.FunctionPool.Single(f => f.Name == "probe");
		Assert.Contains((int)OpCode.Await, fn.Code);
		Assert.Equal(42, StdPipeline.RunAsync(source, "probe").AsI32);
	}

	[Fact]
	public void Wasm_links_color_xml_ansi_and_regular_expressions()
	{
		const string source = """
			use kern.color.*
			use kern.xml.*
			use kern.regex.*
			use kern.ansi.*
			fun parse_name() -> str {
				match xml.parse("<demo/>") {
					Ok(root) => root.name
					Err(reason) => reason
				}
			}
			fun main {
				println(color.hex("#123").hex)
				println(parse_name())
				println(regex("a").replace("abc", fun(str part) -> str part.upper()))
				println(ansi.strip("Kern"))
			}
			""";
		var result = SourceCompiler.Compile(new ProjectSources("wasm", ".", [("main.kern", source)]));
		Assert.True(result.Success, result.FailureMessage ?? string.Join("\n", result.ProjectMessages));
		var module = result.Program!.Module;
		WasmCompiler.CheckProfile(module);
		var table = CoreNativeTable.Create();
		table.AddRange(StdNativeTable.Create());
		Assert.Equal("demo", new Interpreter(module, new StaticNativeResolver(table)).Run("parse_name").AsStr);
	}

	public sealed class ExampleValue(int value = 40)
	{
		public int Value => value;
	}

	public static class ExampleFactory
	{
		public static string Describe(ExampleValue input, string prefix = "item", int delta = 2) =>
			prefix + (input.Value + delta);
	}

	[Fact]
	public void Clr_import_preserves_optional_arguments_and_cross_type_parameters()
	{
		var catalog = DotnetCatalog.Import(StdPipeline.Catalog(), [typeof(ExampleFactory), typeof(ExampleValue)]);
		var module = StdPipeline.Compile("""
			fun probe() -> str ExampleFactory.Describe(ExampleValue())
			""", catalog).Module;
		Assert.Equal("item42", new Interpreter(module, new NativeResolver(catalog)).Run("probe").AsStr);
	}
}
