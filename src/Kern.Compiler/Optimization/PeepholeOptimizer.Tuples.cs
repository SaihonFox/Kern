using Kern.Bytecode;

namespace Kern.Compiler.Optimization;

public static partial class PeepholeOptimizer
{
	// Анализируем все обращения к слоту. Разрешены только проекции неизменяемого кортежа.
	// Результаты вычислений уже на стеке, поэтому сохраняются порядок и побочные эффекты.
	private static void ReplaceTuples(KbcModule module, FunctionDef function, List<Instruction> code)
	{
		if (!code.Any(i => i.Op == OpCode.NewTuple))
			return;
		var targets = code.Where(i => OpCodeInfo.IsJump(i.Op)).Select(i => i.Operands[0]).ToHashSet();
		Dictionary<int, List<int>> uses = [];
		for (int i = 0; i < code.Count; i++)
		{
			if (code[i].Op is not (OpCode.LoadLocal or OpCode.StoreLocal or OpCode.RefLocal or
				OpCode.SaveSp or OpCode.RestoreSp))
				continue;
			int slot = code[i].Operands[0];
			if (!uses.TryGetValue(slot, out var list))
				uses.Add(slot, list = []);
			list.Add(i);
		}

		for (int i = 0; i + 1 < code.Count; i++)
		{
			var create = code[i];
			var store = code[i + 1];
			if (create.Op != OpCode.NewTuple || store.Op != OpCode.StoreLocal || targets.Contains(store.Start))
				continue;
			var slot = store.Operands[0];
			var refs = uses[slot];
			int count = module.TypeSigListPool[create.Operands[0]].Length;
			if (count is < 2 or > 16 || slot < function.ParamCount || refs[0] != i + 1 ||
				function.LocalCount > 65535 - count)
				continue;
			bool Projection(int j) => code[j].Op == OpCode.LoadLocal && j + 1 < code.Count &&
				code[j + 1].Op == OpCode.TupleGet && !targets.Contains(code[j + 1].Start) &&
				(uint)code[j + 1].Operands[0] < count;
			if (!refs.Skip(1).All(Projection))
				continue;

			int first = function.LocalCount;
			function.LocalCount += count;
			foreach (int j in refs.Skip(1))
			{
				code[j].Operands = [first + code[j + 1].Operands[0]];
				code[j + 1].Op = OpCode.Nop;
				code[j + 1].Operands = [];
			}
			create.Op = OpCode.StoreLocal;
			create.Operands = [first + count - 1];
			store.Operands = [first];
			// Дополнительные записи получат уникальные служебные адреса при развёртке.
			create.ExtraStores = count - 2;
		}

		if (!code.Any(i => i.ExtraStores > 0))
			return;
		List<Instruction> expanded = [];
		int offset = -1;
		foreach (var item in code)
		{
			expanded.Add(item);
			for (int n = 1; n <= item.ExtraStores; n++)
				expanded.Add(new Instruction(offset--, OpCode.StoreLocal, [item.Operands[0] - n]));
		}
		code.Clear();
		code.AddRange(expanded);
	}
}
