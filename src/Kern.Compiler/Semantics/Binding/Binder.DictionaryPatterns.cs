using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private BoundPattern BindDictionaryPattern(ListPattern pattern, KernType? subject, List<BoundPatternBinding> bindings)
	{
		if (subject is not BuiltinGenericType { BuiltinKind: BuiltinGenericKind.Dict } dict)
			return UnsupportedPattern(pattern, "паттерн словаря требует dict");
		var entries = new List<(BoundExpression, BoundPattern)>();
		var keys = new HashSet<string>(StringComparer.Ordinal);
		RestPattern? rest = null;
		BoundPatternBinding? tail = null;
		foreach (var item in pattern.Items)
		{
			if (rest is not null)
				return UnsupportedPattern(item, "остаток словаря должен быть последним");
			if (item is RestPattern remainder)
			{
				rest = remainder;
				if (rest.Name is { } name)
				{
					int slot = DeclarePatternBinding(name, dict, rest.Span, bindings);
					tail = new BoundPatternBinding(name, slot, dict, rest.Span);
				}
				continue;
			}
			if (item is not DictionaryPairPattern pair)
				return UnsupportedPattern(item, "ожидалась пара ключ: паттерн");
			var key = pair.Key switch
			{
				LiteralPattern literal => BindLiteralPattern(literal, dict.Arguments[0]),
				IdentifierPattern { Name: "true" or "false" } boolean =>
					BindIdentifierPattern(boolean, dict.Arguments[0], bindings),
				_ => null,
			};
			if (key is not BoundLiteralPattern constant)
				return UnsupportedPattern(pair.Key, "ключ паттерна словаря должен быть литералом");
			string text = pair.Key is LiteralPattern token ? token.Text : ((IdentifierPattern)pair.Key).Name;
			if (!keys.Add(text))
				Report("KRN2112", $"Повтор ключа {text} в паттерне словаря", pair.Key.Span);
			entries.Add((constant.Value, BindPattern(pair.Value, dict.Arguments[1], bindings)));
		}
		return new BoundDictionaryPattern(entries, rest is not null, tail, pattern.Span);
	}
}
