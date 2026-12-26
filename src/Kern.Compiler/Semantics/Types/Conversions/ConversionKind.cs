namespace Kern.Compiler.Semantics.Types.Conversions;

/// <summary>Вид преобразования между разрешёнными типами (docs/design/M2-types.md §4).</summary>
public enum ConversionKind
{
	Identity,
	NumericWidening,
	NumericConstant,
	NullableWrap,
	Lifted,
	Boxing,
	UnionUpcast,
	UnionTarget,
	BaseUpcast,
	CollectionUpcast,
	UnitImmutableErase,
	StrToListChar,
	ListCharToStr,
	TupleUpcast,
	FunctionUpcast,
	NeverSource,
	ErrorSource,
	NilToNullable,
	/// <summary>Явное числовое/bool/char-приведение через <c>:></c>.</summary>
	ExplicitCast,
	/// <summary>Явное приведение с проверкой фактического типа через <c>:></c>.</summary>
	ExplicitDowncast,
	SafeCast,
	SafeParse,
	/// <summary>Пользовательская неявная конверсия <c>op Owner.:>(S) -&gt; T</c>.</summary>
	UserDefined
}
