using Kern.Binding.Resolution;
using Kern.Cli.Infrastructure;
using Kern.Runtime.Color;
using Kern.Runtime.Diff;
using Kern.Runtime.Image;
using Kern.Runtime.Json;
using Kern.Runtime.Markdown;
using Kern.Runtime.Num;
using Kern.Runtime.Text;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class StdExpansionTests
{
	[Fact]
	public void Color_scales_contrast_and_validation()
	{
		Assert.Equal("#FF0000", ColorApi.Hsl(360, 1, .5).ToString());
		Assert.Equal("#00FF00", ColorApi.Hsv(120, 1, 1).ToString());
		Assert.Equal("#FFFFFF", ColorApi.Oklch(1, 0, 0).ToString());
		Assert.Equal("#AABBCCDD", ColorApi.Hex("#abcd").ToString());
		Assert.Throws<KernPanic>(() => ColorApi.Rgb(256, 0, 0));
		Assert.Equal(3, ((KList)ColorMembers.Gradient(new KNativeBox(ColorApi.Hex("#000")), ColorApi.Hex("#fff"), 3).Ref!).Count);
		Assert.Equal(21, StdPipeline.Run("""
			use kern.color.*
			fun ratio() -> f64 color.hex("#000").contrast(color.rgb(255,255,255))
			""", "ratio").AsF64, 10);
	}

	[Theory]
	[InlineData(".png")]
	[InlineData(".webp")]
	[InlineData(".jpg")]
	public void Image_roundtrip_and_immutable_operations(string extension)
	{
		string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + extension);
		try
		{
			var blank = new KNativeBox(ImageApi.Create(8, 6, ColorApi.Hex("#fff")));
			var marked = new KNativeBox(BitmapMembers.Rect(blank, 0, 0, 3, 3, ColorApi.Hex("#000")));
			Assert.Equal("#FFFFFF", BitmapMembers.Pixel(blank, 0, 0).ToString());
			Assert.Equal("#000000", BitmapMembers.Pixel(marked, 0, 0).ToString());
			Assert.Equal(6, BitmapMembers.Rotate(marked, 90).Width);
			Assert.Equal(4, BitmapMembers.Thumbnail(marked, 4, 4).Width);
			Assert.Throws<KernPanic>(() => BitmapMembers.Crop(blank, 4, 3, 8, 6));
			Assert.True(BitmapMembers.Save(marked, path).IsOk);
			var loaded = ImageApi.Open(path).Ok;
			Assert.True(ImageApi.Exif(path).IsOk);
			Assert.Equal(8, loaded.Width);
			Assert.Equal(6, loaded.Height);
			Assert.True(loaded.Pixels[0].Red < 50);
		}
		finally { File.Delete(path); }
	}

	[Fact]
	public void Image_open_and_save_work_from_Kern()
	{
		string path = Path.Combine(Path.GetTempPath(), $"kern-{Guid.NewGuid():N}.png");
		try
		{
			var value = StdPipeline.Run("""
				use kern.image.*
				use kern.color.*
				fun roundtrip(str path) -> i32 {
					var img = image.create(4, 2, color.rgb(20, 40, 60))
					match img.save(path) {
						Err(reason) => panic(reason)
						Ok(_) => match image.open(path) {
							Ok(loaded) => loaded.width
							Err(reason) => panic(reason)
						}
					}
				}
				""", "roundtrip", KValue.Str(path));
			Assert.Equal(KValue.I32(4), value);
		}
		finally { File.Delete(path); }
	}

	[Fact]
	public void Markdown_and_diffs_use_actual_documents()
	{
		Assert.Contains("<strong>Kern</strong>", MarkdownApi.ToHtml("**Kern**"));
		Assert.Equal("Kern", MarkdownApi.ToText("**Kern**").Trim());
		Assert.DoesNotContain("<script>", MarkdownApi.ToHtml("<script>x</script>"));
		var diff = new KNativeBox(DiffApi.Lines("hello\nold\n", "hello\nnew\n"));
		Assert.Contains("-old", LineMembers.Unified(diff));
		Assert.Contains("+new", LineMembers.Unified(diff));
		Assert.Equal("age", StdPipeline.Run("""
			use kern.diff.*
			unit person(i32 age)
			fun check() -> str diff.objects(person(10), person(20))[0].name
			""", "check").AsStr);
	}

	[Fact]
	public void Query_schema_and_patch_return_results()
	{
		Assert.Equal("[2]", JsonApi.Query("[1,2,3]", "$[1]").Ok);
		Assert.Equal("[]", JsonApi.Query("{}", "$.missing").Ok);
		Assert.True(JsonApi.Query("[", "$").IsErr);
		Assert.Equal("[4]", JsonApi.Patch("[1]", """[{"op":"replace","path":"/0","value":4}]""").Ok);
		Assert.True(JsonApi.Patch("{}", """[{"op":"remove","path":"/missing"}]""").IsErr);
		Assert.False(JsonApi.ValidateSchema("1", """{"type":"string"}""").Ok);
		Assert.True(JsonApi.ValidateSchema("1", """{"type":"integer"}""").Ok);
		Assert.True(JsonApi.ValidateSchema("1", "{").IsErr);
	}

	[Fact]
	public void Patch_reads_source_before_destination_and_distinguishes_null_from_missing_values()
	{
		const string operations = """
			[
				{"op":"add","path":"/a","value":2},
				{"op":"copy","from":"/a","path":"/b"},
				{"op":"move","from":"/a","path":"/c"},
				{"op":"test","path":"/c","value":2},
				{"op":"remove","path":"/c"},
				{"op":"replace","path":"/b","value":null}
			]
			""";
		Assert.Equal("""{"b":null}""", JsonApi.Patch("{}", operations).Ok);
		Assert.True(JsonApi.Patch("{}", """[{"op":"add","path":"/a"}]""").IsErr);
		Assert.True(JsonApi.Patch("{}", """[{"op":"move","path":"/a"}]""").IsErr);
	}

	[Fact]
	public void Thin_svd_reconstructs_wide_matrix_and_pca_centers()
	{
		Assert.Equal(2, StdPipeline.Run("""
			use kern.num.*
			fun minimum() -> f64 num.minimize(fun(f64 x) -> f64 (x - 2.0) ** 2.0, -10.0, 10.0)
			""", "minimum").AsF64, 8);
		double[][] input = [[1, 2, 3], [4, 5, 6]];
		var svd = NumApi.Svd(NumApi.MatrixValue(input));
		Assert.Equal(2, svd.Values.Length);
		for (int i = 0; i < 2; i++)
			for (int j = 0; j < 3; j++)
				Assert.Equal(input[i][j], Enumerable.Range(0, 2)
					.Sum(k => svd.U[i][k] * svd.Values[k] * svd.Vt[k][j]), 9);
		var pca = NumApi.Pca(NumApi.MatrixValue(input), 1);
		Assert.Equal(1, pca.Ratio[0], 10);
		Assert.Equal(0, pca.Scores.Sum(row => row[0]), 10);
		Assert.Throws<KernPanic>(() => NumApi.Pca(NumApi.MatrixValue(input), 2));
	}

	[Fact]
	public void Fuzzy_search_accounts_for_insertions_and_deletions()
	{
		Assert.Equal(1, TextModule.FuzzyDistance("xxabcdeyy", "abde"));
		Assert.True(TextModule.FuzzyContains("xxabdeyy", "abcde", 1));
		Assert.False(TextModule.FuzzyContains("xxabdeyy", "abcde", 0));
	}

	[Fact]
	public void Reflection_describes_simple_expression_and_branches()
	{
		const string source = """
			fun square(i32 n) -> i32 n * n
			fun conditional(i32 n) -> i32 if n < 0 { 0 } else { n }
			fun inspect() -> bool {
				var a = reflect.find_function("square") ?: ret false
				var b = reflect.find_function("conditional") ?: ret false
				var root = a.expression ?: ret false
				root.value == "Mul" && root.children.len == 2 && (b.expression?.kind ?: "") == "if" && a.source_line == 1 && a.source_file.ends_with("info.kern")
			}
			""";
		var result = SourceCompiler.Compile(new ProjectSources("app", ".", [("src/info.kern", source)]));
		Assert.True(result.Success, result.FailureMessage ?? string.Join("\n", result.ProjectMessages));
		var vm = new Interpreter(result.Program!.Module, new NativeResolver(result.Program.Catalog));
		Assert.True(vm.Run("inspect").AsBool);
	}
}
