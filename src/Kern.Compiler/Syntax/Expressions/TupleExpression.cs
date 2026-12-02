using Kern.Compiler.Lexing;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Syntax;

/// <summary>
/// Литерал кортежа: <c>(10, "hello")</c> или именованный <c>(lo = 1, hi = 10)</c>.
/// <see cref="Names"/> заполнен только у именованного литерала (spec §3).
/// </summary>
public sealed record TupleExpression(
	IReadOnlyList<ExpressionNode> Items,
	TextSpan Span,
	IReadOnlyList<string?>? Names = null) : ExpressionNode(Span);
