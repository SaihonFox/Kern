using Kern.Bytecode;

namespace Kern.Compiler.Optimization;

public static partial class PeepholeOptimizer
{
	/// <summary>Значения и последние записи действительны только в пределах базового блока.</summary>
	private static void OptimizeLocals(List<Instruction> code)
	{
		HashSet<int> protectedSlots = [];
		HashSet<int> targets = [];
		bool forwardOnly = true;
		foreach (var i in code)
		{
			if (i.Op is OpCode.RefLocal or OpCode.SaveSp or OpCode.RestoreSp)
				protectedSlots.Add(i.Operands[0]);
			if (OpCodeInfo.IsJump(i.Op))
			{
				targets.Add(i.Operands[0]);
				forwardOnly &= i.Operands[0] > i.Start;
			}
		}

		Dictionary<int, Instruction> literals = [];
		Dictionary<int, Instruction> pending = [];
		Dictionary<int, int> stores = [];
		Dictionary<int, List<Instruction>> reads = [];
		Instruction? previous = null;
		foreach (var i in code)
		{
			if (targets.Contains(i.Start) || previous is null || OpCodeInfo.IsJump(previous.Op) ||
				previous.Op is OpCode.Ret or OpCode.TailCall or OpCode.Stop)
			{
				pending.Clear();
				literals.Clear();
				previous = null;
			}

			if (i.Op is OpCode.StoreLocal or OpCode.LoadLocal && !protectedSlots.Contains(i.Operands[0]))
			{
				int slot = i.Operands[0];
				if (i.Op == OpCode.StoreLocal)
				{
					stores[slot] = stores.GetValueOrDefault(slot) + 1;
					if (pending.TryGetValue(slot, out var dead))
						DiscardStore(dead);
					pending[slot] = i;
					if (previous?.Op is OpCode.PushI32 or OpCode.PushI64 or OpCode.PushF64 or
						OpCode.PushTrue or OpCode.PushFalse or OpCode.PushNil or OpCode.PushNone)
						literals[slot] = previous;
					else
						literals.Remove(slot);
				}
				else if (literals.TryGetValue(slot, out var literal))
				{
					i.Op = literal.Op;
					i.Operands = literal.Operands;
				}
				else
				{
					pending.Remove(slot);
					if (!reads.TryGetValue(slot, out var uses))
						reads[slot] = uses = [];
					uses.Add(i);
				}
			}
			previous = i;
		}

		// Единственный потребитель пустой коллекции в ациклической функции.
		// Вход через начало функции гарантирует, что запись доминирует над чтением.
		bool entry = true;
		for (int index = 0; index < code.Count; index++)
		{
			var store = code[index];
			entry &= !targets.Contains(store.Start) && !OpCodeInfo.IsJump(store.Op) &&
				store.Op is not (OpCode.Ret or OpCode.Stop or OpCode.TailCall);
			if (store.Op != OpCode.StoreLocal || protectedSlots.Contains(store.Operands[0]))
				continue;
			int slot = store.Operands[0];
			if (!reads.TryGetValue(slot, out var uses))
			{
				DiscardStore(store);
				continue;
			}
			if (!entry || !forwardOnly || index == 0 || stores[slot] != 1 || uses.Count != 1 ||
				uses[0].Start <= store.Start)
				continue;
			var allocation = code[index - 1];
			if (allocation.Op is not (OpCode.NewList or OpCode.NewArray) || allocation.Operands[1] != 0)
				continue;
			uses[0].Op = allocation.Op;
			uses[0].Operands = allocation.Operands;
			allocation.Removed = store.Removed = true;
		}
	}

	private static void DiscardStore(Instruction store)
	{
		// Сохраняем побочные эффекты правой части.
		store.Op = OpCode.Pop;
		store.Operands = [];
	}
}
