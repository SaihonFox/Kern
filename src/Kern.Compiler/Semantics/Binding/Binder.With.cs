using Kern.Compiler.Lexing;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private sealed class WithBranch(BoundWithMember member, bool leaf)
	{
		public BoundWithMember Member { get; } = member;
		public bool IsLeaf { get; } = leaf;
		public Dictionary<string, WithBranch> Children { get; } = new(StringComparer.Ordinal);
	}

	private BoundExpression BindWith(WithExpression expression)
	{
		BoundExpression target = BindExpression(expression.Target);
		if (target.Type is ErrorType || !CheckWithTarget(target.Type, expression.Target.Span))
			return new BoundErrorExpression(expression.Span);

		var root = new Dictionary<string, WithBranch>(StringComparer.Ordinal);
		var assignments = new List<BoundWithAssignment>();
		foreach (WithAssignmentNode assignment in expression.Assignments)
		{
			var path = new List<BoundWithMember>();
			var children = root;
			var receiver = target.Type;
			foreach (Token name in assignment.Path)
			{
				bool leaf = path.Count + 1 == assignment.Path.Count;
				if (!children.TryGetValue(name.Text, out var branch))
				{
					var member = BindWithMember(receiver, name, leaf);
					if (member is null || (!leaf && !CheckWithTarget(member.Type, name.Span)))
						break;
					branch = new WithBranch(member, leaf);
					children.Add(name.Text, branch);
				}
				else if (leaf || branch.IsLeaf)
				{
					Report("KRN2106", $"поле '{name.Text}' указано в with несколько раз", name.Span);
					break;
				}

				path.Add(branch.Member);
				receiver = branch.Member.Type;
				children = branch.Children;
			}

			if (path.Count != assignment.Path.Count)
				continue;
			BoundExpression value = BindExpression(assignment.Value, receiver);
			if (value.Type is not ErrorType)
				assignments.Add(new BoundWithAssignment(path, assignment.Path, Convert(value, receiver, assignment.Value.Span)));
		}

		return new BoundWithExpression(target, assignments, expression.Span);
	}

	private bool CheckWithTarget(KernType type, TextSpan span)
	{
		if (type is UnitType { IsImmutable: true })
		{
			Report("KRN2101", "with нельзя применять к unit!: значение неизменяемо", span);
			return false;
		}
		if (OwnerOf(type) is not null)
			return true;
		Report("KRN2101", $"with требует unit или type, получено '{type}'", span);
		return false;
	}

	private BoundWithMember? BindWithMember(KernType receiver, Token name, bool leaf)
	{
		var owner = OwnerOf(receiver)!;
		var arguments = TypeArgumentsMap(receiver);
		FieldSymbol? field = owner.Members.FindField(name.Text);
		if (field is not null)
		{
			if (!field.IsStatic)
				return new BoundWithMember(field, null, Substitute(field.Type, arguments), name.Span);
			Report("KRN2101", $"поле '{name.Text}' статическое: with заменяет только поля экземпляра", name.Span);
			return null;
		}

		PropertySymbol? property = owner.Members.FindProperty(name.Text);
		if (property is null)
			Report("KRN2101", $"у типа '{owner.Name}' нет поля '{name.Text}'", name.Span);
		else if (property.IsStatic)
			Report("KRN2101", $"свойство '{name.Text}' статическое: with заменяет только члены экземпляра", name.Span);
		else if (!property.CanWrite)
			Report("KRN2105", $"свойство '{name.Text}' только для чтения: в with нужен set", name.Span);
		else if (!leaf && !property.CanRead)
			Report("KRN2105", $"для вложенного обновления свойства '{name.Text}' нужен get", name.Span);
		else
			return new BoundWithMember(property.BackingField, property, Substitute(property.Type, arguments), name.Span);
		return null;
	}
}
