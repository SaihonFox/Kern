using Kern.Bytecode;

namespace Kern.Compiler.Optimization;

public static partial class ConstantFolder
{
	/// <summary>Изолированное вычисление скалярных выражений без запуска VM и нативных вызовов.</summary>
	private sealed class CallEvaluator(KbcModule module)
	{
		private sealed record Body(List<Instruction> Code, Dictionary<int, int> Labels);
		private readonly Dictionary<int, Body> _bodies = [];
		private int _remaining = 250_000;
		private int _steps;
		private int _characters = 1_000_000;

		public bool TryFold(List<Instruction> code, HashSet<int> targets, ref int index)
		{
			int[] call = code[index].Operands;
			int count = call[1];
			if (count < 0 || count > 64 || count > index || _remaining <= 0)
				return false;

			var args = new ConstantValue[count];
			int start = index;
			for (int i = count - 1; i >= 0; i--)
			{
				int end = start;
				while (start > 0 && ConstantValue.TryConversionTarget(code[start - 1].Op, out _))
					start--;
				if (--start < 0 || !TryReadConstant(module, code, start, out args[i], out int next) || next != end)
					return false;
			}
			_steps = 10_000;
			if (!CanFold(code, targets, start, index) || !Evaluate(call[0], args, 0, out var value))
				return false;
			Replace(module, code, start, index, value);
			index = Math.Max(0, start - 1);
			return true;
		}

		private bool Evaluate(int id, ConstantValue[] args, int depth, out ConstantValue result)
		{
			result = default;
			if (depth >= 64 || (uint)id >= module.FunctionPool.Count)
				return false;
			var fn = module.FunctionPool[id];
			const MemberFlags unsupported = MemberFlags.Native | MemberFlags.Async | MemberFlags.Memo
				| MemberFlags.Generator | MemberFlags.Lambda | MemberFlags.Ctor;
			if ((fn.Flags & unsupported) != 0 || fn.OwnerType >= 0 || fn.ParamCount != args.Length
				|| fn.LocalCount < args.Length || fn.LocalCount > 256 || fn.Code.Length > 8192
				|| fn.Attributes.Any(a => a.Name is "needs" or "no_inline" or "test"))
				return false;

			if (!_bodies.TryGetValue(id, out var body))
			{
				var code = Decode(fn);
				if (code is null)
					return false;
				var labels = new Dictionary<int, int>();
				for (int i = 0; i < code.Count; i++)
					labels.Add(code[i].OriginalOffsets[0], i);
				_bodies.Add(id, body = new Body(code, labels));
			}

			var locals = new ConstantValue?[fn.LocalCount];
			for (int i = 0; i < args.Length; i++)
				locals[i] = args[i];
			var stack = new Stack<ConstantValue>();
			int pc = 0;
			while (pc < body.Code.Count && --_steps >= 0 && --_remaining >= 0 && stack.Count <= 256)
			{
				var ins = body.Code[pc++];
				if (TryReadPush(module, ins, out var literal))
				{
					stack.Push(literal);
					continue;
				}

				int arg = ins.Operands.Length == 0 ? 0 : ins.Operands[0];
				switch (ins.Op)
				{
					case OpCode.Nop:
						break;
					case OpCode.LoadLocal:
						if ((uint)arg >= locals.Length || locals[arg] is not { } local) return false;
						stack.Push(local);
						break;
					case OpCode.StoreLocal:
						if ((uint)arg >= locals.Length || !stack.TryPop(out var stored)) return false;
						locals[arg] = stored;
						break;
					case OpCode.Pop:
						if (!stack.TryPop(out _)) return false;
						break;
					case OpCode.Dup:
						if (!stack.TryPeek(out var copy)) return false;
						stack.Push(copy);
						break;
					case OpCode.JmpIf:
					case OpCode.JmpIfNot:
						if (!stack.TryPop(out var cond) || cond.Kind != PrimKind.Bool) return false;
						if (cond.AsBool != (ins.Op == OpCode.JmpIf)) break;
						goto case OpCode.Jmp;
					case OpCode.Jmp:
						if (!body.Labels.TryGetValue(arg, out pc)) return false;
						break;
					case OpCode.Call:
					case OpCode.TailCall:
						int count = ins.Operands[1];
						if (count < 0 || count > 64 || count > stack.Count) return false;
						var inputs = new ConstantValue[count];
						for (int i = count - 1; i >= 0; i--)
							inputs[i] = stack.Pop();
						if (!Evaluate(arg, inputs, depth + 1, out var output)) return false;
						if (ins.Op == OpCode.TailCall)
						{
							result = output;
							return true;
						}
						stack.Push(output);
						break;
					case OpCode.Ret:
						return stack.Count == 1 && stack.TryPop(out result) && result.Kind != PrimKind.Void;
					default:
						if (!stack.TryPop(out var rhs)) return false;
						if (ConstantValue.TryConversionTarget(ins.Op, out var kind))
						{
							if (!ConstantValue.TryConvert(rhs, kind, out var converted)) return false;
							stack.Push(converted);
						}
						else if (TryUnary(ins.Op, rhs, out var unary))
							stack.Push(unary);
						else
						{
							if (!stack.TryPop(out var lhs)) return false;
							if (ins.Op == OpCode.Add && lhs.Text != null && rhs.Text != null
								&& (_characters -= lhs.Text.Length + rhs.Text.Length) < 0) return false;
							if (!TryBinary(ins.Op, lhs, rhs, out var binary)) return false;
							stack.Push(binary);
						}
						break;
				}
			}
			return false;
		}
	}
}
