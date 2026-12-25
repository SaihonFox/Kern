using Kern.Binding.Catalog;
using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli;
using Kern.Compiler.CodeGen;
using Kern.Compiler.Compilation;
using Kern.Std;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// <c>use dotnet</c>: статические поля/константы, свойства, перечисления, интерфейсы,
/// произвольные делегаты и результаты <c>Task&lt;T&gt;</c>/<c>ValueTask&lt;T&gt;</c>
/// (spec §12.10).
/// </summary>
[Collection("timing")]
public sealed class DotnetInteropSignaturesTests
{
	[Fact]
	public void Static_fields_constants_and_enum_values_are_imported()
	{
		var output = Run("""
			use dotnet.System[String, Math, Int32, Guid, TimeSpan, DateTime]
			use dotnet.System.IO[FileMode]
			use dotnet.System.Text.RegularExpressions[Regex, RegexOptions]

			fun main {
				println(String.Empty.len)
				println(Math.PI > 3.0)
				println(Int32.MaxValue == 2147483647)
				println(Guid.Empty.ToString().len)
				println(TimeSpan.Zero.TotalSeconds == 0.0)
				println(DateTime.MinValue.Year == 1)
				println(FileMode.Create == FileMode.Create)
				println(FileMode.Create == FileMode.OpenOrCreate)
				println(Regex.IsMatch("ABC", "abc", RegexOptions.IgnoreCase))
			}
			""");

		Assert.Equal("0\ntrue\ntrue\n36\ntrue\ntrue\ntrue\nfalse\ntrue\n", output);
	}

	[Fact]
	public void Static_property_getters_work_through_type_names()
	{
		var output = Run("""
			use dotnet.System[Double, IFormatProvider, DateTime]
			use dotnet.System.Globalization[CultureInfo]

			fun main {
				var culture = CultureInfo.InvariantCulture
				println(culture.Name.len)
				println(Double.Parse("1.5", culture) > 1.4)
				println(DateTime.Now.Year > 2000)
			}
			""");

		Assert.Equal("0\ntrue\ntrue\n", output);
	}

	[Fact]
	public void Imported_interface_parents_accept_derived_imported_types()
	{
		var output = Run("""
			use dotnet.System.Collections.Generic[List, IEnumerable]

			fun main {
				var source = List<i32>()
				source.Add(1)
				source.Add(2)
				var copy = List<i32>()
				copy.AddRange(source)
				IEnumerable<i32> view = source
				var other = List<i32>()
				other.AddRange(view)
				println(copy.Count)
				println(other.Count)
			}
			""");

		Assert.Equal("2\n2\n", output);
	}

	[Fact]
	public void Task_and_value_task_results_are_awaited_with_values()
	{
		var output = Run("""
			use dotnet.System.Threading.Tasks[Task]
			use dotnet.Kern.Tests.Features.Support[ClrAsyncHelper]

			async fun main {
				var from_task = await Task.Run(fun() -> i32 40 + 2)
				var from_value_task = await ClrAsyncHelper.AnswerAsync(41)
				var greeting = await ClrAsyncHelper.Greeting()
				println(from_task)
				println(from_value_task)
				println(greeting)
			}
			""");

		Assert.Equal("42\n42\nhi\n", output);
	}

	[Fact]
	public void Clr_array_results_round_trip_as_kern_arrays()
	{
		var output = Run("""
			use dotnet.System.Text[Encoding]

			fun main {
				var bytes = Encoding.UTF8.GetBytes("abc")
				println(bytes.len)
				println(bytes[0])
				println(Encoding.UTF8.GetString(bytes))
			}
			""");

		Assert.Equal("3\n97\nabc\n", output);
	}

	[Fact]
	public void Custom_delegate_parameters_map_through_Invoke()
	{
		var output = Run("""
			use dotnet.System.Text.RegularExpressions[Regex, Match, MatchEvaluator]

			fun main {
				var text = Regex.Replace("a1b2", "[0-9]", fun(Match m) -> str "[" + m.Value + "]")
				println(text)
			}
			""");

		Assert.Equal("a[1]b[2]\n", output);
	}

	[Fact]
	public void Saved_kbc_restores_static_field_and_property_keys()
	{
		const string source = """
			use dotnet.System[String, Math, Guid, DateTime]
			use dotnet.System.IO[FileMode]

			fun probe() -> bool {
				String.Empty.len == 0 &&
					Math.PI > 3.0 &&
					Guid.Empty.ToString().len == 36 &&
					FileMode.Create == FileMode.Create &&
					DateTime.Now.Year > 2000
			}
			""";
		NativeCatalog imported = DotnetImport.Apply(StdPipeline.Catalog(), [source]);
		ProjectCompileResult project = ProjectCompiler.Compile(
			[new ProjectSourceFile("main.kern", source)],
			"app",
			imported);
		Assert.True(project.Success, string.Join(
			Environment.NewLine,
			project.Diagnostics.Select(item => $"{item.Path}: {item.Diagnostic.Code} {item.Diagnostic.Message}")));

		var generated = new CodeGenerator().Generate(project.Module!, project.Bundle);
		Assert.DoesNotContain(generated.Diagnostics, diagnostic => diagnostic.IsError);
		KbcModule restored = KbcReader.Read(KbcWriter.Write(generated.Module));

		// Резолвер без импортированного каталога: ключи `dotnet:` восстанавливаются
		// рефлексией, как при запуске сохранённой программы.
		var value = new Interpreter(restored, new NativeResolver(StdPipeline.Catalog())).Run("probe");
		Assert.Equal(KValue.Bool(true), value);
	}

	private static string Run(string source)
	{
		string directory = Path.Combine(Path.GetTempPath(), $"kern-dotnet-sig-{Guid.NewGuid():N}");
		Directory.CreateDirectory(directory);
		string file = Path.Combine(directory, "main.kern");
		File.WriteAllText(file, source, new System.Text.UTF8Encoding(false));
		try
		{
			var output = new StringWriter();
			var error = new StringWriter();
			TextWriter previous = Console.Out;
			Console.SetOut(output);
			int code;
			try
			{
				code = KernCli.Run(["run", file], output, error);
			}
			finally
			{
				Console.SetOut(previous);
			}

			Assert.True(code == 0, error.ToString());
			Assert.Equal(string.Empty, error.ToString());
			return output.ToString().Replace("\r\n", "\n");
		}
		finally
		{
			Directory.Delete(directory, recursive: true);
		}
	}
}
