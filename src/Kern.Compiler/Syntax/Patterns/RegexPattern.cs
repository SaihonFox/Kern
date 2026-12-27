using Kern.Core.Diagnostics;

namespace Kern.Compiler.Syntax;

/// <summary>Постоянный regex с необязательным именем результата совпадения.</summary>
public sealed record RegexPattern(LiteralPattern Literal, IdentifierPattern? Binding, TextSpan Span) : PatternNode(Span);
