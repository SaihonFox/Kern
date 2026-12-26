using Kern.Bytecode;
using Kern.Vm.Values;

namespace Kern.Vm.Execution;

public sealed partial class Interpreter
{
	private static void ExecuteDictionary(OpCode op, ref OperandStack stack)
	{
		var value = op == OpCode.DictSet ? stack.Pop() : KValue.None;
		var key = op is OpCode.DictClone or OpCode.DictEmpty ? KValue.None : stack.Pop();
		var receiver = stack.Pop();
		if (receiver.Ref is not KDict dict)
			throw new KernPanic($"{op}: ожидался dict, получено {receiver.TypeName}");
		switch (op)
		{
			case OpCode.DictClone:
				stack.Push(KValue.Obj(dict.Clone()));
				break;
			case OpCode.DictEmpty:
				stack.Push(KValue.Bool(dict.Count == 0));
				break;
			case OpCode.DictTake:
				if (dict.TryGet(key, out var found))
				{
					dict.Remove(key);
					stack.Push(found);
				}
				else
					stack.Push(KValue.None);
				break;
			case OpCode.DictMerge:
				if (key.Ref is not KDict source)
					throw new KernPanic("Для распаковки требуется dict");
				foreach (var pair in source.Items)
					dict.Set(pair.Key, pair.Value);
				stack.Push(receiver);
				break;
			case OpCode.DictSet:
				dict.Set(key, value);
				stack.Push(receiver);
				break;
			case OpCode.DictGet:
				stack.Push(dict.Get(key));
				break;
		}
	}
}
