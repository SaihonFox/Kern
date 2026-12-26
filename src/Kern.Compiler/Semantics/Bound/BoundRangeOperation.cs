using Kern.Bytecode;
using Kern.Compiler.Semantics.Types;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Bound;

public sealed record BoundRangeOperation(OpCode Operation, IReadOnlyList<BoundExpression> Inputs,
	KernType Type, TextSpan Span) : BoundExpression(Type, Span);
