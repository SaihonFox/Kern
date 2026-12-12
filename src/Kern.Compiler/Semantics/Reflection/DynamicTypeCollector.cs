using Kern.Bytecode;
using Kern.Compiler.Semantics.Bound;
using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;

namespace Kern.Compiler.Semantics.Reflection;

/// <summary>
/// Разбор цепочки <c>reflect.define_type("Name")...</c> после привязки: собирает
/// декларативную часть динамического типа, которую можно сохранить в <c>.kbc</c>.
/// <para>
/// Анализ идёт по bound-дереву: каждая ступень цепочки — это <see cref="BoundCallExpression"/>
/// с получателем-предыдущей ступенью. Аргументы обязаны быть константами
/// (<c>"имя"</c>, <c>f64</c>, <c>typeof&lt;T&gt;()</c>, строковые списки атрибутов);
/// переменные и вызовы функций — повод оставить цепочку runtime-only.
/// </para>
/// <para>
/// <c>method</c>/<c>static_method</c>/<c>property</c> принимают Kern-замыкания, которые
/// текущий формат <c>.kbc</c> не сериализует: такая цепочка целиком остаётся runtime-типом.
/// </para>
/// </summary>
internal static class DynamicTypeCollector
{
	private const string DefineTypePrefix = "reflect|define_type|";
	private const string BuilderPrefix = "type_builder|";
	private const string BuildStep = "build";

	/// <summary>
	/// Декларация динамического типа, если <paramref name="expression"/> — вызов
	/// <c>build()</c> на константной цепочке <c>reflect.define_type</c>.
	/// </summary>
	public static DynamicTypeDeclaration? TryCollect(BoundExpression expression)
	{
		if (!IsBuildCall(expression))
			return null;

		// Ступени цепочки от build() к основанию; после цикла current — вызов define_type.
		var steps = new List<BoundCallExpression>();
		BoundExpression? current = expression;
		while (current is BoundCallExpression step && IsBuilderStep(step.Function))
		{
			steps.Add(step);
			current = step.Receiver;
		}

		if (current is not BoundCallExpression baseCall || !IsDefineType(baseCall))
			return null;
		if (baseCall.Arguments.Count != 1 || ConstantString(baseCall.Arguments[0]) is not { } typeName)
			return null;

		var genericParameters = new List<string>();
		var parents = new List<KernType>();
		var fields = new List<DynamicFieldDeclaration>();
		var attributes = new List<AttributeUse>();
		var isUnit = false;

		// Ступени исполняются от основания к build(), т.е. в обратном порядке списка.
		for (var index = steps.Count - 1; index >= 0; index--)
		{
			BoundCallExpression step = steps[index];
			switch (step.Function.Name)
			{
				case BuildStep:
					break;

				case "as_unit":
					if (step.Arguments.Count != 0)
						return null;
					isUnit = true;
					break;

				case "generic":
					if (step.Arguments.Count != 1 || ConstantString(step.Arguments[0]) is not { } generic)
						return null;
					if (generic.Length == 0 || genericParameters.Contains(generic))
						return null;
					genericParameters.Add(generic);
					break;

				case "field":
					if (step.Arguments.Count != 2)
						return null;
					if (ConstantString(step.Arguments[0]) is not { } fieldName ||
						TypeValue(step.Arguments[1]) is not { } fieldType)
					{
						return null;
					}
					// Повтор имени поля runtime запретил бы паникой; в декларативный набор не берём.
					if (fields.Any(field => field.Name == fieldName))
						return null;
					fields.Add(new DynamicFieldDeclaration(fieldName, fieldType, []));
					break;

				case "field_attribute":
					if (step.Arguments.Count != 1 || fields.Count == 0)
						return null;
					if (ConstantString(step.Arguments[0]) is not { } fieldAttribute)
						return null;
					fields[^1] = fields[^1] with
					{
						Attributes = [.. fields[^1].Attributes, new AttributeUse(fieldAttribute)],
					};
					break;

				case "parent":
					if (step.Arguments.Count != 1 || TypeValue(step.Arguments[0]) is not { } parent)
						return null;
					parents.Add(parent);
					break;

				case "attribute":
					if (ConstantArguments(step.Arguments) is not { } attribute)
						return null;
					attributes.Add(attribute);
					break;

				// Тело метода/свойства — Kern-замыкание: .kbc его не хранит (документировано).
				case "method":
				case "static_method":
				case "property":
					return null;

				default:
					return null;
			}
		}

		return new DynamicTypeDeclaration(
			typeName,
			isUnit,
			genericParameters,
			parents,
			fields,
			attributes);
	}

	private static bool IsBuildCall(BoundExpression expression) =>
		expression is BoundCallExpression call &&
		IsBuilderStep(call.Function) &&
		call.Function.Name == BuildStep;

	private static bool IsBuilderStep(FunctionSymbol function) =>
		function.NativeKey is { } key && key.StartsWith(BuilderPrefix, StringComparison.Ordinal);

	private static bool IsDefineType(BoundCallExpression call) =>
		call.Function.NativeKey is { } key && key.StartsWith(DefineTypePrefix, StringComparison.Ordinal);

	/// <summary>Строковый литерал (после неявных преобразований).</summary>
	private static string? ConstantString(BoundExpression expression) =>
		Unwrap(expression) is BoundLiteralExpression
		{
			Type: PrimitiveType { Primitive: PrimitiveKind.Str },
		} literal
			? literal.Value as string ?? string.Empty
			: null;

	/// <summary>
	/// Значение типа в аргументе: <c>f64</c> (имя примитива) или <c>typeof&lt;T&gt;()</c>.
	/// Переменная/выражение типа <c>type</c> — не константа, цепочка остаётся runtime-only.
	/// </summary>
	private static KernType? TypeValue(BoundExpression expression) =>
		Unwrap(expression) is BoundTypeOfExpression typeOf &&
		IsClosed(typeOf.TypeArgument)
			? typeOf.TypeArgument
			: null;

	private static bool IsClosed(KernType type) => type switch
	{
		TypeParameterType or ErrorType => false,
		ClassType cls => cls.Arguments.All(IsClosed),
		UnitType unit => unit.Arguments.All(IsClosed),
		BuiltinGenericType builtin => builtin.Arguments.All(IsClosed),
		NullableType nullable => IsClosed(nullable.Underlying),
		TupleType tuple => tuple.Elements.All(item => IsClosed(item.Type)),
		UnionType union => union.Alternatives.All(IsClosed),
		FunctionType function => function.Parameters.All(IsClosed) && IsClosed(function.ReturnType),
		_ => true,
	};

	/// <summary>
	/// <c>attribute("name")</c> или <c>attribute("name", ["a", "b"])</c> с константными
	/// аргументами. Список обязан быть литералом без spread.
	/// </summary>
	private static AttributeUse? ConstantArguments(IReadOnlyList<BoundExpression> arguments)
	{
		if (arguments.Count is not (1 or 2) || ConstantString(arguments[0]) is not { } name)
			return null;
		if (arguments.Count == 1)
			return new AttributeUse(name);
		if (Unwrap(arguments[1]) is not BoundCollectionLiteral literal)
			return null;

		var values = new List<KConst>(literal.Items.Count);
		foreach (BoundCollectionItem item in literal.Items)
		{
			if (item.IsSpread || Constant(item.Value) is not { } value)
				return null;
			values.Add(value);
		}

		return new AttributeUse(name, [.. values]);
	}

	/// <summary>Константа-литерал в форме <see cref="KConst"/>; иначе <c>null</c>.</summary>
	private static KConst? Constant(BoundExpression expression)
	{
		if (Unwrap(expression) is not BoundLiteralExpression literal)
			return null;

		return literal.Type switch
		{
			PrimitiveType { Primitive: PrimitiveKind.Str } => KConst.Str(literal.Value as string ?? string.Empty),
			PrimitiveType { Primitive: PrimitiveKind.Bool } => KConst.Bool(literal.Value is true),
			PrimitiveType { Primitive: PrimitiveKind.Char } => KConst.Char(literal.Value is char symbol ? symbol : '\0'),
			PrimitiveType
			{
				Primitive: PrimitiveKind.I8 or PrimitiveKind.I16 or PrimitiveKind.I32 or PrimitiveKind.I64 or
					PrimitiveKind.U8 or PrimitiveKind.U16 or PrimitiveKind.U32 or PrimitiveKind.U64,
			} when literal.Numeric is { IsFloat: false } integer => KConst.I64(
				literal.Type is PrimitiveType { Primitive: PrimitiveKind.U64 }
					? unchecked((long)(ulong)integer.IntegerValue)
					: unchecked((long)integer.IntegerValue)),
			PrimitiveType
			{
				Primitive: PrimitiveKind.F16 or PrimitiveKind.F32 or PrimitiveKind.F64,
			} when literal.Numeric is { IsFloat: true } floating => KConst.F64(floating.FloatValue),
			_ => null,
		};
	}

	private static BoundExpression Unwrap(BoundExpression expression)
	{
		while (expression is BoundConversionExpression { Conversion.IsImplicit: true } conversion)
			expression = conversion.Operand;
		return expression;
	}
}
