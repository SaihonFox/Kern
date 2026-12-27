using System.Globalization;
using System.Numerics;
using Kern.Compiler.Lexing;
using Kern.Compiler.Syntax;

namespace Kern.Compiler.Semantics.Types;

/// <summary>Произведение базовых единиц с целыми степенями. Масштаб чисел не меняется.</summary>
internal sealed class Dimension
{
	private readonly SortedDictionary<string, BigInteger> _powers = new(StringComparer.Ordinal);

	public static Dimension? Read(AttributeNode? attribute) =>
		attribute?.Arguments is [var text] && text.StartsWith('"') && StringLiteralText.TryDecode(text, out var value, out _)
			? Parse(value) : null;

	public static Dimension? Parse(string text)
	{
		var result = new Dimension();
		int sign = 1;
		int start = 0;
		for (int i = 0; i <= text.Length; i++)
		{
			if (i != text.Length && text[i] is not ('*' or '/'))
				continue;
			var term = text[start..i].Trim().Split('^');
			int power = 1;
			if (term.Length > 2 || term.Length == 2 &&
				!int.TryParse(term[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out power))
				return null;
			string name = term[0];
			if (name.Length == 0 || name != "1" && !name.All(char.IsLetter))
				return null;
			if (name != "1")
				result.Add(name, (BigInteger)sign * power);
			sign = i < text.Length && text[i] == '/' ? -1 : 1;
			start = i + 1;
		}
		return result;
	}

	private void Add(string name, BigInteger power)
	{
		power += _powers.GetValueOrDefault(name);
		if (power.IsZero)
			_powers.Remove(name);
		else
			_powers[name] = power;
	}

	public static Dimension? Combine(Dimension? left, Dimension? right, bool divide)
	{
		if (right is null)
			return left;
		if (left is null && !divide)
			return right;
		var result = new Dimension();
		if (left is not null)
			foreach (var (name, power) in left._powers)
				result.Add(name, power);
		foreach (var (name, power) in right._powers)
			result.Add(name, divide ? -power : power);
		return result;
	}

	public bool Matches(Dimension other) => _powers.SequenceEqual(other._powers);

	public override string ToString() => _powers.Count == 0 ? "1" :
		string.Join("*", _powers.Select(p => p.Value.IsOne ? p.Key : $"{p.Key}^{p.Value}"));
}
