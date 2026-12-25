using System.Numerics;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Semantics.Types.Conversions;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private sealed class LintFacts
	{
		public Dictionary<int, int> Lengths { get; } = [];
		public Dictionary<int, TextSpan> Writes { get; } = [];
		public Dictionary<string, string> Names { get; } = new(StringComparer.Ordinal);
		public Dictionary<int, int> Aliases { get; } = [];
		public HashSet<string> Computations { get; } = new(StringComparer.Ordinal);
		public int Root(int slot) => Aliases.GetValueOrDefault(slot, slot);
	}

	private LintFacts? _facts;

	private int? LintLength(BoundExpression expression) => expression switch
	{
		BoundCollectionLiteral list when list.Items.All(i => !i.IsSpread) => list.Items.Count,
		BoundLiteralExpression { Value: string text } => text.Length,
		BoundVariableExpression local when _facts is not null && _facts.Lengths.TryGetValue(local.Slot, out var length) => length,
		_ => null
	};

	private void LintStatement(StatementNode syntax, BoundStatement statement)
	{
		if (_facts is not { } facts)
			return;
		if (syntax is LocalDeclarationStatement declaration && declaration.NameSpan is { } span)
			LintName(declaration.Name, span, facts);

		if (statement is BoundLocalDeclaration { DeclaredBindings.Count: 0 } local)
		{
			if (local.Initializer is not { } init)
				return;
			if (init is BoundVariableExpression source && source.Type is BuiltinGenericType)
				facts.Aliases[local.Slot] = facts.Root(source.Slot);
			if (LintLength(init) is int length)
				facts.Lengths[local.Slot] = length;
			if (UnwrapRangeBound(init) is BoundNilExpression)
				_flow.MarkNil(local.Slot);
			if (init is BoundLiteralExpression or BoundVariableExpression)
				facts.Writes[local.Slot] = local.Span;
			if (init is BoundBinaryExpression { Operator: "**", Left: BoundVariableExpression left, Right: var right }
				&& LintConstant(right) is BigInteger power && left.Type is PrimitiveType)
			{
				if (!facts.Computations.Add($"{left.Slot}**{power}"))
					LintWarning("KRN2611", $"Повторное возведение '{left.Name}' в ту же степень. Можно использовать предыдущий результат.", init.Span);
			}
			return;
		}
		if (statement is BoundAssignment write && syntax is AssignmentStatement { Operator: "=" })
		{
			if (facts.Writes.Remove(write.Slot, out var previous))
				LintWarning("KRN2609", $"Значение '{write.Name}' перезаписывается до чтения.", previous);
			if (write.Value is BoundLiteralExpression or BoundVariableExpression)
				facts.Writes[write.Slot] = write.Span;
			facts.Lengths.Remove(write.Slot);
			facts.Aliases.Clear();
			facts.Computations.Clear();
			if (UnwrapRangeBound(write.Value) is BoundNilExpression)
				_flow.MarkNil(write.Slot);
			if (LintLength(write.Value) is int size)
				facts.Lengths[write.Slot] = size;
			return;
		}
		InvalidateLintFacts();
	}

	private void InvalidateLintFacts()
	{
		if (_facts is not { } facts)
			return;
		facts.Writes.Clear();
		facts.Lengths.Clear();
		facts.Computations.Clear();
		facts.Aliases.Clear();
	}

	private void LintName(string name, TextSpan span, LintFacts facts)
	{
		const string cyrillic = "аеорсухіјѕАВЕКМНОРСТХІ";
		const string latin = "aeopcyxijsABEKMHOPCTXI";
		string key = string.Concat(name.Select(c =>
		{
			int i = cyrillic.IndexOf(c);
			return i >= 0 ? latin[i] : c;
		}));
		if (facts.Names.TryAdd(key, name) || facts.Names[key] == name)
			return;
		var original = facts.Names[key];
		int index = 0;
		while (index < name.Length && name[index] == original[index])
			index++;
		if (index < name.Length)
			LintWarning("KRN2610", $"Имя '{name}' похоже на '{original}': U+{(int)name[index]:X4} вместо U+{(int)original[index]:X4}.", new TextSpan(span.Start + index, 1));
	}
}
