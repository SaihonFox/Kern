using Kern.Cli.Build;
using Kern.Cli.Infrastructure;
using Kern.Tests.Features.Support;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class NativeDirectCallTests
{
	[Fact]
	public void By_reference_parameters_use_closed_types_and_write_back_after_the_call()
	{
		string bindings = Bindings("""
			use dotnet.System[Array, Int32]
			use dotnet.System.Collections.Generic[Dictionary]
			type Box(i32 value)
			fun main {
				var values = Dictionary<str, i32>()
				values.Add("x", 7)
				var box = Box(0)
				println(values.TryGetValue("x", *box.value))
				println(Int32.TryParse("42", *box.value))
				array<i32> xs = <i32>[1,2]
				Array.Resize<i32>(*xs, 4)
				println(xs.len)
			}
			""");

		Assert.Contains("IValueCell", bindings);
		Assert.Contains(".@TryGetValue(", bindings);
		Assert.Contains(".@TryParse(", bindings);
		Assert.Contains("out value", bindings);
		Assert.Contains(".@Resize<global::System.Int32>(ref value", bindings);
		Assert.Contains("cell0.Set(", bindings);
		Assert.Contains("cell2.Set(", bindings);
	}

	[Fact]
	public void Ref_generic_overload_does_not_collide_with_object_overload()
	{
		string bindings = Bindings("""
			use dotnet.System.Threading[Interlocked]
			fun main {
				str text = "before"
				println(Interlocked.Exchange<str>(*text, "after"))
				println(text)
			}
			""");
		Assert.Contains(".@Exchange<global::System.String>(ref value0", bindings);
		Assert.Contains("cell0.Set(", bindings);
	}

	[Fact]
	public void By_reference_arguments_cannot_use_numeric_widening()
	{
		const string source = """
			use dotnet.System.Collections.Generic[Dictionary]
			fun main {
				var values = Dictionary<str, i64>()
				i32 n = 0
				println(values.TryGetValue("x", *n))
			}
			""";
		var result = SourceCompiler.CompileFiles([("main.kern", source)], "app", StdPipeline.Catalog(), CompileOptions.Default);
		Assert.False(result.Success);
		Assert.Contains("должен иметь тип 'i64'", string.Join('\n', result.ProjectMessages));
	}

	[Fact]
	public void Delegate_properties_use_typed_invocation_and_preserve_identity()
	{
		string bindings = Bindings("""
			use dotnet.System.Diagnostics[ActivityListener, ActivitySource]
			fun main {
				var listener = ActivityListener()
				listener.ShouldListenTo = fun(ActivitySource source) -> bool true
				var should = listener.ShouldListenTo
				var other = ActivityListener()
				other.ShouldListenTo = should
				var again = other.ShouldListenTo
				println(again(ActivitySource("kern", "1")))
			}
			""");

		Assert.Contains("new KClrDelegate(", bindings);
		Assert.Contains(".Ref is KClrDelegate { Value: global::System.Func<", bindings);
		Assert.Contains(".@ShouldListenTo", bindings);
		Assert.DoesNotContain("DynamicInvoke", bindings);
	}

	[Fact]
	public void Delegate_results_handle_both_values_and_void()
	{
		string bindings = Bindings("""
			use dotnet.Kern.Tests.Features.Support[ClrDelegateHelper]
			fun main {
				var twice = ClrDelegateHelper.Twice()
				var composed = ClrDelegateHelper.Compose(twice, twice)
				var echo = ClrDelegateHelper.Echo()
				echo("ok")
				println(composed(4))
			}
			""");

		Assert.Contains("new KClrDelegate(", bindings);
		Assert.Contains("return KValue.Void;", bindings);
		Assert.Contains(".@Compose(", bindings);
	}

	private static string Bindings(string source)
	{
		var result = SourceCompiler.CompileFiles([("main.kern", source)], "app", StdPipeline.Catalog(), CompileOptions.Default);
		Assert.True(result.Success, string.Join('\n', result.ProjectMessages));
		Assert.True(NativeCompiler.TryGenerateBindings(result.Program!, out var code, out var reason), reason);
		return Assert.IsType<string>(code);
	}
}
