using Kern.Lib.Visual;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class FlowGraphTests
{
	[Fact]
	public void Round_trip_generates_executable_functions_branches_and_loops()
	{
		const string source = """
			use kern.visual.graph[flow_graph]
			fun build_graph() -> str {
				var g = flow_graph()
				var x = g.node_of("arg")
				var plus = g.node_of("add")
				g.connect(x, plus, 0)
				g.connect(g.number(1), plus, 1)
				var times = g.node_of("repeat")
				g.connect(x, times, 0)
				g.connect(g.number(3), times, 1)
				g.connect(plus, times, 2)
				var apply = g.node_of("call")
				g.connect(times, apply, 0)
				g.connect(plus, apply, 1)
				var negative = g.node_of("lt")
				g.connect(x, negative, 0)
				g.connect(g.number(0), negative, 1)
				var decision = g.node_of("branch")
				g.connect(negative, decision, 0)
				g.connect(x, decision, 1)
				g.connect(apply, decision, 2)
				var copy = flow_graph()
				var error = copy.load_json(g.to_json())
				if error != "" { panic(error) }
				copy.generate(decision)
			}
			""";
		var code = StdPipeline.RunWithLibraries(source, "build_graph", [typeof(FlowGraph).Assembly]).AsStr;
		Assert.Equal(KValue.I32(42), StdPipeline.Run(code, "run_graph", KValue.I32(38)));
		Assert.Equal(KValue.I32(-2), StdPipeline.Run(code, "run_graph", KValue.I32(-2)));
	}

	[Fact]
	public void Invalid_graphs_are_rejected_without_overwriting_existing_data()
	{
		var box = new KNativeBox(FlowGraph.Create());
		int a = FlowGraph.Number(box, 1);
		int b = FlowGraph.Truth(box, true);
		int add = FlowGraph.NodeOf(box, "add");
		Assert.Throws<KernPanic>(() => FlowGraph.Connect(box, b, add, 0));
		Assert.NotEmpty(FlowGraph.Validate(box));
		FlowGraph.Connect(box, a, add, 0);
		FlowGraph.Connect(box, add, add, 1);
		Assert.Contains("цикл", FlowGraph.Validate(box));
		string cycle = FlowGraph.ToJson(box);
		FlowGraph.Connect(box, a, add, 1);
		Assert.Empty(FlowGraph.Validate(box));
		string valid = FlowGraph.ToJson(box);
		foreach (string bad in new[] { cycle, "[null]", "{", """[{"Op":"unknown","Inputs":[]}]""" })
		{
			Assert.NotEmpty(FlowGraph.LoadJson(box, bad));
			Assert.Equal(valid, FlowGraph.ToJson(box));
		}
	}
}
