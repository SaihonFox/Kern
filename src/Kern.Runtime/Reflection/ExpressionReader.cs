using System.Globalization;
using Kern.Bytecode;

namespace Kern.Runtime.Reflection;

/// <summary>Читает байткод без исполнения. Переходы разбираются по границам инструкций, без обхода циклов.</summary>
internal sealed class ExpressionReader(KbcModule module, FunctionDef method)
{
	private readonly int[] _code = method.Code;
	private readonly Dictionary<int, int> _previous = [];

	public ExpressionNode Read()
	{
		for (int pc = 0; pc < _code.Length;)
		{
			int start = pc;
			pc += 1 + OpCodeInfo.OperandCount((OpCode)_code[start]);
			_previous[pc] = start;
		}
		return Range(0, _code.Length, 0) ?? Blocks();
	}

	private ExpressionNode? Range(int start, int end, int depth)
	{
		if (depth > 64) return null;
		var stack = new Stack<ExpressionNode>();
		var body = new List<ExpressionNode>();
		int statement = start;
		var boundaries = new Dictionary<int, int>();
		for (int pc = start; pc < end;)
		{
			if (stack.Count == 0) boundaries[pc] = body.Count;
			int offset = pc;
			int line = method.LineAt(offset) ?? 0;
			var op = (OpCode)_code[pc++];
			int operands = OpCodeInfo.OperandCount(op);
			int arg = operands != 0 ? _code[pc] : 0;
			long bits = operands == 2 ? (uint)arg | ((long)_code[pc + 1] << 32) : 0;
			int count = 0;
			string kind = "literal", value = op.ToString();
			bool output = true;
			switch (op)
			{
				case OpCode.Nop: continue;
				case OpCode.Ret:
					if (stack.Count != 1 || pc != end) return null;
					if (body.Count == 0 && depth == 0) return stack.Pop();
					body.Add(new("return", "", line, [stack.Pop()]));
					continue;
				case OpCode.Pop:
					if (!stack.TryPop(out var unused)) return null;
					body.Add(unused);
					statement = pc;
					continue;
				case OpCode.Dup:
					if (!stack.TryPeek(out var top)) return null;
					stack.Push(top);
					continue;
				case OpCode.Swap:
					if (!stack.TryPop(out var right) || !stack.TryPop(out var left)) return null;
					stack.Push(right);
					stack.Push(left);
					continue;
				case OpCode.JmpIfNot or OpCode.JmpIf:
				{
					pc += operands;
					if (!stack.TryPop(out var test)) return null;
					if (arg < offset && stack.Count == 0 && boundaries.TryGetValue(arg, out int first))
					{
						if (op == OpCode.JmpIfNot) test = new("unary", "Not", line, [test]);
						var loopBody = new ExpressionNode("block", "", method.LineAt(arg) ?? 0, [.. body.Skip(first)]);
						body.RemoveRange(first, body.Count - first);
						body.Add(new("loop", "do", line, [loopBody, test]));
						statement = pc;
						continue;
					}
					if (arg <= pc || arg > end || !_previous.TryGetValue(arg, out int jump) ||
						(OpCode)_code[jump] != OpCode.Jmp) return null;
					int target = _code[jump + 1];
					if (op == OpCode.JmpIf) test = new("unary", "Not", line, [test]);
					var then = Range(pc, jump, depth + 1);
					if (then is null) return null;
					if (target == statement && target <= offset && stack.Count == 0)
					{
						body.Add(new("loop", "while", line, [test, then]));
						pc = statement = arg;
						continue;
					}
					if (target <= arg || target > end) return null;
					var other = Range(arg, target, depth + 1);
					if (other is null) return null;
					stack.Push(new("if", "", line, [test, then, other]));
					pc = target;
					continue;
				}
				case OpCode.LoadLocal:
					kind = arg < method.ParamCount ? "parameter" : "local";
					value = LocalName(arg);
					break;
				case OpCode.StoreLocal:
					kind = "assign";
					value = LocalName(arg);
					count = 1;
					output = false;
					break;
				case OpCode.StoreStatic or OpCode.StoreField or OpCode.StoreCell or OpCode.StoreRef or OpCode.ListSet:
					kind = "assign";
					if (operands != 0) value += $" {arg}";
					count = op == OpCode.StoreStatic ? 1 : op == OpCode.ListSet ? 3 : 2;
					output = false;
					break;
				case OpCode.LoadStatic or OpCode.LoadCapture or OpCode.TypeOfSig or OpCode.TypeOfParam:
					kind = "load";
					value += $" {arg}";
					break;
				case OpCode.LoadField:
					kind = "field";
					value = arg.ToString(CultureInfo.InvariantCulture);
					count = 1;
					break;
				case OpCode.PushConst: value = module.ConstPool[arg].Describe(); break;
				case OpCode.PushI32: value = arg.ToString(CultureInfo.InvariantCulture); break;
				case OpCode.PushI64: value = bits.ToString(CultureInfo.InvariantCulture); break;
				case OpCode.PushF64: value = BitConverter.Int64BitsToDouble(bits).ToString("R", CultureInfo.InvariantCulture); break;
				case OpCode.PushTrue or OpCode.PushFalse or OpCode.PushNil or OpCode.PushNone or OpCode.PushVoid:
					value = op.ToString()[4..].ToLowerInvariant();
					break;
				case OpCode.Call or OpCode.CallVirtual or OpCode.CallBase or OpCode.CallGeneric or OpCode.CallVirtualGeneric or OpCode.TailCall:
					kind = op == OpCode.TailCall ? "tail_call" : "call";
					value = module.FunctionPool[arg].Name;
					count = _code[pc + 1];
					break;
				case OpCode.CallValue:
					kind = "call_value";
					count = arg + 1;
					break;
				case OpCode.MakeFunc or OpCode.MakeClosure:
					kind = "function";
					value = module.FunctionPool[arg].Name;
					if (op == OpCode.MakeClosure) count = _code[pc + 1];
					break;
				case OpCode.NewArray or OpCode.NewList or OpCode.NewDict or OpCode.NewTuple:
					kind = "collection";
					count = op switch
					{
						OpCode.NewTuple => module.TypeSigListPool[arg].Length,
						OpCode.NewDict => 0,
						_ => _code[pc + 1]
					};
					break;
				case OpCode.NewObject or OpCode.NewObjectGeneric:
					kind = "new";
					value = module.TypePool[arg].Name;
					break;
				case OpCode.Neg or OpCode.Not or OpCode.BitNot or OpCode.TypeOfValue or OpCode.LoadCell or OpCode.NewCell:
				case OpCode.Await or OpCode.LoadRef or OpCode.ListLen or OpCode.CopyUnit:
				case OpCode.TupleGet or OpCode.CastType or OpCode.TryCastType or OpCode.TryParseScalar or OpCode.GuardListElement or OpCode.IsType:
				case >= OpCode.ConvI8 and <= OpCode.ConvBool:
					kind = "unary";
					if (operands != 0) value += $" {arg}";
					count = 1;
					break;
				case >= OpCode.Add and <= OpCode.Mod:
				case >= OpCode.PercentAdd and <= OpCode.PercentDiv:
				case OpCode.Pow or OpCode.And or OpCode.Or or OpCode.RefEq or OpCode.RefNe:
				case OpCode.Shl or OpCode.Shr or OpCode.BitAnd or OpCode.BitOr or OpCode.BitXor:
				case OpCode.ListGet or OpCode.DictGet or OpCode.StrGet or OpCode.ListAppend or OpCode.ListAppendRange:
				case >= OpCode.Eq and <= OpCode.Ge:
					kind = "binary";
					count = 2;
					break;
				default: return null;
			}
			pc += operands;
			if ((uint)count > stack.Count) return null;
			var children = new ExpressionNode[count];
			for (int i = count - 1; i >= 0; i--) children[i] = stack.Pop();
			var node = new ExpressionNode(kind, value, line, children);
			if (output)
				stack.Push(node);
			else
			{
				body.Add(node);
				statement = pc;
			}
		}

		if (stack.Count > 1) return null;
		if (stack.Count == 1) body.Add(stack.Pop());
		return body.Count == 1 ? body[0] : new("block", "", method.LineAt(start) ?? 0, [.. body]);
	}

	private string LocalName(int slot) => slot < method.LocalNames.Count && method.LocalNames[slot].Length > 0
		? method.LocalNames[slot] : slot < method.ParamCount ? $"arg{slot}" : $"local{slot}";

	// Например, оптимизатор может объединить концы нескольких ветвей. Не теряем эти переходы.
	private ExpressionNode Blocks()
	{
		var leaders = new SortedSet<int> { 0, _code.Length };
		foreach (var (next, offset) in _previous)
		{
			var op = (OpCode)_code[offset];
			if (OpCodeInfo.IsJump(op))
			{
				leaders.Add(_code[offset + 1]);
				leaders.Add(next);
			}
			if (op is OpCode.Ret or OpCode.TailCall or OpCode.MatchFail or OpCode.Stop) leaders.Add(next);
		}
		var groups = new List<ExpressionNode>();
		int start = 0;
		foreach (int end in leaders.Skip(1))
		{
			var body = new List<ExpressionNode>();
			for (int pc = start; pc < end;)
			{
				int line = method.LineAt(pc) ?? 0;
				var op = (OpCode)_code[pc++];
				int operands = OpCodeInfo.OperandCount(op);
				string value = string.Join(" ", _code.AsSpan(pc, operands).ToArray());
				string kind = op switch
				{
					OpCode.Jmp or OpCode.JmpIf or OpCode.JmpIfNot when _code[pc] < pc => "back_edge",
					OpCode.Jmp => "jump",
					OpCode.JmpIf or OpCode.JmpIfNot => "branch",
					_ => "instruction"
				};
				body.Add(new(kind, operands == 0 ? op.ToString() : $"{op} {value}", line, []));
				pc += operands;
			}
			groups.Add(new("block", start.ToString(CultureInfo.InvariantCulture), method.LineAt(start) ?? 0, [.. body]));
			start = end;
		}
		return new("control_flow", "", method.LineAt(0) ?? 0, [.. groups]);
	}
}
