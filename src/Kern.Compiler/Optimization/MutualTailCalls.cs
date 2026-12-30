using Kern.Bytecode;

namespace Kern.Compiler.Optimization;

/// <summary>Прямые хвостовые вызовы внутри сильносвязной компоненты после -O2.</summary>
public static class MutualTailCalls
{
	public static void Optimize(KbcModule module)
	{
		if (module.EntryPoint < 0)
			return;

		var pool = module.FunctionPool;
		List<(int Caller, int Offset, int Target)> edges = [];
		Dictionary<int, List<int>> graph = [];
		Dictionary<int, List<int>> reverse = [];
		for (int index = 0; index < pool.Count; index++)
		{
			var caller = pool[index];
			if (!caller.CanTransferTailFrame || caller.ReturnType is not TypeSig.PrimSig)
				continue;
			int[] code = caller.Code;
			for (int pc = 0; pc < code.Length; pc += OpCodeInfo.InstructionSize((OpCode)code[pc]))
			{
				if ((OpCode)code[pc] != OpCode.Call)
					continue;
				int target = code[pc + 1];
				if (target == index || (uint)target >= (uint)pool.Count)
					continue;
				var callee = pool[target];
				if (!callee.CanTransferTailFrame || callee.ReturnType != caller.ReturnType ||
					!ReturnsImmediately(code, pc + 3))
					continue;
				edges.Add((index, pc, target));
				Add(graph, index, target);
				Add(reverse, target, index);
			}
		}

		// Алгоритм Косарайю с явным стеком, чтобы длинная цепочка функций
		// не переполняла стек компилятора. Обычные ациклические вызовы сохраняем.
		var components = new Dictionary<int, int>();
		var pending = new Stack<int>();
		foreach (int root in FinishOrder(graph))
		{
			if (components.ContainsKey(root))
				continue;
			pending.Push(root);
			while (pending.TryPop(out int node))
			{
				if (!components.TryAdd(node, root) || !reverse.TryGetValue(node, out var callers))
					continue;
				foreach (int caller in callers)
					pending.Push(caller);
			}
		}
		foreach (var (caller, offset, target) in edges)
			if (components[caller] == components[target])
				pool[caller].Code[offset] = (int)OpCode.TailCall;
	}

	private static bool ReturnsImmediately(int[] code, int pc)
	{
		// Переходы к общему эпилогу уже прошиты в PeepholeOptimizer.
		if ((uint)pc < (uint)code.Length && (OpCode)code[pc] == OpCode.Jmp)
			pc = code[pc + 1];
		return (uint)pc < (uint)code.Length && (OpCode)code[pc] == OpCode.Ret;
	}

	private static void Add(Dictionary<int, List<int>> graph, int from, int to)
	{
		if (!graph.TryGetValue(from, out var neighbours))
			graph[from] = neighbours = [];
		neighbours.Add(to);
	}

	private static Stack<int> FinishOrder(Dictionary<int, List<int>> graph)
	{
		var order = new Stack<int>();
		var pending = new Stack<(int Node, bool Exit)>();
		HashSet<int> seen = [];
		foreach (int root in graph.Keys)
		{
			pending.Push((root, false));
			while (pending.TryPop(out var item))
			{
				if (item.Exit)
					order.Push(item.Node);
				else if (seen.Add(item.Node))
				{
					pending.Push((item.Node, true));
					if (graph.TryGetValue(item.Node, out var children))
						foreach (int child in children)
							pending.Push((child, false));
				}
			}
		}
		return order;
	}
}
