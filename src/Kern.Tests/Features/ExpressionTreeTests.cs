using Kern.Compiler.Optimization;
using Kern.Runtime.Reflection;
using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class ExpressionTreeTests
{
	private const string Source = """
		fun step(i32 n) -> i32 n + 1
		fun walk(i32 n) -> i32 {
			var i = 0
			loop i < n {
				i = step(i)
			}
			i
		}
		fun choose(i32 n) -> i32 if n < 0 { 0 } else { step(n) }
		fun inspect(str name) -> expression_node? {
			var info = reflect.find_function(name) ?: ret nil
			info.expression
		}
		""";

	[Theory]
	[InlineData("walk")]
	[InlineData("choose")]
	public void Reflection_recovers_control_flow_without_running_calls(string name)
	{
		var value = StdPipeline.Run(Source, "inspect", KValue.Str(name));
		var root = Assert.IsType<ExpressionNode>(Assert.IsType<KNativeBox>(value.Ref).Value);
		if (name == "walk")
		{
			Assert.Equal("block", root.Kind);
			var loop = Assert.Single(root.Children, node => node.Kind == "loop");
			Assert.Equal("while", loop.Value);
			Assert.Equal("Lt", loop.Children[0].Value);
			Assert.Equal("assign", loop.Children[1].Kind);
			Assert.Equal("step", Assert.Single(loop.Children[1].Children).Value);
			Assert.Equal("return", root.Children[^1].Kind);
		}
		else
		{
			Assert.Equal("if", root.Kind);
			Assert.Equal("Lt", root.Children[0].Value);
			Assert.Equal("call", root.Children[2].Kind);
			Assert.Equal("step", root.Children[2].Value);
			Assert.Equal("parameter", Assert.Single(root.Children[2].Children).Kind);
		}
	}

	[Fact]
	public void Fallback_preserves_branch_targets_for_complex_flow()
	{
		var module = StdPipeline.Compile("""
			fun choose(i32 n) -> i32 match n {
				0 => 10
				1 => 20
				_ => 30
			}
			""").Module;
		ConstantFolder.Fold(module);
		var method = module.FunctionPool.Single(fn => fn.Name == "choose");
		var root = new ExpressionReader(module, method).Read();
		Assert.Equal("control_flow", root.Kind);
		var branches = root.Children.SelectMany(b => b.Children).Where(n => n.Kind is "jump" or "branch").ToList();
		Assert.NotEmpty(branches);
		Assert.All(branches, branch => Assert.Contains(root.Children, b => b.Value == branch.Value.Split(' ')[1]));
	}
}
