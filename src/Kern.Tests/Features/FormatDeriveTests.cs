using Kern.Tests.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class FormatDeriveTests
{
	[Theory]
	[InlineData("dict")]
	[InlineData("json")]
	[InlineData("yaml")]
	[InlineData("toml")]
	[InlineData("xml")]
	public void Format_round_trips_without_other_derives(string format)
	{
		string protocols = format == "dict" ? "to_dict, from_dict" : format;
		string source = $$"""
			use kern.derive[derive]
			use kern.derive.protocols[{{protocols}}]
			#[derive({{protocols}})]
			type item(str name, i32 count, bool active)
			fun run() -> bool {
				var original = item("a < & > b", 42, true)
				match item.from_{{format}}(original.to_{{format}}()) {
					Ok(v) => v.name == original.name && v.count == 42 && v.active
					Err(msg) => panic(msg)
				}
			}
			""";
		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "run"));
	}

	[Fact]
	public void Typed_dictionary_preserves_values_and_pretty_json_decodes_generic_units()
	{
		const string source = """
			use kern.derive[derive]
			use kern.derive.protocols[to_dict, from_dict, json]
			#[derive(to_dict, from_dict, json)]
			unit box<T>(T value)
			fun run() -> i32 {
				var b = box<i32>(9)
				if b.to_dict()["value"] !is i32 { ret -1 }
				match box.from_json<i32>(b.to_json_pretty()) {
					Ok(copy) => copy.value
					Err(msg) => panic(msg)
				}
			}
			""";
		Assert.Equal(KValue.I32(9), StdSourcePipeline.Run(source, "run"));
	}

	[Fact]
	public void Invalid_or_incomplete_input_returns_errors()
	{
		const string source = """
			use kern.derive[derive]
			use kern.derive.protocols[from_dict, json, yaml, toml, xml]
			#[derive(from_dict, json, yaml, toml, xml)]
			type item(i32 count)
			fun failed(result<item, str> value) -> bool {
				match value { Err(_) => true Ok(_) => false }
			}
			fun run() -> bool {
				failed(item.from_dict(<str: object>[])) &&
				failed(item.from_dict(<str: object>["count": "bad"])) &&
				failed(item.from_json("{")) &&
				failed(item.from_yaml("count: bad")) &&
				failed(item.from_toml("count = ")) &&
				failed(item.from_xml("<other/>")) &&
				failed(item.from_xml("<item/>")) &&
				failed(item.from_xml("<item><count>not a number</count></item>"))
			}
			""";
		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "run"));
	}
}
