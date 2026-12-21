using Kern.Tests.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary><c>kern.parse</c>: идентификаторы, числа, строки и диагностика с позицией.</summary>
[Collection("timing")]
public sealed class ParseModuleTests
{
	[Fact]
	public void Peg_loads_into_the_standard_parser()
	{
		const string source = """
			use kern.parse[peg, parse_text]
			fun run(str grammar, str text) -> str {
				match peg(grammar) {
					Err(_) => "grammar"
					Ok(p) => match parse_text(p, text) {
						Err(_) => "input"
						Ok(value) => value
					}
				}
			}
			""";
		KValue Run(string grammar, string text) => StdSourcePipeline.Run(source, "run", KValue.Str(grammar), KValue.Str(text));
		Assert.Equal(KValue.Str("123"), Run("number <- [0-9]+", "123"));
		Assert.Equal(KValue.Str("input"), Run("number <- [0-9]+", "123a"));
		Assert.Equal(KValue.Str("grammar"), Run("number <- missing", "123"));
	}

	[Fact]
	public void Peg_prioritized_choice_lookahead_and_repeated_rules()
	{
		var grammar = new Runtime.Parse.PegGrammar("""
			start <- &'(' '(' number (',' number)* ')' !.
			number <- '-'? [0-9]+
			""");
		Assert.Equal(10, grammar.Run("x(1,-2,33)", 1));
		Assert.Throws<FormatException>(() => grammar.Run("(1,)", 0));
		Assert.Throws<FormatException>(() => grammar.Run("(1)!", 0));
		Assert.Equal(1, new Runtime.Parse.PegGrammar("a <- 'x' / 'xx'").Run("xx", 0));
	}

	[Theory]
	[InlineData("a <- a / 'x'")]
	[InlineData("a <- missing")]
	[InlineData("a <- ''*")]
	[InlineData("a <- .; a <- .")]
	[InlineData("a <- [z-a]")]
	[InlineData("a <- 'x")]
	public void Peg_reports_invalid_grammar_or_progress(string grammar)
	{
		Assert.Throws<FormatException>(() => new Runtime.Parse.PegGrammar(grammar).Run("x", 0));
	}

	[Fact]
	public void Combinators_reject_nonprogress_and_dangling_separators()
	{
		const string source = """
			use kern.parse[parse_text, literal, digit, many, sep_by, char]

			fun empty() -> bool {
				match parse_text(many(literal("")), "") {
					Ok(_) => false
					Err(_) => true
				}
			}

			fun trailing() -> bool {
				match parse_text(sep_by(digit(), char(',')), "1,") {
					Ok(_) => false
					Err(_) => true
				}
			}
			""";

		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "empty"));
		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "trailing"));
	}

	[Fact]
	public void Identifiers_and_predicate()
	{
		const string source = """
			use kern.parse[is_ident]
			fun good() -> bool is_ident("hello_1")
			fun bad() -> bool is_ident("1bad")
			""";

		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "good"));
		Assert.Equal(KValue.Bool(false), StdSourcePipeline.Run(source, "bad"));
	}

	[Fact]
	public void Numbers_are_parsed_with_invariant_culture()
	{
		const string source = """
			use kern.parse[parse_integer, parse_number]
			fun integer() -> i64 {
				match parse_integer("-42") {
					Ok(value) => value
					Err(_) => 0
				}
			}

			fun number() -> f64 {
				match parse_number("1.5") {
					Ok(value) => value
					Err(_) => 0.0
				}
			}
			""";

		Assert.Equal(KValue.I64(-42), StdSourcePipeline.Run(source, "integer"));
		Assert.Equal(1.5, (double)StdSourcePipeline.Run(source, "number").AsF64);
	}

	[Fact]
	public void Quoted_strings_decode_escapes()
	{
		const string source = """
			use kern.parse[parse_quoted]
			fun text() -> str {
				match parse_quoted("\"a\\nb\"") {
					Ok(value) => value
					Err(_) => ""
				}
			}

			fun unicode() -> str {
				match parse_quoted("\"\\u0041\"") {
					Ok(value) => value
					Err(_) => ""
				}
			}
			""";

		Assert.Equal(KValue.Str("a\nb"), StdSourcePipeline.Run(source, "text"));
		Assert.Equal(KValue.Str("A"), StdSourcePipeline.Run(source, "unicode"));
	}

	[Fact]
	public void Error_message_has_line_column_and_caret()
	{
		const string source = """
			use kern.parse[parse_error]
			fun message() -> str parse_error("line1\nline2", 7)
			""";

		string text = StdSourcePipeline.Run(source, "message").AsStr;
		Assert.Contains("2:2:", text);
		Assert.Contains("line2", text);
		Assert.Contains("^", text);
	}

	[Fact]
	public void Combinators_parse_basic_sequences()
	{
		const string source = """
			use kern.parse[parse_text, literal, then, letter, digit, or, map]

			fun literal_ok() -> bool {
				match parse_text(literal("ab"), "ab") {
					Ok(value) => value == "ab"
					Err(_) => false
				}
			}

			fun then_ok() -> bool {
				match parse_text(then(letter(), digit()), "a1") {
					Ok(_) => true
					Err(_) => false
				}
			}

			fun or_ok() -> bool {
				match parse_text(or(literal("ab"), literal("cd")), "cd") {
					Ok(value) => value == "cd"
					Err(_) => false
				}
			}

			fun mapped() -> i32 {
				match parse_text(map(digit(), fun(char c) -> i32 c.code - 48), "7") {
					Ok(value) => value
					Err(_) => -1
				}
			}
			""";

		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "literal_ok"));
		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "then_ok"));
		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "or_ok"));
		Assert.Equal(KValue.I32(7), StdSourcePipeline.Run(source, "mapped"));
	}

	[Fact]
	public void Combinators_many_sep_by_optional_and_errors()
	{
		const string source = """
			use kern.parse[parse_text, literal, digit, many, sep_by, optional, char]

			fun many_count() -> i32 {
				match parse_text(many(digit()), "123") {
					Ok(value) => value.len
					Err(_) => -1
				}
			}

			fun many_empty() -> i32 {
				match parse_text(many(digit()), "") {
					Ok(value) => value.len
					Err(_) => -1
				}
			}

			fun listed() -> i32 {
				match parse_text(sep_by(digit(), char(',')), "1,2,3") {
					Ok(value) => value.len
					Err(_) => -1
				}
			}

			fun optional_nil() -> bool {
				match parse_text(optional(digit()), "") {
					Ok(value) => match value {
						nil => true
						_ => false
					}
					Err(_) => false
				}
			}

			fun trailing_fails() -> bool {
				match parse_text(literal("ab"), "abc") {
					Ok(_) => false
					Err(_) => true
				}
			}
			""";

		Assert.Equal(KValue.I32(3), StdSourcePipeline.Run(source, "many_count"));
		Assert.Equal(KValue.I32(0), StdSourcePipeline.Run(source, "many_empty"));
		Assert.Equal(KValue.I32(3), StdSourcePipeline.Run(source, "listed"));
		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "optional_nil"));
		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "trailing_fails"));
	}
}
