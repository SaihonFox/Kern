using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;

namespace Kern.Lib.Transpile.Core;

public abstract partial class Lowerer
{
	private string? PatternCondition(BoundPattern pattern, string subject, List<PatternBinding> bindings, KernType? subjectType = null)
	{
		switch (pattern)
		{
			case BoundWildcardPattern:
				return null;
			case BoundBindingPattern bindingPattern:
				bindings.Add(new PatternBinding(
					bindingPattern.Name, bindingPattern.Slot, bindingPattern.Type, subject, false));
				return null;
			case BoundLiteralPattern literal:
				return $"{subject} == {StripParens(Value(literal.Value))}";
			case BoundRangePattern range:
			{
				string start = StripParens(Value(range.Start));
				string end = StripParens(Value(range.End));
				string endOperator = range.Inclusive ? "<=" : "<";
				string Compare(string value) => $"({value} >= {start} && {value} {endOperator} {end})";
				return range.RequiresTypeTest ? GuardedPatternCondition(subject, range.Type, Compare) : Compare(subject);
			}
			case BoundOrPattern orPattern:
			{
				var parts = new List<string>();
				foreach (BoundPattern alternative in orPattern.Alternatives)
				{
					string? condition = PatternCondition(alternative, subject, bindings, subjectType);
					parts.Add(condition ?? "true");
				}

				return "(" + string.Join(" || ", parts) + ")";
			}
			case BoundNilPattern:
				return $"{subject} == null";
			case BoundTypePattern typePattern:
			{
				string condition = IsType(subject, typePattern.Type, false);
				if (typePattern.Binding is not null)
					PatternCondition(typePattern.Binding, Cast(subject, typePattern.Type), bindings);
				return condition;
			}
			case BoundListPattern listPattern:
				return ListPatternCondition(listPattern, subject, bindings);
			case BoundTuplePattern tuple:
			{
				var conditions = new List<string>();
				for (int index = 0; index < tuple.Items.Count; index++)
				{
					string item = TupleItemText(subject, index, tuple.Items.Count);
					if (PatternCondition(tuple.Items[index], item, bindings, (subjectType as TupleType)?.Elements[index].Type) is { } condition)
						conditions.Add(condition);
				}
				return conditions.Count == 0 ? null : string.Join(" && ", conditions);
			}
			case BoundConstructorPattern constructor:
				return ConstructorPatternCondition(constructor, subject, bindings, subjectType);
			case BoundStructuralPattern structural:
				return StructuralPatternCondition(structural, subject, bindings, subjectType);
			case BoundGuardPattern guard:
				return StripParens(Value(guard.Condition));
			case BoundUnsupportedPattern:
				return null;
			default:
				Warnings.Add($"паттерн {pattern.GetType().Name} не поддержан");
				return null;
		}
	}

	private string? ListPatternCondition(BoundListPattern pattern, string subject, List<PatternBinding> bindings)
	{
		var conditions = new List<string>();
		int count = pattern.Items.Count;
		if (pattern.HasRest)
			conditions.Add($"{LenText(subject)} >= {count}");
		else
			conditions.Add($"{LenText(subject)} == {count}");

		for (var index = 0; index < count; index++)
		{
			BoundPattern item = pattern.Items[index];
			bool afterRest = pattern.HasRest && index >= pattern.ItemsBeforeRest;
			string element = afterRest
				? $"{subject}[{LenText(subject)} - {count - index}]"
				: $"{subject}[{index}]";
			string? condition = PatternCondition(item, element, bindings, pattern.ElementType);
			if (condition is not null)
				conditions.Add(condition);
		}

		if (pattern.HasRest && pattern.Rest is { } rest)
		{
			int tail = count - pattern.ItemsBeforeRest;
			string slice = RestSlice(
				subject,
				pattern.ItemsBeforeRest.ToString(),
				$"{LenText(subject)} - {tail}",
				false);
			bindings.Add(new PatternBinding(rest.Name, rest.Slot, rest.Type, Cast(slice, rest.Type), false));
		}

		return string.Join(" && ", conditions);
	}

	private string? ConstructorPatternCondition(BoundConstructorPattern pattern, string subject, List<PatternBinding> bindings, KernType? subjectType)
	{
		if (pattern.Type is UnitType unit && ResultTypes.IsResultVariant(unit.Symbol))
		{
			bool ok = unit.Symbol.Name == ResultTypes.OkName;
			var conditions = new List<string> { ResultIsOk(subject, ok) };
			if (pattern.Fields.Count > 0)
			{
				string payload = ok ? ResultValue(subject) : ResultError(subject);
				string? inner = PatternCondition(pattern.Fields[0].Pattern, payload, bindings);
				if (inner is not null)
					conditions.Add(inner);
			}

			return string.Join(" && ", conditions);
		}

		return FieldPatternCondition(pattern.Type, pattern.Fields, subject, bindings, subjectType);
	}

	private string? StructuralPatternCondition(
		BoundStructuralPattern pattern, string subject, List<PatternBinding> bindings, KernType? subjectType) =>
		FieldPatternCondition(pattern.Type, pattern.Fields, subject, bindings, subjectType);

	private string? FieldPatternCondition(
		KernType patternType, IReadOnlyList<BoundFieldPattern> fields,
		string subject, List<PatternBinding> bindings, KernType? subjectType)
	{
		var parts = new List<string>();
		if (patternType is not UnitType || !patternType.Equals(subjectType))
		{
			parts.Add(IsType(subject, patternType, false));
			subject = Cast(subject, patternType);
		}

		foreach (BoundFieldPattern field in fields)
		{
			string? condition = PatternCondition(
				field.Pattern, $"{subject}.{MemberName(field.Name)}", bindings, field.Type);
			if (condition is not null)
				parts.Add(condition);
		}

		return parts.Count == 0 ? null : string.Join(" && ", parts);
	}

	private void EmitBindings(IEnumerable<PatternBinding> bindings)
	{
		foreach (PatternBinding binding in bindings)
		{
			if (binding.Assign)
			{
				W.Line($"{NameOfSlot(binding.Slot, binding.Name)} = {StripParens(binding.Expression)}{End}");
				continue;
			}

			DeclareLocal(NameOfSlot(binding.Slot, binding.Name), binding.Type, StripParens(binding.Expression), true);
		}
	}

	// ------------------------------------------------------------------ match / loop

	private void MatchControl(BoundMatchExpression match, Dest dest)
	{
		if (match.Target is not null && match.Arms.Any(arm =>
			arm.Bindings.Count > 0 && (arm.Guard is not null || arm.Pattern is BoundOrPattern)))
		{
			MatchWithBindings(match, dest);
			return;
		}

		string subject = match.Target is null
			? "true"
			: HoistIfNeeded(Value(match.Target), match.Target.Type);
		bool opened = false;
		bool exhaustive = false;
		foreach (BoundMatchArm arm in match.Arms)
		{
			string? guard = arm.Guard is null ? null : StripParens(Value(arm.Guard));

			var bindings = new List<PatternBinding>();
			string? condition = match.Target is null ? null : PatternCondition(arm.Pattern, subject, bindings, match.Target.Type);
			string? full = CombineCondition(condition, guard);

			if (full is null)
			{
				if (opened)
					W.CloseOpen("else");
				else
					W.Open("");
				opened = true;
				EmitBindings(bindings);
				WithResultHint(match.Type, () => Control(arm.Body, dest));
				exhaustive = true;
				break;
			}

			string head = $"if ({full})";
			if (opened)
				W.CloseOpen("else " + head);
			else
				W.Open(head);
			opened = true;
			EmitBindings(bindings);
			WithResultHint(match.Type, () => Control(arm.Body, dest));
		}

		if (!opened)
			return;
		if (!exhaustive && dest.Kind != DestKind.Discard)
		{
			W.CloseOpen("else");
			W.Line(ThrowText("match: ни одна ветвь не совпала") + End);
		}

		W.Close();
	}

	// Guard проверяется один раз после первого совпавшего варианта.
	private void MatchWithBindings(BoundMatchExpression match, Dest dest)
	{
		var target = match.Target!;
		string subject = Temp("subject");
		DeclareLocal(subject, target.Type, StripParens(Value(target)), true);
		string? handled = dest.Kind == DestKind.Return ? null : Temp("handled");
		if (handled is not null)
			DeclareLocal(handled, PrimitiveType.Bool, "false", false);

		foreach (BoundMatchArm arm in match.Arms)
		{
			if (handled is not null)
				W.Open($"if (!{handled})");
			DeclarePatternSlots(arm.Bindings);
			string matched = EmitPatternTest(arm.Pattern, subject, target.Type);
			W.Open($"if ({matched})");
			if (arm.Guard is not null)
				W.Open($"if ({StripParens(Value(arm.Guard))})");
			if (handled is not null)
				W.Line($"{handled} = true{End}");
			WithResultHint(match.Type, () => Control(arm.Body, dest));
			if (arm.Guard is not null)
				W.Close();
			W.Close();
			if (handled is not null)
				W.Close();
		}

		if (dest.Kind == DestKind.Discard)
			return;
		if (handled is not null)
			W.Open($"if (!{handled})");
		W.Line(ThrowText("match: ни одна ветвь не совпала") + End);
		if (handled is not null)
			W.Close();
	}

	private void DeclarePatternSlots(IEnumerable<BoundPatternBinding> bindings)
	{
		foreach (BoundPatternBinding binding in bindings)
			DeclareLocal(NameOfSlot(binding.Slot, binding.Name), binding.Type, null, false);
	}

	private string EmitPatternTest(BoundPattern pattern, string subject, KernType subjectType)
	{
		string matched = Temp("matched");
		DeclareLocal(matched, PrimitiveType.Bool, "false", false);
		foreach (BoundPattern alternative in FlattenOr(pattern))
		{
			var bindings = new List<PatternBinding>();
			W.Open($"if (!{matched})");
			string? condition = PatternCondition(alternative, subject, bindings, subjectType);
			if (condition is not null)
				W.Open($"if ({condition})");
			EmitBindings(bindings.Select(binding => binding with { Assign = true }));
			W.Line($"{matched} = true{End}");
			if (condition is not null)
				W.Close();
			W.Close();
		}
		return matched;
	}

	private static string? CombineCondition(string? condition, string? guard) => (condition, guard) switch
	{
		(null, null) => null,
		({ } c, null) => c,
		(null, { } g) => g,
		({ } c, { } g) => $"{c} && ({g})"
	};

	private static IEnumerable<BoundPattern> FlattenOr(BoundPattern pattern) =>
		pattern is BoundOrPattern or
			? or.Alternatives.SelectMany(FlattenOr)
			: [pattern];

	private string LoopValue(BoundLoopExpression loop)
	{
		string? list = loop.ListSlot >= 0 ? NameOfSlot(loop.ListSlot, "list") : null;
		LoopControl(loop, list is null ? Dest.Discard : Dest.AddTo(list));
		return list ?? NoneLit;
	}

	private void LoopControl(BoundLoopExpression loop, Dest dest)
	{
		string? accumulator = null;
		Dest inner = dest;
		if (dest.Kind is not DestKind.Discard and not DestKind.AddTo)
		{
			accumulator = Temp("acc");
			DeclareLocal(accumulator, loop.Type, NewListText(ListElement(loop.Type)), false);
			inner = Dest.AddTo(accumulator);
		}

		if (loop.IsDoWhile && loop.Condition is not null)
		{
			OpenDoWhileLoop();
			EmitLoopBody(loop, inner);
			CloseDoWhile(StripParens(Value(loop.Condition)));
		}
		else if (loop.Condition is null || loop.IsInfinite)
		{
			OpenInfiniteLoop();
			EmitLoopBody(loop, inner);
			W.Close();
		}
		else
		{
			var (condition, text) = Capture(() => Value(loop.Condition));
			if (text.Length == 0)
			{
				OpenWhile(StripParens(condition));
			}
			else
			{
				OpenInfiniteLoop();
				W.Line(text.TrimEnd('\n'));
				W.Open($"if (!({StripParens(condition)}))");
				W.Line("break" + End);
				W.Close();
			}

			EmitLoopBody(loop, inner);
			W.Close();
		}

		if (accumulator is not null)
			Finish(dest, accumulator, loop);
	}

	private void EmitLoopBody(BoundLoopExpression loop, Dest dest)
	{
		EmitBlock(loop.Body, dest);
		if (loop.Increment is not null)
			Stmt(loop.Increment);
	}

	private static KernType ListElement(KernType type) =>
		type is BuiltinGenericType { Arguments.Count: > 0 } generic ? generic.Arguments[0] : PrimitiveType.Object;

	// ------------------------------------------------------------------ запись по цепи

	private void ChainStore(BoundChainStore store)
	{
		string target = StoreRootText(store.Root);
		foreach (BoundStoreLink link in store.Links)
			target += "." + MemberName(link.MemberName);
		W.Line($"{target} = {StripParens(Value(store.Value))}{End}");
	}

	private string StoreRootText(BoundStoreRoot root) => root switch
	{
		BoundLocalStoreRoot local => NameOfSlot(local.Slot, local.Name),
		BoundSelfStoreRoot => This,
		BoundStaticFieldStoreRoot field => FieldTarget(null, field.Field),
		BoundStaticPropertyStoreRoot property => property.Property.Owner is { } owner
			? $"{TypeName(InstanceTypeOf(owner))}.{MemberName(property.Property.Name)}"
			: MemberName(property.Property.Name),
		BoundExpressionStoreRoot expression => Value(expression.Expression),
		_ => NoneLit
	};
}
