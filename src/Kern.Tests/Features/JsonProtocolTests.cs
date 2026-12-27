using Kern.Cli.Infrastructure;
using Kern.Tests.Features.Support;
using Kern.Tests.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class JsonProtocolTests
{
	[Fact]
	public void Field_rules_and_pretty_output_are_local_to_the_derived_type()
	{
		const string source = """
			use kern.derive[derive]
			use kern.derive.protocols[json, builder, clone]
			use kern.json[json_name, json_ignore, json_skip_nil]
			#[derive(json(pretty = true), builder, clone)]
			type profile(#[json_name("fullName")] str name, #[json_skip_nil] str? nick,
				#[json_ignore] str secret = "hidden", #[json_ignore] str? token = nil)
			#[derive(json)]
			type plain(str name)
			fun run() -> bool {
				var p = profile("Bob", nil, "original", "123").clone()
				var text = p.to_json()
				if text != p.to_json_pretty() || !text.contains("\n") || !text.contains("fullName") { ret false }
				if text.contains("nick") || text.contains("secret") || text.contains("token") { ret false }
				var compact = plain("Bob").to_json()
				var present = profile("A", "B").to_json()
				if compact != "{\"name\":\"Bob\"}" || !present.contains("nick") { ret false }
				match profile.from_json("{\"fullName\":\"Bob\",\"secret\":\"injected\",\"token\":\"bad\"}") {
					Ok(copy) => copy.name == p.name && copy.nick == nil && copy.secret == "hidden" && copy.token == nil
					Err(msg) => panic(msg)
				}
			}
			""";
		StdSourcePipeline.Compiles(source);
		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "run"));
	}

	[Fact]
	public void Explicit_compact_preserves_unsigned_integers_and_nullable_fields()
	{
		const string source = """
			use kern.derive.*
			use kern.derive.protocols[json]
			use kern.json.*
			#[derive(json(pretty = false))]
			unit record_data(#[json_name("userId")] u64 id, str? note, #[json_ignore] str? token)
			fun run() -> bool {
				var original = record_data(18446744073709551615u64, nil, "secret")
				var encoded = original.to_json()
				if encoded.contains("\n") || !encoded.contains("\"note\":null") || encoded.contains("secret") { ret false }
				match record_data.from_json(encoded) {
					Ok(copy) => copy.id == original.id && copy.note == nil && copy.token == nil
					Err(msg) => panic(msg)
				}
			}
			""";
		StdSourcePipeline.Compiles(source);
		Assert.Equal(KValue.Bool(true), StdSourcePipeline.Run(source, "run"));
	}

	[Fact]
	public void Ignored_fields_can_use_earlier_constructor_arguments()
	{
		const string source = """
			use kern.derive[derive]
			use kern.derive.protocols[json, builder, clone]
			use kern.json[json_ignore, json_name]
			#[derive(json, builder, clone)]
			type Box(#[json_name("w")] i32 width, #[json_ignore] i32 height = width + 1,
				#[json_ignore] i32 area = width * height)
			fun run() -> i32 {
				match Box.from_json("{\"w\":4,\"height\":100,\"area\":999}") {
					Ok(b) => b.area + Box.builder().width(2).build().clone().area
					Err(e) => panic(e)
				}
			}
			""";
		Assert.Equal(KValue.I32(26), StdSourcePipeline.Run(source, "run"));
	}

	[Theory]
	[InlineData("json(pretty = 1)", "str title", "pretty")]
	[InlineData("json(unknown = true)", "str title", "pretty")]
	[InlineData("json(pretty = true, pretty = false)", "str title", "pretty")]
	[InlineData("json", "#[json_name(\"title\")] str other, str title", "KRN2106")]
	[InlineData("json", "#[json_ignore] str title", "json_ignore")]
	[InlineData("json", "#[json_name(42)] str title", "json_name")]
	[InlineData("json", "#[json_skip_nil(1)] str? title", "json_skip_nil")]
	public void Invalid_options_and_field_attributes_are_diagnosed(string protocol, string fields, string expected)
	{
		string source = $$"""
			use kern.derive[derive]
			use kern.derive.protocols[json]
			use kern.json.*
			#[derive({{protocol}})]
			type item({{fields}})
			""";
		var result = SourceCompiler.CompileFiles([("app.kern", source)], "app", StdPipeline.Catalog(), CompileOptions.Default);
		Assert.False(result.Success);
		Assert.Contains(expected, string.Join('\n', result.ProjectMessages));
	}

	[Fact]
	public void Json_field_attributes_need_an_explicit_import()
	{
		StdPipeline.CompileOrNull("type item(#[json_name(\"x\")] str name)", out var diagnostics);
		Assert.Contains(diagnostics, diagnostic => diagnostic.Message.Contains("use kern.json[json_name]"));
	}
}
