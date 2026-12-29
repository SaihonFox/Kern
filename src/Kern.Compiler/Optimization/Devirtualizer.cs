using Kern.Bytecode;

namespace Kern.Compiler.Optimization;

/// <summary>Для замкнутого приложения: все таблицы методов и резервная цель дают одну функцию.</summary>
public static class Devirtualizer
{
	public static void Apply(KbcModule module)
	{
		Dictionary<(string, int), int> methods = [];
		foreach (var type in module.TypePool)
		foreach (int index in type.Methods)
		{
			var method = module.FunctionPool[index];
			if ((method.Flags & MemberFlags.Static) != 0)
				continue;
			var key = (method.Name, method.ParamCount);
			if (!methods.TryAdd(key, index) && methods[key] != index)
				methods[key] = -1;
		}

		foreach (var function in module.FunctionPool)
		{
			int[] code = function.Code;
			for (int pc = 0; pc < code.Length;)
			{
				var op = (OpCode)code[pc];
				if (op is OpCode.CallVirtual or OpCode.CallVirtualGeneric)
				{
					int index = code[pc + 1];
					var target = module.FunctionPool[index];
					if (methods.TryGetValue((target.Name, target.ParamCount), out int unique) && unique == index)
						code[pc] = (int)(op == OpCode.CallVirtual ? OpCode.Call : OpCode.CallGeneric);
				}
				pc += 1 + OpCodeInfo.OperandCount(op);
			}
		}
	}
}
