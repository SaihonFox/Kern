using Kern.Compiler.Compilation;
using Kern.Compiler.Semantics.Bound;
using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class CallAttributeTests
{
	[Fact]
	public void Named_arguments_allow_defaults_and_shorthand()
	{
		const string code = """
			#[named]
			fun test(bool secure = false) -> bool secure
			fun call(i32 port, #[named] bool secure = true) -> bool secure
			fun run() -> bool {
				var secure = true
				!test() && test(secure:) && call(80) && call(80, secure:)
			}
			""";
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(code, "run"));
	}

	[Theory]
	[InlineData("#[named] fun f(i32 x) {}")]
	[InlineData("fun f(#[named] i32 x) {}")]
	public void Reject_positional(string declaration)
	{
		Assert.Null(StdPipeline.CompileOrNull(declaration + "\nfun run() { f(1) }", out var diagnostics));
		Assert.Contains(diagnostics, d => d.Message.Contains("#[named]"));
	}

	[Fact]
	public void Caller_information_uses_expression_source_and_can_be_overridden()
	{
		const string code = """
			fun check(bool ok, #[caller_expr("ok")] str expr, #[caller_line] i32 line, #[caller_name] str caller) -> str {
				f"${caller}:${line}:${expr}"
			}
			fun run() -> str {
				check(ok: 1  <  2) + check(false, line: 99)
			}
			""";
		Assert.Equal(KValue.Str("run:5:1  <  2run:99:false"), StdPipeline.Run(code, "run"));
	}

	[Fact]
	public void Caller_file_uses_the_calling_module()
	{
		var project = ProjectCompiler.Compile([
			new("app.kern", "use lib[where]\nfun run() -> str where()"),
			new("lib.kern", "pub fun where(#[caller_file] str path) -> str path")
		], "app", StdPipeline.Catalog());
		Assert.True(project.Success, string.Join("\n", project.Diagnostics));
		var run = Assert.Single(project.Module!.Functions, x => x.Symbol.Name == "run");
		var call = Assert.IsType<BoundCallExpression>(run.Body.Value);
		Assert.Equal("app.kern", Assert.IsType<BoundLiteralExpression>(Assert.Single(call.Arguments)).Value);
	}

	[Fact]
	public void Caller_expression_does_not_repeat_side_effects()
	{
		const string code = """
			fun step(list<i32> calls) -> i32 {
				calls.add(1)
				calls.len
			}
			fun capture(i32 x, #[caller_expr("x")] str expr) -> str expr
			fun run() -> str {
				list<i32> calls = []
				var text = capture(step(calls))
				f"${text}=${calls.len}"
			}
			""";
		Assert.Equal(KValue.Str("step(calls)=1"), StdPipeline.Run(code, "run"));
	}

	[Theory]
	[InlineData("#[caller_line] str x")]
	[InlineData("#[caller_name] i32 x")]
	[InlineData("#[caller_expr(\"bad\")] str x")]
	[InlineData("#[named(1)] i32 x")]
	public void Invalid_attribute(string parameter) =>
		Assert.Null(StdPipeline.CompileOrNull($"fun f({parameter}) {{}}", out _));
}
