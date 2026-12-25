using System.Numerics;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Semantics.Types.Conversions;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private static bool CoversDomain(KernType subject, IReadOnlyList<BoundMatchArm> arms)
	{
		var patterns = arms.Where(a => a.Guard is null).SelectMany(a => PatternAlternatives(a.Pattern));
		if (subject is BuiltinGenericType { BuiltinKind: BuiltinGenericKind.List or BuiltinGenericKind.Array })
		{
			var lengths = new HashSet<int>();
			int rest = int.MaxValue;
			foreach (var list in patterns.OfType<BoundListPattern>())
			{
				if (!list.Items.All(IsCatchAllPattern))
					continue;
				if (list.HasRest)
					rest = Math.Min(rest, list.Items.Count);
				else
					lengths.Add(list.Items.Count);
			}
			return rest <= lengths.Count && Enumerable.Range(0, rest).All(lengths.Contains);
		}
		if (subject is TupleType tuple && tuple.Elements.Count <= 10 && tuple.Elements.All(e => IsBool(e.Type)))
		{
			var tuples = patterns.OfType<BoundTuplePattern>().Where(t => t.Items.Count == tuple.Elements.Count).ToArray();
			for (int bits = 0; bits < 1 << tuple.Elements.Count; bits++)
			{
				bool found = false;
				foreach (var candidate in tuples)
				{
					int i = 0;
					for (; i < candidate.Items.Count; i++)
					{
						var item = candidate.Items[i];
						if (!IsCatchAllPattern(item) && !(TryGetLiteral(item, out var value, out _) &&
							value is bool flag && flag == ((bits & (1 << i)) != 0)))
							break;
					}
					if (i == candidate.Items.Count)
					{
						found = true;
						break;
					}
				}
				if (!found)
					return false;
			}
			return true;
		}
		if (subject is not PrimitiveType type || !NumericRules.IsIntegral(type.Primitive) || type == PrimitiveType.Inum)
			return false;
		List<(BigInteger Start, BigInteger End)> ranges = [];
		foreach (var pattern in patterns)
			if (TryGetInterval(pattern, out var interval))
				AddInterval(ranges, interval);
		return ranges.Count == 1 && ranges[0].Start <= 0 && ranges[0].End >= 0 &&
			!NumericRules.FitsInteger(ranges[0].Start - 1, type.Primitive) &&
			!NumericRules.FitsInteger(ranges[0].End + 1, type.Primitive);
	}
}
