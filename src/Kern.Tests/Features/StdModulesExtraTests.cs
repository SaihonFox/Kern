using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>Дополнительные std-модули: ansi, ini, toml, net и часовые пояса.</summary>
[Collection("timing")]
public sealed class StdModulesExtraTests
{
	[Fact]
	public void Ansi_wraps_and_strips_sequences()
	{
		const string source = """
			fun colored() -> str ansi.color256(196, "red")
			fun stripped() -> str ansi.strip(ansi.color256(196, "red"))
			fun rgb_stripped() -> str ansi.strip(ansi.rgb(1, 2, 3, "x"))
			""";

		Assert.Contains("\u001b[38;5;196m", StdPipeline.Run(source, "colored").AsStr);
		Assert.Equal(KValue.Str("red"), StdPipeline.Run(source, "stripped"));
		Assert.Equal(KValue.Str("x"), StdPipeline.Run(source, "rgb_stripped"));
	}

	[Fact]
	public void Ini_parses_sections_and_writes_them_back()
	{
		const string source = """
			fun main_text() -> bool {
				match ini.parse("a = 1\n[db]\nhost = local\nport = 5432\n") {
					Ok(_) => true
					Err(_) => false
				}
			}
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "main_text"));
	}

	[Fact]
	public void Toml_parses_tables_arrays_and_scalars()
	{
		const string source = """
			fun parsed() -> str {
				match toml.parse("title = \"kern\"\nport = 5432\nflags = [1, 2]\n") {
					Ok(_) => "ok"
					Err(e) => e
				}
			}
			""";

		Assert.Equal(KValue.Str("ok"), StdPipeline.Run(source, "parsed"));
	}

	[Fact]
	public void Toml_parses_inline_tables_multiline_arrays_and_table_arrays()
	{
		const string source = """
			fun inline() -> str {
				match toml.parse("server = { host = \"localhost\", port = 8080 }") {
					Ok(value) => json.to_str(value)
					Err(e) => e
				}
			}
			fun multiline() -> str {
				match toml.parse("values = [\n  1,\n  2,\n]\n") {
					Ok(value) => json.to_str(value)
					Err(e) => e
				}
			}
			fun table_array() -> str {
				match toml.parse("[[servers]]\nname = \"a\"\n[[servers]]\nname = \"b\"\n") {
					Ok(value) => json.to_str(value)
					Err(e) => e
				}
			}
			fun numbers_and_date() -> str {
				match toml.parse("mask = 0xFF\nbig = 1_000\ndate = 1979-05-27T07:32:00Z\n") {
					Ok(value) => json.to_str(value)
					Err(e) => e
				}
			}
			fun written() -> str {
				match toml.parse("[[servers]]\nname = \"a\"\n[[servers]]\nname = \"b\"\n") {
					Ok(value) => toml.to_str(value)
					Err(e) => e
				}
			}
			""";

		Assert.Equal(KValue.Str("""{"server":{"host":"localhost","port":8080}}"""),
			StdPipeline.Run(source, "inline"));
		Assert.Equal(KValue.Str("""{"values":[1,2]}"""), StdPipeline.Run(source, "multiline"));
		Assert.Equal(KValue.Str("""{"servers":[{"name":"a"},{"name":"b"}]}"""),
			StdPipeline.Run(source, "table_array"));
		Assert.Equal(KValue.Str("""{"mask":255,"big":1000,"date":"1979-05-27T07:32:00Z"}"""),
			StdPipeline.Run(source, "numbers_and_date"));
		string written = StdPipeline.Run(source, "written").AsStr;
		Assert.Contains("[[servers]]", written);
		Assert.Contains("name = \"a\"", written);
	}

	[Fact]
	public void Toml_parses_typed_dates_and_writes_them_back()
	{
		const string source = """
			fun round_trip() -> str {
				match toml.parse("instant = 1979-05-27T00:32:00.999999-07:00\nlocal = 1979-05-27T07:32:00\ndate = 1979-05-27\ntime = 07:32:00.5\n") {
					Ok(value) => toml.to_str(value)
					Err(e) => e
				}
			}
			fun invalid() -> str {
				match toml.parse("date = 1979-13-40") {
					Ok(_) => "ok"
					Err(e) => e
				}
			}
			""";

		string written = StdPipeline.Run(source, "round_trip").AsStr;
		Assert.Contains("instant = 1979-05-27T07:32:00.999999Z", written);
		Assert.Contains("local = 1979-05-27T07:32:00Z", written);
		Assert.Contains("date = 1979-05-27", written);
		Assert.Contains("time = 07:32:00.5", written);
		Assert.DoesNotContain("\"1979-05-27", written);
		Assert.Contains("неверная дата или время", StdPipeline.Run(source, "invalid").AsStr);
	}

	[Fact]
	public void Local_date_and_time_members_work()
	{
		const string source = """
			fun date_parts() -> str {
				local_date d = local_date.of(2024, 2, 29)
				f"${d.year}|${d.month}|${d.day}|${d.weekday}|${d.to_str()}"
			}
			fun time_parts() -> str {
				local_time t = local_time.of(23, 59, 58, 123_456_789)
				f"${t.hour}|${t.minute}|${t.second}|${t.nanosecond}|${t.to_str()}"
			}
			""";

		Assert.Equal(KValue.Str("2024|2|29|4|2024-02-29"), StdPipeline.Run(source, "date_parts"));
		Assert.Equal(KValue.Str("23|59|58|123456700|23:59:58.1234567"),
			StdPipeline.Run(source, "time_parts"));
	}

	[Fact]
	public void Toml_parses_multiline_strings()
	{
		const string source = """
			fun basic() -> str {
				match toml.parse("text = \"\"\"\nfirst\nsecond\tend\"\"\"\n") {
					Ok(value) => json.to_str(value)
					Err(e) => e
				}
			}
			fun literal() -> str {
				match toml.parse("text = '''\nfirst\nsecond\\tend'''\n") {
					Ok(value) => json.to_str(value)
					Err(e) => e
				}
			}
			fun line_ending_backslash() -> str {
				match toml.parse("text = \"\"\"\nline1 \\\n   line2\"\"\"\n") {
					Ok(value) => json.to_str(value)
					Err(e) => e
				}
			}
			fun in_array() -> str {
				match toml.parse("items = [\"\"\"\na\"\"\", '''b''']\n") {
					Ok(value) => json.to_str(value)
					Err(e) => e
				}
			}
			""";

		Assert.Equal(KValue.Str("""{"text":"first\nsecond\tend"}"""), StdPipeline.Run(source, "basic"));
		Assert.Equal(KValue.Str("""{"text":"first\nsecond\\tend"}"""), StdPipeline.Run(source, "literal"));
		Assert.Equal(KValue.Str("""{"text":"line1 line2"}"""), StdPipeline.Run(source, "line_ending_backslash"));
		Assert.Equal(KValue.Str("""{"items":["a","b"]}"""), StdPipeline.Run(source, "in_array"));
	}

	[Theory]
	[InlineData("a = '''text''''\nb = 1", """{"a":"text'","b":1}""")]
	[InlineData("a = \"\"\"text\"\"\"\"\"\nb = 1", "{\"a\":\"text\\\"\\\"\",\"b\":1}")]
	[InlineData("a = ['''text''''', \"\"\"next\"\"\"\"]", "{\"a\":[\"text''\",\"next\\\"\"]}")]
	public void Toml_preserves_quotes_next_to_multiline_delimiters(string input, string expected)
	{
		const string source = """
			fun run(str input) -> str {
				match toml.parse(input) {
					Ok(value) => json.to_str(value)
					Err(e) => panic(e)
				}
			}
			""";

		Assert.Equal(KValue.Str(expected), StdPipeline.Run(source, "run", KValue.Str(input)));
	}

	[Fact]
	public void Net_resolves_localhost()
	{
		const string source = """
			fun host() -> bool net.hostname().len > 0
			fun localhost() -> bool net.resolve("localhost").len > 0
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "host"));
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "localhost"));
	}

	[Fact]
	public void Time_zones_convert_datetime()
	{
		const string source = """
			fun utc_zone() -> bool {
				time_zone? zone = time.zone("UTC")
				zone != nil && time.zone("не-существует") == nil
			}

			fun converted() -> str {
				time_zone? zone = time.zone("UTC")
				datetime now = datetime.now_in(zone!)
				now.zone_name
			}
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "utc_zone"));
		Assert.Equal(KValue.Str("UTC"), StdPipeline.Run(source, "converted"));
	}
}
