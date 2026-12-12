using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Явные и неявные преобразования <c>expr:>T</c> (spec §3/§10): числа/bool/char, str,
/// nullable, downcast с проверкой и диагностика неподдерживаемых пар.
/// </summary>
public sealed class CastTests
{
	[Fact]
	public void Numeric_casts_truncate_and_widen()
	{
		const string source = """
			fun trunk() -> i32 3.7:>i32
			fun widen() -> f64 3:>f64
			fun wrapped() -> i32 300:>u8:>i32
			fun negative_zero() -> bool (-0.0):>bool
			""";

		Assert.Equal(KValue.I32(3), StdPipeline.Run(source, "trunk"));
		Assert.Equal(KValue.F64(3.0), StdPipeline.Run(source, "widen"));
		Assert.Equal(KValue.I32(44), StdPipeline.Run(source, "wrapped"));
		Assert.Equal(KValue.Bool(false), StdPipeline.Run(source, "negative_zero"));
	}

	[Fact]
	public void Bool_and_char_are_scalar_casts()
	{
		const string source = """
			fun truth() -> bool 1:>bool
			fun falsehood() -> bool 0:>bool
			fun letter() -> char 65:>char
			fun code() -> i32 'A':>i32
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "truth"));
		Assert.Equal(KValue.Bool(false), StdPipeline.Run(source, "falsehood"));
		Assert.Equal(KValue.Char('A'), StdPipeline.Run(source, "letter"));
		Assert.Equal(KValue.I32(65), StdPipeline.Run(source, "code"));
	}

	[Fact]
	public void String_cast_uses_display_text_and_binds_tighter_than_member_access()
	{
		const string source = """
			fun text() -> str 54i32:>str
			fun length() -> i32 54i32:>str.len
			fun chars() -> str {
				list<char> letters = "hey":>list<char>
				letters:>str
			}
			""";

		Assert.Equal(KValue.Str("54"), StdPipeline.Run(source, "text"));
		Assert.Equal(KValue.I32(2), StdPipeline.Run(source, "length"));
		Assert.Equal(KValue.Str("hey"), StdPipeline.Run(source, "chars"));
	}

	[Fact]
	public void Nullable_cast_wraps_the_value()
	{
		const string source = """
			fun wrapped() -> f64? 3:>f64?
			fun empty() -> i32? nil:>i32?
			""";

		Assert.Equal(KValue.F64(3.0), StdPipeline.Run(source, "wrapped"));
		Assert.Equal(KValue.Nil, StdPipeline.Run(source, "empty"));
	}

	[Fact]
	public void Downcast_checks_the_runtime_type()
	{
		const string source = """
			open type Parent {
				str kind = "parent"
			}

			type Child()[Parent] { }

			fun down() -> str {
				Parent value = Child()
				Child child = value:>Child
				child.kind
			}

			fun bad() -> Child {
				Parent value = Parent()
				value:>Child
			}
			""";

		Assert.Equal(KValue.Str("parent"), StdPipeline.Run(source, "down"));
		Assert.Contains("Невозможно привести", StdPipeline.RunPanics(source, "bad").Message, StringComparison.Ordinal);
	}

	[Fact]
	public void User_conversion_operator_has_priority()
	{
		const string source = """
			op i32.:>(bool value) -> i32 {
				if value { 42 } else { 7 }
			}

			fun custom() -> i32 true:>i32
			fun custom_false() -> i32 false:>i32
			fun builtin() -> i32 300:>u8:>i32
			""";

		Assert.Equal(KValue.I32(42), StdPipeline.Run(source, "custom"));
		Assert.Equal(KValue.I32(7), StdPipeline.Run(source, "custom_false"));
		Assert.Equal(KValue.I32(44), StdPipeline.Run(source, "builtin"));
	}

	[Fact]
	public void User_conversion_operator_on_a_class_target()
	{
		const string source = """
			type Wrap(i32 value) { }

			op Wrap.:>(str text) -> Wrap Wrap(text.len)

			fun custom() -> i32 ("hey":>Wrap).value
			""";

		Assert.Equal(KValue.I32(3), StdPipeline.Run(source, "custom"));
	}

	[Fact]
	public void User_conversion_is_implicit_in_assignment_argument_and_return()
	{
		const string source = """
			type Meters(i32 value) { }

			op Meters.:>(i32 value) -> Meters Meters(value)

			fun takes(Meters meters) -> i32 meters.value

			fun assigned() -> i32 {
				Meters meters = 5
				meters.value
			}

			fun passed() -> i32 takes(7)

			fun returned() -> Meters 9

			fun returned_value() -> i32 returned().value
			""";

		Assert.Equal(KValue.I32(5), StdPipeline.Run(source, "assigned"));
		Assert.Equal(KValue.I32(7), StdPipeline.Run(source, "passed"));
		Assert.Equal(KValue.I32(9), StdPipeline.Run(source, "returned_value"));
	}

	[Fact]
	public void User_conversion_may_be_owned_by_the_source_type()
	{
		const string source = """
			type Celsius(i32 degrees) { }

			op Celsius.:>(Celsius value) -> f64 value.degrees:>f64

			fun degrees() -> f64 {
				Celsius celsius = Celsius(30)
				celsius
			}
			""";

		Assert.Equal(KValue.F64(30.0), StdPipeline.Run(source, "degrees"));
	}

	[Fact]
	public void User_conversion_is_lifted_to_nullable()
	{
		const string source = """
			type Meters(i32 value) { }

			op Meters.:>(i32 value) -> Meters Meters(value)

			fun assigned() -> i32 {
				Meters? maybe = 5
				maybe!.value
			}

			fun returned() -> i32 returned_value()!.value

			fun returned_value() -> Meters? 9

			fun cast() -> i32 (7:>Meters?)!.value
			""";

		Assert.Equal(KValue.I32(5), StdPipeline.Run(source, "assigned"));
		Assert.Equal(KValue.I32(9), StdPipeline.Run(source, "returned"));
		Assert.Equal(KValue.I32(7), StdPipeline.Run(source, "cast"));
	}

	[Fact]
	public void Generic_user_conversion_infers_type_arguments()
	{
		const string source = """
			unit Box<T>(T inner)

			op Box<T>.:>(T value) -> Box<T> Box(value)

			fun explicit() -> i32 (42:>Box<i32>).inner

			fun implicit() -> str {
				Box<str> boxed = "hi"
				boxed.inner
			}
			""";

		Assert.Equal(KValue.I32(42), StdPipeline.Run(source, "explicit"));
		Assert.Equal(KValue.Str("hi"), StdPipeline.Run(source, "implicit"));
	}

	[Fact]
	public void Built_in_conversion_wins_over_user_conversion()
	{
		const string source = """
			op u8.:>(u8 value) -> i32 999

			fun widened() -> i32 {
				u8 small = 5
				i32 wide = small
				wide
			}
			""";

		Assert.Equal(KValue.I32(5), StdPipeline.Run(source, "widened"));
	}

	[Fact]
	public void Numeric_conversion_uses_constant_rules_before_user_operators()
	{
		const string source = """
			op i32.:>(i32 value) -> u8 9
			fun take(u8 value) -> u8 value
			fun small() -> u8 take(5)
			fun forced() -> u8 5:>u8
			fun exact() -> u8 take(300i32)
			""";

		Assert.Equal(KValue.U8(5), StdPipeline.Run(source, "small"));
		Assert.Equal(KValue.U8(9), StdPipeline.Run(source, "forced"));
		Assert.Equal(KValue.U8(9), StdPipeline.Run(source, "exact"));
	}

	[Fact]
	public void Ambiguous_user_conversions_report_KRN2102()
	{
		const string source = """
			type From(i32 value) { }
			type To(i32 value) { }

			op From.:>(From value) -> To To(value.value)
			op To.:>(From value) -> To To(value.value + 1)

			fun ambiguous() -> To From(1)
			""";

		var module = StdPipeline.CompileOrNull(source, out var diagnostics);
		Assert.Null(module);
		Assert.Contains(
			diagnostics,
			diagnostic => diagnostic.Code == "KRN2102" &&
				diagnostic.Message.Contains("Неоднозначная пользовательская конверсия", StringComparison.Ordinal));
	}

	[Fact]
	public void Conversion_operator_requires_one_parameter_and_explicit_result()
	{
		const string source = """
			type NoResult(i32 value) { }
			type NoArgument(i32 value) { }

			op NoResult.:>(i32 value) {
				NoResult(value)
			}

			op NoArgument.:>() -> NoArgument NoArgument(1)
			""";

		var module = StdPipeline.CompileOrNull(source, out var diagnostics);
		Assert.Null(module);
		Assert.Equal(2, diagnostics.Count(diagnostic => diagnostic.Code == "KRN2101"));
	}

	[Fact]
	public void Checked_cast_uses_the_current_generic_arguments()
	{
		const string source = """
			type Box<T>(T value) { }
			fun unpack<T>(object value) -> T (value:>Box<T>).value
			fun good() -> i32 unpack<i32>(Box(42))
			fun bad() -> str unpack<str>(Box(42))
			""";

		Assert.Equal(KValue.I32(42), StdPipeline.Run(source, "good"));
		Assert.Contains("Невозможно привести", StdPipeline.RunPanics(source, "bad").Message);
	}

	[Fact]
	public void Invalid_casts_report_KRN2102()
	{
		const string source = """
			fun from_text() -> i32 "42":>i32
			fun from_nullable(i32? value) -> i32 value:>i32
			""";

		var module = StdPipeline.CompileOrNull(source, out var diagnostics);
		Assert.Null(module);
		Assert.Equal(2, diagnostics.Count(diagnostic => diagnostic.Code == "KRN2102"));
	}
}
