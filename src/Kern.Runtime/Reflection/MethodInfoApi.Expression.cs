using Kern.Binding.Attributes;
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

	/// <summary>Дерево выражений после оптимизации. Для нестандартных переходов сохраняется граф блоков.</summary>
	[KernProperty, KernReturn("expression_node?")]
	public static KValue Expression(Interpreter interpreter, KNativeBox self)
	{
		var method = Require(self).Method;
		if (method == null || method.IsNative || method.Code.Length is 0 or > 8192) return KValue.Nil;
		var reader = new ExpressionReader(interpreter.Module, method);
		return KValue.Obj(new KNativeBox(reader.Read()));
	}
}
