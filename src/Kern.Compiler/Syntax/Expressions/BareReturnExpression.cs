using Kern.Core.Diagnostics;

namespace Kern.Compiler.Syntax;

public sealed record BareReturnExpression(TextSpan Span) : ExpressionNode(Span);
