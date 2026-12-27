using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private sealed class LintFacts(LintFacts? parent = null)
	{
		public string? FindName(string key) => Names.GetValueOrDefault(key) ?? parent?.FindName(key);
		public Dictionary<int, int> Lengths { get; } = [];
		public Dictionary<string, string> Names { get; } = new(StringComparer.Ordinal);
		public Dictionary<LintCalculation, TextSpan> Computations { get; } = [];
	}

	private LintFacts? _facts;

	private int? LintLength(BoundExpression expression) => expression switch
	{
		BoundCollectionLiteral list when list.Items.All(i => !i.IsSpread && i.Condition is null) => list.Items.Count,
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
			if (LintLength(init) is int length)
				facts.Lengths[local.Slot] = length;
			if (LintIsNil(init))
				_flow.MarkNil(local.Slot);

			LintCalculationRepeat(init, facts);
			return;
		}
		if (statement is BoundAssignment write && syntax is AssignmentStatement { Operator: "=" } assignment)
		{
			(_lintStores ??= new(ReferenceEqualityComparer.Instance))[write] = assignment.Target.Span;
			facts.Lengths.Remove(write.Slot);
			facts.Computations.Clear();
			if (LintIsNil(write.Value))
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
		facts.Lengths.Clear();
		facts.Computations.Clear();
	}

	private void LintName(string name, TextSpan span, LintFacts facts)
	{
		const string similar = "аеорсухіјѕАВЕКМНОРСТХІԁԛԝһӏҮΖΑΒΕΗΙΚΜΝΟΡΤΥΧοραχιϲν";
		const string latin = "aeopcyxijsABEKMHOPCTXIdqwhlYZABEHIKMNOPTYXopaxicv";
		string key = string.Concat(name.Select(c =>
		{
			if (c is >= 'Ａ' and <= 'Ｚ' or >= 'ａ' and <= 'ｚ' or >= '０' and <= '９')
				return (char)(c - 0xFEE0);
			int i = similar.IndexOf(c);
			return i >= 0 ? latin[i] : c;
		}));
		var original = facts.FindName(key);
		facts.Names.TryAdd(key, name);
		if (original is null || original == name)
			return;
		int index = 0;
		while (index < name.Length && name[index] == original[index])
			index++;
		if (index < name.Length)
			LintWarning("KRN2610", $"Имя '{name}' похоже на '{original}': U+{(int)name[index]:X4} вместо U+{(int)original[index]:X4}.", new TextSpan(span.Start + index, 1));
	}
}
