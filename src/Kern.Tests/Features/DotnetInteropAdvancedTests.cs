using Kern.Binding.Catalog;
using Kern.Cli;
using Kern.Vm.Native;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// <c>use dotnet</c>: открытые generic-типы BCL, <c>params</c>-развёртывание,
/// <c>ref</c>/<c>out</c>-параметры и делегаты (spec §12.10).
/// </summary>
[Collection("timing")]
public sealed class DotnetInteropAdvancedTests
{
	[Fact]
	public void Open_generic_type_imports_members_and_delegates()
	{
		Type? list = DotnetCatalog.FindType("System.Collections.Generic.List");
		Assert.NotNull(list);
		NativeCatalog catalog = DotnetCatalog.Import(Support.StdPipeline.Catalog(), [list!]);

		Assert.Contains(catalog.Types, type => type.Name == "List" && type.GenericArity == 1);
		Assert.Contains(catalog.Functions, function => function.Name == "Add" && function.SelfType == "List<T>");
		Assert.Contains(catalog.Functions, function => function.Name == "Count" && function.Kind == NativeMemberKind.PropertyGet);
		Assert.Contains(catalog.Functions, function => function.Name == "ForEach");
		Assert.Contains(catalog.Functions, function =>
			function.Name == "ConvertAll" &&
			function.MethodGenericParameters.Count == 1 &&
			function.GenericParameters.Count == 2);
	}

	[Fact]
	public void Open_generic_List_is_usable()
	{
		var output = Run("""
			use dotnet.System.Collections.Generic[List]

			fun main {
				List<i32> xs = List<i32>()
				xs.Add(1)
				xs.Add(2)
				println(xs.Count)
				println(xs.Contains(2))
			}
			""");

		Assert.Equal("2\ntrue\n", output);
	}

	[Fact]
	public void Open_generic_Dictionary_is_usable()
	{
		var output = Run("""
			use dotnet.System.Collections.Generic[Dictionary]

			fun main {
				Dictionary<str, i32> d = Dictionary<str, i32>()
				d.Add("a", 1)
				println(d.Count)
				println(d.ContainsKey("a"))
				println(d.ContainsKey("b"))
			}
			""");

		Assert.Equal("1\ntrue\nfalse\n", output);
	}

	[Fact]
	public void Generic_instance_method_is_usable()
	{
		var output = Run("""
			use dotnet.System.Collections.Generic[List]

			fun main {
				List<i32> xs = List<i32>()
				xs.Add(1)
				xs.Add(2)
				List<str> ys = xs.ConvertAll(fun(i32 x) -> str if x == 2 "two" else "other")
				println(ys.Count)
				println(ys.Contains("two"))
			}
			""");

		Assert.Equal("2\ntrue\n", output);
	}

	[Fact]
	public void Generic_instance_method_takes_explicit_type_argument()
	{
		var output = Run("""
			use dotnet.System.Collections.Generic[List]

			fun main {
				List<i32> xs = List<i32>()
				xs.Add(1)
				xs.Add(2)
				List<str> ys = xs.ConvertAll<str>(fun(i32 x) -> str if x == 1 "one" else "two")
				println(ys.Count)
				println(ys.Contains("one"))
			}
			""");

		Assert.Equal("2\ntrue\n", output);
	}

	[Fact]
	public void Open_generic_type_accepts_kern_class_argument()
	{
		var output = Run("""
			use dotnet.System.Collections.Generic[List]

			type Point {
				i32 x = 1
			}

			fun main {
				List<Point> xs = List<Point>()
				var point = Point()
				xs.Add(point)
				println(xs.Count)
				println(xs.Contains(point))
				println(xs.IndexOf(point))
			}
			""");

		Assert.Equal("1\ntrue\n0\n", output);
	}

	[Fact]
	public void Generic_static_method_takes_explicit_type_arguments()
	{
		var output = Run("""
			use dotnet.System[Activator]

			fun main {
				println(Activator.CreateInstance<i32>())
			}
			""");

		Assert.Equal("0\n", output);
	}

	[Fact]
	public void Params_accepts_variadic_arguments()
	{
		var output = Run("""
			use dotnet.System[String]

			fun main {
				println(String.Join("-", "a", "b", "c"))
			}
			""");

		Assert.Equal("a-b-c\n", output);
	}

	[Fact]
	public void Explicit_array_still_binds_to_params()
	{
		var output = Run("""
			use dotnet.System[String]

			fun main {
				array<str> parts = <str>["a", "b"]
				println(String.Join("+", parts))
			}
			""");

		Assert.Equal("a+b\n", output);
	}

	[Fact]
	public void ByRef_out_parameter_writes_back()
	{
		var output = Run("""
			use dotnet.System[Int32]

			fun main {
				i32 value = 0
				bool ok = Int32.TryParse("42", *value)
				println(ok)
				println(value)
			}
			""");

		Assert.Equal("true\n42\n", output);
	}

	[Fact]
	public void Kern_function_becomes_Action_delegate()
	{
		var output = Run("""
			use dotnet.System.Collections.Generic[List]

			fun main {
				List<i32> xs = List<i32>()
				xs.Add(1)
				xs.Add(2)
				xs.ForEach(fun(i32 x) { println(x) })
			}
			""");

		Assert.Equal("1\n2\n", output);
	}

	[Fact]
	public void Kern_function_becomes_Predicate_delegate()
	{
		var output = Run("""
			use dotnet.System.Collections.Generic[List]

			fun main {
				List<i32> xs = List<i32>()
				xs.Add(1)
				xs.Add(2)
				println(xs.Find(fun(i32 x) -> bool x > 1))
				println(xs.Exists(fun(i32 x) -> bool x == 1))
			}
			""");

		Assert.Equal("2\ntrue\n", output);
	}

	[Fact]
	public void Clr_delegate_becomes_callable_kern_function()
	{
		var output = Run("""
			use dotnet.Kern.Tests.Features.Support[ClrDelegateHelper]

			fun main {
				var twice = ClrDelegateHelper.Twice()
				println(twice(21))
				var constant = ClrDelegateHelper.Constant(7)
				println(constant())
			}
			""");

		Assert.Equal("42\n7\n", output);
	}

	[Fact]
	public void Clr_delegate_round_trips_through_kern_lambda()
	{
		var output = Run("""
			use dotnet.Kern.Tests.Features.Support[ClrDelegateHelper]

			fun main {
				var twice = ClrDelegateHelper.Twice()
				var plus_one = ClrDelegateHelper.Compose(fun(i32 x) -> i32 x + 1, twice)
				println(plus_one(10))
				println(ClrDelegateHelper.Apply(twice, 5))
			}
			""");

		Assert.Equal("22\n10\n", output);
	}

	[Fact]
	public void Clr_action_delegate_runs_from_kern()
	{
		var output = Run("""
			use dotnet.Kern.Tests.Features.Support[ClrDelegateHelper]

			fun main {
				var echo = ClrDelegateHelper.Echo()
				echo("hi")
			}
			""");

		Assert.Equal("hi\n", output);
	}

	[Fact]
	public void Clr_delegate_works_as_native_callback()
	{
		var output = Run("""
			use dotnet.Kern.Tests.Features.Support[ClrDelegateHelper]

			fun main {
				var twice = ClrDelegateHelper.Twice()
				var xs = [1, 2, 3]
				list<i32> mapped = xs.map(twice)
				loop x in mapped { println(x) }
			}
			""");

		Assert.Equal("2\n4\n6\n", output);
	}

	private static string Run(string source)
	{
		string directory = Path.Combine(Path.GetTempPath(), $"kern-dotnet-{Guid.NewGuid():N}");
		Directory.CreateDirectory(directory);
		string file = Path.Combine(directory, "main.kern");
		System.IO.File.WriteAllText(file, source, new System.Text.UTF8Encoding(false));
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
