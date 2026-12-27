using Kern.Compiler.Lexing;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Syntax;

public sealed record ParameterNode(
	string Name,
	TextSpan Span,
	TypeSyntax? Type = null,
	ExpressionNode? DefaultValue = null,
	bool IsAutoInit = false) : SyntaxNode(Span)
{
	public IReadOnlyList<AttributeNode> FieldAttributes { get; init; } = [];

	public TextSpan? NameSpan { get; init; }

	public string? DefaultText { get; init; }
}
