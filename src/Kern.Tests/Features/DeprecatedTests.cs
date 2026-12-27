using Kern.Cli;
using Kern.Compiler.Compilation;
using Kern.Tests.Features.Support;
using Xunit;

namespace Kern.Tests.Features;

public sealed class DeprecatedTests
{
	[Theory]
	[InlineData("true", 1)]
	[InlineData("false", 0)]
	public void Cli_check_respects_error_option(string error, int expectedCode)
	{
		string path = Path.Combine(Path.GetTempPath(), $"deprecated-{Guid.NewGuid():N}.kern");
		try
		{
			File.WriteAllText(path, $"#[deprecated(\"Новая версия\", error = {error})]\nfun old() {{}}\nfun main() {{ old() }}");
			var stderr = new StringWriter();
			Assert.Equal(expectedCode, KernCli.Run(["check", path], new StringWriter(), stderr));
			Assert.Contains("KRN2306", stderr.ToString());
			Assert.Contains("Новая версия", stderr.ToString());
		}
		finally
		{
			File.Delete(path);
		}
	}

	[Theory]
	[InlineData("fun old() {}", "old()")]
	[InlineData("type Old(i32 x) {}", "_ = Old(1)")]
	public void Error_applies_only_at_use(string declaration, string use)
	{
		var code = "#[deprecated(\"Используйте новое API\", error = true)]\n" + declaration;
		Assert.NotNull(StdPipeline.CompileOrNull(code + "\nfun main() {}", out _));
		Assert.Null(StdPipeline.CompileOrNull(code + "\nfun main() { " + use + " }", out var diagnostics));
		var item = Assert.Single(diagnostics, d => d.Code == "KRN2306");
		Assert.True(item.IsError);
		Assert.Contains("Используйте новое API", item.Message);
	}

	[Theory]
	[InlineData("error = 1")]
	[InlineData("error = \"false\"")]
	[InlineData("error = true, error = false")]
	[InlineData("replace = \"save\"")]
	[InlineData("replace = save, replace = save")]
	[InlineData("replace = missing")]
	[InlineData("replace = old")]
	[InlineData("replace = incompatible")]
	[InlineData("replace = wrong_result")]
	public void Rejects_invalid_options_even_when_unused(string options)
	{
		Assert.Null(StdPipeline.CompileOrNull($$"""
			#[deprecated({{options}})]
			fun old(str path) {}
			fun save(str path) {}
			fun incompatible(i32 n) {}
			fun wrong_result(str path) -> i32 42
			fun main() {}
			""", out var diagnostics));
		Assert.Contains(diagnostics, d => d.Code == "KRN2101" && d.Message.Contains("deprecated"));
	}

	[Theory]
	[InlineData("use lib[old, save]", "old(path: \"a\")", true)]
	[InlineData("use lib[old]", "old(\"a\")", false)]
	[InlineData("use lib[old]\nfun save(str path) {}", "old(\"a\")", false)]
	[InlineData("use lib[old, save]", "lib.old(\"a\")", true)]
	[InlineData("use lib[old, save]", "var save = 1; old(\"a\")", false)]
	public void Resolves_replacement_in_both_scopes(string imports, string call, bool expected)
	{
		var main = imports + "\nfun main() { " + call + " }";
		var project = ProjectCompiler.Compile([
			new("main.kern", main),
			new("lib.kern", """
				#[deprecated(error = false, replace = save)]
				pub fun old(str path) {}
				pub fun save(i32 index) {}
				pub fun save(str path) {}
				""")
			], "app", StdPipeline.Catalog());
		Assert.True(project.Success, string.Join("\n", project.Diagnostics));
		var item = Assert.Single(project.Diagnostics, d => d.Diagnostic.Code == "KRN2306").Diagnostic;
		Assert.False(item.IsError);
		Assert.Equal(expected, item.SuggestedEdits is not null);
		if (expected)
		{
			var edit = Assert.Single(item.SuggestedEdits!);
			Assert.Equal("save", edit.After);
			Assert.Equal("old", main.Substring(edit.Span.Start, edit.Span.Length));
		}
	}
}
