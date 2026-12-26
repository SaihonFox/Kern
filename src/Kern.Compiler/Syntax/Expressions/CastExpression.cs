using Kern.Core.Diagnostics;

namespace Kern.Compiler.Syntax;

/// <summary>
/// Явное преобразование типа: <c>expr:>T</c> (spec §3/§12). Справа — обычный
/// синтаксис типа, поэтому поддерживаются <c>T?</c>, generic-типы и т. п.
/// </summary>
public sealed record CastExpression(
	ExpressionNode Operand,
	TypeSyntax Target,
	TextSpan Span) : ExpressionNode(Span)
{
	public bool Safe { get; init; }
}
