using Kern.Compiler.Lexing;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Bound;

/// <summary>Замена поля в <c>with</c>-выражении: слот известен после раскладки класса.</summary>
public sealed record BoundWithMember(
	FieldSymbol? Field,
	PropertySymbol? Property,
	KernType Type,
	TextSpan Span);

/// <summary>Общие части путей представлены одними и теми же экземплярами членов.</summary>
public sealed record BoundWithAssignment(
	IReadOnlyList<BoundWithMember> Path,
	IReadOnlyList<Token> Names,
	BoundExpression Value);

/// <summary>
/// <c>x:{ a = 1 }</c> (spec round 27): копия значения с заменёнными полями. Codegen клонирует
/// объект и пишет поля через <c>StoreField</c>; исходное значение не меняется.
/// </summary>
public sealed record BoundWithExpression(
	BoundExpression Target,
	IReadOnlyList<BoundWithAssignment> Assignments,
	TextSpan Span) : BoundExpression(Target.Type, Span);
