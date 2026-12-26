using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Overloads;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Binding;

public sealed partial class Binder
{
	private readonly HashSet<ExpressionNode> _activeDefaults = new(ReferenceEqualityComparer.Instance);

	private BoundExpression? BindDefaultArgument(
		ParameterSymbol parameter,
		TextSpan span,
		OverloadResolution resolution,
		List<BoundExpression> ordered,
		ref BoundScope? defaults)
	{
		if (parameter.DefaultValue is not { } defaultValue)
			return null;

		// null из метаданных CLR разрешён и для ссылочных параметров без аннотации ?.
		if (defaultValue is IdentifierExpression { Name: "nil", Span.Length: 0 })
			return new BoundNilExpression(span);

		if (!_activeDefaults.Add(defaultValue))
		{
			Report("KRN2108", $"Циклическое значение по умолчанию параметра '{parameter.Name}'", span);
			return new BoundErrorExpression(span);
		}

		var caller = _scope;
		try
		{
			// У каждого вызова своя область. Одноимённое локальное значение вызывающего
			// кода не должно подменять параметр или делать допустимой ссылку вперёд.
			_scope = defaults ??= new BoundScope(parent: null);
			if (defaultValue is not (IntegerLiteralExpression or NumberLiteralExpression or CharLiteralExpression
				or StringLiteralExpression or IdentifierExpression { Name: "true" or "false" or "nil" }))
			{
				for (int i = 0; i < ordered.Count; i++)
				{
					var previous = resolution.Arguments[i].Parameter;
					if (_scope.Declares(previous.Name))
						continue;

					// Сохраняем аргумент прямо в его позиции. Так инициализатор и все
					// следующие параметры читают один результат, включая побочные эффекты.
					var input = ordered[i];
					var local = DeclareLocal(previous.Name, input.Type, true, span);
					DeclareFlow(local, true, input.Type);
					int position = i;
					_scope.OnFirstUse(previous.Name, () =>
					{
						if (input is BoundReferenceArgumentExpression { Mutable: true } reference)
						{
							ordered[position] = reference with { SnapshotSlot = local.Slot };
							return;
						}
						var save = new BoundLocalDeclaration(local.Name, local.Slot, input.Type, input, true, input.Span);
						ordered[position] = new BoundBlockExpression([save], Variable(local, span), true, input.Type, input.Span);
					});
				}
			}

			var value = BindExpression(defaultValue, parameter.Type);
			return IsError(value.Type) ? value : Convert(value, parameter.Type, defaultValue.Span);
		}
		finally
		{
			_scope = caller;
			_activeDefaults.Remove(defaultValue);
		}
	}
}
