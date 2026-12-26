using Kern.Bytecode;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private static bool IsOpenRange(BoundExpression value) =>
		value is BoundRangeOperation { Operation: OpCode.NewRange, Inputs: [BoundNilExpression, ..] or [_, BoundNilExpression, ..] };

	private BoundExpression BindRangeValue(RangeExpression range, KernType? hint)
	{
		var expected = hint is BuiltinGenericType { BuiltinKind: BuiltinGenericKind.Range } r ? r.Arguments[0] : null;
		var start = range.Start is null ? null : BindExpression(range.Start, expected);
		var end = range.End is null ? null : BindExpression(range.End, expected);
		var step = range.Step is null ? IntLiteral("1", range.Span) : BindExpression(range.Step);
		var type = expected ?? start?.Type ?? end?.Type ?? step.Type;
		if (expected is null && start != null && end != null && TryCommonNumeric(start.Type, end.Type, out var common))
			type = common;
		if (!IsNumeric(type) && type != PrimitiveType.Char)
		{
			Report("KRN2101", "Для диапазона нужны числа или символы", range.Span);
			return new BoundErrorExpression(range.Span);
		}

		BoundExpression Endpoint(BoundExpression? value) => value is null
			? new BoundNilExpression(range.Span) : Convert(value, type, value.Span);
		return new BoundRangeOperation(OpCode.NewRange, [
			Endpoint(start), Endpoint(end), Convert(step, type == PrimitiveType.Char ? PrimitiveType.I32 : type, step.Span),
			new BoundLiteralExpression(range.IsInclusive, null, PrimitiveType.Bool, range.Span)
		], new BuiltinGenericType(BuiltinGenericKind.Range, [type]), range.Span);
	}

	private static BoundExpression? RangeProperty(BoundExpression value, KernType type, string name, TextSpan span) =>
		name switch
		{
			"start" => new BoundRangeOperation(OpCode.RangeStart, [value], NullableType.Create(type), span),
			"end" => new BoundRangeOperation(OpCode.RangeEnd, [value], NullableType.Create(type), span),
			"step" => new BoundRangeOperation(OpCode.RangeStep, [value], type == PrimitiveType.Char ? PrimitiveType.I32 : type, span),
			"inclusive" => new BoundRangeOperation(OpCode.RangeInclusive, [value], PrimitiveType.Bool, span),
			"length" or "len" => new BoundRangeOperation(OpCode.RangeLength, [value], PrimitiveType.I32, span),
			_ => null
		};
}
