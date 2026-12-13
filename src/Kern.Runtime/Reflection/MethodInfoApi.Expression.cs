using System.Globalization;
using Kern.Binding.Attributes;
using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Reflection;

[KernType("expression_node")]
public sealed record ExpressionNode(string Kind, string Value, int Line, ExpressionNode[] Children);

[KernType("expression_node")]
public static class ExpressionMembers
{
	[KernProperty] public static string Kind(KNativeBox self) => ((ExpressionNode)self.Value).Kind;
	[KernProperty] public static string Value(KNativeBox self) => ((ExpressionNode)self.Value).Value;
	[KernProperty] public static int Line(KNativeBox self) => ((ExpressionNode)self.Value).Line;

	[KernProperty, KernReturn("list<expression_node>")]
	public static KValue Children(KNativeBox self) => KValue.Obj(new KList(null,
		((ExpressionNode)self.Value).Children.Select(node => KValue.Obj(new KNativeBox(node)))));
}

public static partial class MethodInfoApi
{
	[KernProperty] public static string SourceFile(KNativeBox self) => Require(self).Method?.SourceFile ?? "";
	[KernProperty] public static int SourceLine(KNativeBox self) => Require(self).Method?.LineTable.FirstOrDefault().Line ?? 0;

	/// <summary>Дерево одного выражения после оптимизации. При ветвлениях и побочных эффектах возвращает nil.</summary>
	[KernProperty, KernReturn("expression_node?")]
	public static KValue Expression(Interpreter interpreter, KNativeBox self)
	{
		var method = Require(self).Method;
		if (method == null || method.IsNative || method.Code.Length > 8192) return KValue.Nil;
		var stack = new Stack<ExpressionNode>();
		int[] code = method.Code;
		for (int pc = 0; pc < code.Length;)
		{
			int line = method.LineAt(pc) ?? 0;
			var op = (OpCode)code[pc++];
			int operands = OpCodeInfo.OperandCount(op);
			int arg = operands != 0 ? code[pc] : 0;
			long bits = operands == 2 ? (uint)arg | ((long)code[pc + 1] << 32) : 0;
			int count = 0;
			string kind = "literal", value = op.ToString();
			switch (op)
			{
				case OpCode.Nop: continue;
				case OpCode.Ret:
					return stack.Count == 1 && pc == code.Length ? KValue.Obj(new KNativeBox(stack.Pop())) : KValue.Nil;
				case OpCode.LoadLocal when arg < method.ParamCount:
					kind = "parameter";
					value = arg < method.LocalNames.Count && method.LocalNames[arg].Length > 0
						? method.LocalNames[arg] : $"arg{arg}";
					break;
				case OpCode.LoadField:
					kind = "field";
					value = arg.ToString(CultureInfo.InvariantCulture);
					count = 1;
					break;
				case OpCode.PushConst: value = interpreter.Module.ConstPool[arg].Describe(); break;
				case OpCode.PushI32: value = arg.ToString(CultureInfo.InvariantCulture); break;
				case OpCode.PushI64: value = bits.ToString(CultureInfo.InvariantCulture); break;
				case OpCode.PushF64: value = BitConverter.Int64BitsToDouble(bits).ToString("R", CultureInfo.InvariantCulture); break;
				case OpCode.PushTrue or OpCode.PushFalse or OpCode.PushNil or OpCode.PushNone:
					value = op.ToString()[4..].ToLowerInvariant();
					break;
				case OpCode.Call:
					kind = "call";
					value = interpreter.Module.FunctionPool[arg].Name;
					count = code[pc + 1];
					break;
				case OpCode.Neg or OpCode.Not or OpCode.BitNot:
				case >= OpCode.ConvI8 and <= OpCode.ConvBool:
					kind = "unary";
					count = 1;
					break;
				case >= OpCode.Add and <= OpCode.Mod:
				case OpCode.Pow or OpCode.And or OpCode.Or:
				case >= OpCode.Eq and <= OpCode.Ge:
					kind = "binary";
					count = 2;
					break;
				default: return KValue.Nil;
			}
			pc += operands;
			if ((uint)count > stack.Count) return KValue.Nil;
			var children = new ExpressionNode[count];
			for (int i = count - 1; i >= 0; i--) children[i] = stack.Pop();
			stack.Push(new(kind, value, line, children));
		}
		return KValue.Nil;
	}
}
