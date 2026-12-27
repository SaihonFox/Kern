using Kern.Bytecode;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;

namespace Kern.Compiler.CodeGen;

public sealed partial class CodeGenerator
{
	/// <summary>
	/// Выражения справа вычисляются в исходном порядке. Общую часть пути копируем
	/// при первом обращении и записываем обратно один раз после последней замены.
	/// </summary>
	private void EmitWith(BoundWithExpression expression)
	{
		EmitExpression(expression.Target);
		int root = EmitWithClone();
		var slots = new Dictionary<BoundWithMember, int>(ReferenceEqualityComparer.Instance);
		var last = new Dictionary<BoundWithMember, BoundWithAssignment>(ReferenceEqualityComparer.Instance);
		foreach (var assignment in expression.Assignments)
			for (int i = 0; i < assignment.Path.Count - 1; i++)
				last[assignment.Path[i]] = assignment;

		foreach (var assignment in expression.Assignments)
		{
			var path = assignment.Path;
			int receiver = root;
			for (int i = 0; i < path.Count - 1; i++)
			{
				var member = path[i];
				if (!slots.TryGetValue(member, out int child))
				{
					Emit(OpCode.LoadLocal, receiver);
					if (member.Field is { } field)
						Emit(OpCode.LoadField, ClassFieldSlot(field));
					else
						EmitWithAccessor(member.Property!.Getter!, member, 1);
					child = EmitWithClone();
					slots.Add(member, child);
				}
				receiver = child;
			}

			Emit(OpCode.LoadLocal, receiver);
			EmitExpression(assignment.Value);
			EmitWithStore(path[^1]);
			for (int i = path.Count - 2; i >= 0 && ReferenceEquals(last[path[i]], assignment); i--)
			{
				Emit(OpCode.LoadLocal, i == 0 ? root : slots[path[i - 1]]);
				Emit(OpCode.LoadLocal, slots[path[i]]);
				EmitWithStore(path[i]);
			}
		}

		Emit(OpCode.LoadLocal, root);
	}

	private int EmitWithClone()
	{
		Emit(OpCode.CloneObject);
		int slot = AllocateLocalSlot();
		Emit(OpCode.StoreLocal, slot);
		return slot;
	}

	private void EmitWithStore(BoundWithMember member)
	{
		if (member.Field is { } field)
			Emit(OpCode.StoreField, ClassFieldSlot(field));
		else
			EmitWithAccessor(member.Property!.Setter!, member, 2);
		Emit(OpCode.Pop);
	}

	private void EmitWithAccessor(FunctionSymbol accessor, BoundWithMember member, int argumentCount)
	{
		bool isVirtual = accessor.IsOpen || accessor.IsOverride || accessor.IsAbstract;
		EmitCallTo(accessor, argumentCount, member.Span, isVirtual);
	}
}
