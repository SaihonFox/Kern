using Kern.Compiler.Semantics.Binding.Flow;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private BoundStatement BindConditionalStore(AssignmentStatement assignment)
	{
		var statements = new List<BoundStatement>();
		ExpressionNode Save(ExpressionNode expression)
		{
			var value = BindExpression(expression);
			var local = DeclareLocal($"#store{_nextSlot}", value.Type, false, expression.Span);
			DeclareFlow(local, true, value.Type);
			statements.Add(new BoundLocalDeclaration(local.Name, local.Slot, value.Type, value, false, expression.Span));
			return new IdentifierExpression(local.Name, expression.Span);
		}

		// И чтение, и запись используют одни и те же вычисленные адрес и индексы.
		ExpressionNode target = assignment.Target;
		switch (target)
		{
			case IdentifierExpression:
				break;
			case MemberAccessExpression { IsConditional: false } member:
				if (member.Target is not (SelfExpression or IdentifierExpression))
					target = member with { Target = Save(member.Target) };
				else if (member.Target is IdentifierExpression id && _scope.Lookup(id.Name) is not null)
					target = member with { Target = Save(id) };
				break;
			case IndexExpression { Safe: false } index:
				target = index with { Target = Save(index.Target), Arguments = index.Arguments.Select(Save).ToArray() };
				break;
			default:
				Report("KRN2106", "Для ?:= нужна доступная для чтения и записи цель", target.Span);
				return new BoundBlock([], null, true, assignment.Span);
		}

		var current = target is IdentifierExpression ? BindAllowingNone(target) : BindExpression(target);
		var entry = _flow.Clone();
		var store = BindAssignment(new AssignmentStatement(target, "=", assignment.Value, assignment.Span));
		_flow = FlowState.Join(entry, _flow);
		if (current is BoundVariableExpression local)
			_flow.MarkAssigned(local.Slot);
		statements.Add(new BoundConditionalStore(current, store, assignment.Span));
		return new BoundBlock(statements, null, true, assignment.Span);
	}
}
