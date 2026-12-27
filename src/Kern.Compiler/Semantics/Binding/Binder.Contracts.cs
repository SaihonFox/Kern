using System.Numerics;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private IReadOnlyList<BoundContract> BindContracts(FunctionSymbol function, out int resultSlot)
	{
		resultSlot = -1;
		if (function.Declaration is not FunctionDeclaration { DeclaredAttributes.Count: > 0 } syntax)
			return [];

		List<BoundContract> checks = [];
		foreach (var attribute in syntax.DeclaredAttributes)
		{
			if (attribute.Condition is not { } condition)
				continue;
			bool post = attribute.Name == "ensures";
			var previous = _scope;
			var flow = _flow;
			_scope = new BoundScope(previous);
			_flow = flow.Clone();
			if (post && !IsVoid(_returnType))
			{
				if (resultSlot < 0)
					resultSlot = _nextSlot++;
				_scope.TryDeclare(new BoundVariable("result", _returnType, resultSlot, true) { Frame = _frame, Dimension = ResultUnit(function) });
				_flow.MarkAssigned(resultSlot);
			}
			var bound = BindExpression(condition, PrimitiveType.Bool);
			_scope = previous;
			_flow = flow;
			if (!IsBool(bound.Type) && !IsError(bound.Type))
				Report("KRN2102", $"Условие #[{attribute.Name}] должно иметь тип bool", attribute.Span);
			var message = ContractMessage(function, attribute);
			if (EvaluatePredicate(condition, _ => null) is false)
				Report("KRN2101", message, condition.Span);
			var panic = _module.NativeFunctions.FirstOrDefault(f => f.Name == "panic" && f.NativeModuleName == "kern.core")
				?? BuiltinCatalog.First(f => f.Name == "panic");
			var failure = new BoundCallExpression(panic,
				[new BoundLiteralExpression(message, null, PrimitiveType.Str, attribute.Span)], PrimitiveType.Never, attribute.Span);
			checks.Add(new BoundContract(post, bound, failure));
		}
		return checks;
	}

	private static string ContractMessage(FunctionSymbol symbol, AttributeNode attribute) =>
		$"Нарушен контракт '{symbol.Name}': #[{attribute.Name}({attribute.Arguments.FirstOrDefault()})]";

	private void CheckPreconditions(FunctionSymbol function, IReadOnlyList<BoundExpression> ordered, TextSpan span)
	{
		if (function.Declaration is not FunctionDeclaration { DeclaredAttributes.Count: > 0 } syntax)
			return;
		object? Lookup(string name)
		{
			for (int i = 0; i < function.Parameters.Count && i < ordered.Count; i++)
				if (function.Parameters[i].Name == name)
					return Literal(ordered[i]);
			return null;
		}
		foreach (var attribute in syntax.DeclaredAttributes)
			if (attribute is { Name: "requires", Condition: { } condition } && EvaluatePredicate(condition, Lookup) is false)
				Report("KRN2101", ContractMessage(function, attribute), span);
	}

	private void CheckPostconditions(FunctionSymbol? function, BoundExpression value)
	{
		if (function is not null)
			CheckDimension(ResultUnit(function), GetDimension(value), value.Span);
		if (function?.Declaration is not FunctionDeclaration { DeclaredAttributes.Count: > 0 } syntax ||
			Literal(value) is not { } result)
			return;
		foreach (var attribute in syntax.DeclaredAttributes)
			if (attribute is { Name: "ensures", Condition: { } condition } &&
				EvaluatePredicate(condition, name => name == "result" ? result : null) is false)
				Report("KRN2101", ContractMessage(function, attribute), value.Span);
	}

	private static object? Literal(BoundExpression value) => value switch
	{
		BoundLiteralExpression { Numeric: { } numeric } => Number(numeric),
		BoundLiteralExpression { Value: bool flag } => flag,
		_ => null
	};

	private static object Number(NumericLiteralValue number) =>
		number.IsFloat ? (object)number.FloatValue : number.IntegerValue;

	// Проверяем только известные литералы, без исполнения пользовательского кода.
	private static object? EvaluatePredicate(ExpressionNode node, Func<string, object?> lookup)
	{
		switch (node)
		{
			case ParenthesizedExpression group:
				return EvaluatePredicate(group.Expression, lookup);
			case IdentifierExpression id:
				return id.Name switch { "true" => true, "false" => false, _ => lookup(id.Name) };
			case IntegerLiteralExpression integer when NumericLiteralValue.TryParse(integer.Text, out var i):
				return Number(i);
			case NumberLiteralExpression number when NumericLiteralValue.TryParse(number.Text, out var n):
				return Number(n);
			case UnaryExpression unary:
				return (unary.Operator, EvaluatePredicate(unary.Operand, lookup)) switch
				{
					("!", bool flag) => !flag,
					("-", BigInteger x) => -x,
					("-", double x) => -x,
					_ => null
				};
			case BinaryExpression binary:
				var left = EvaluatePredicate(binary.Left, lookup);
				var right = EvaluatePredicate(binary.Right, lookup);
				if (left is bool a && right is bool b)
					return binary.Operator switch { "&&" => a && b, "||" => a || b, "==" => a == b, "!=" => a != b, _ => null };
				int? comparison = (left, right) switch
				{
					(BigInteger x, BigInteger y) => x.CompareTo(y),
					(double x, double y) => x.CompareTo(y),
					_ => null
				};
				if (comparison is null)
					return null;
				return binary.Operator switch
				{
					">" => comparison > 0, ">=" => comparison >= 0, "<" => comparison < 0,
					"<=" => comparison <= 0, "==" => comparison == 0, "!=" => comparison != 0,
					_ => null
				};
			default:
				return null;
		}
	}
}
