using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// <c>kern.reflection</c> (spec round 18): <c>type</c>, <c>field_info</c>, атрибуты,
/// вызов метода, создание экземпляра и динамический <c>define_type</c>.
/// </summary>
public sealed class ReflectionModuleTests
{
	[Fact]
	public void Instantiate_writes_positional_and_named_arguments_to_class_field_slots()
	{
		const string source = """
			type first_tag(str value)
			type second_tag(str value, str label)
			#[first_tag("one"), second_tag("two", label = "named")]
			type tagged

			fun run() -> str {
				var info = typeof<tagged>()
				var first = info.attribute("first_tag")!.instantiate()
				var second = info.attribute("second_tag")!.instantiate()
				if first is first_tag a && second is second_tag b {
					f"${a.value}/${b.value}/${b.label}"
				} else {
					panic("Ожидались экземпляры атрибутов")
				}
			}
			""";
		Assert.Equal(KValue.Str("one/two/named"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Native_properties_can_be_read_and_written_through_reflection()
	{
		const string source = """
			fun run() -> str {
				var text = typeof<str>()
				var len = text.get_property("len")!
				var cell = shared<i32>(3)
				var cell_type = typeof<shared<i32>>()
				var value = cell_type.get_property("value")!
				value.set(cell, 7)
				f"${len.type.name}/${len.get("abc")}/${text.get("abcd", "len")}/${value.type.name}/${value.get(cell)}"
			}
			""";
		var catalog = StdPipeline.Catalog();
		var module = StdPipeline.Compile(source, catalog).Module;
		var restored = KbcReader.Read(KbcWriter.Write(module));
		var interpreter = new Interpreter(restored, new NativeResolver(catalog));
		Assert.Equal(KValue.Str("i32/3/4/i32/7"), interpreter.Run("run"));
	}

	[Fact]
	public void Read_only_native_property_reports_the_missing_setter()
	{
		const string source = """
			fun run() {
				typeof<str>().get_property("len")!.set("abc", 1)
			}
			""";
		Assert.Contains("только для чтения", StdPipeline.RunPanics(source, "run").Message);
	}

	[Theory]
	[InlineData("shared<i32>(3)", "\"text\"", "ожидает 'i32'")]
	[InlineData("shared<str>(\"text\")", "7", "ожидался получатель типа 'shared<i32>'")]
	public void Native_property_setter_rejects_incompatible_values_and_receivers(string cell, string value, string error)
	{
		string source = $$"""
			fun run() {
				var cell = {{cell}}
				typeof<shared<i32>>().get_property("value")!.set(cell, {{value}})
			}
			""";
		Assert.Contains(error, StdPipeline.RunPanics(source, "run").Message);
	}

	[Fact]
	public void Generic_native_method_keeps_owner_and_method_type_arguments_separate()
	{
		const string source = """
			fun numbers() -> seq<i32> { yield 7 }
			fun run() -> str {
				var method = typeof<seq<i32>>().get_methods("map")[0]
				var mapped = method.make_generic_method([typeof<str>()])
				var values = mapped.call(numbers(), <object>[fun(i32 x) -> str f"n${x}"])
				var advance = typeof<seq<str>>().get_method("next")!
				f"${mapped.return_type.args[0].name}/${advance.call(values, <object>[])}/${mapped.params[0].name}"
			}
			""";

		Assert.Equal(KValue.Str("str/n7/function"), StdPipeline.Run(source, "run"));
	}

	[Theory]
	[InlineData("method.call(numbers(), <object>[])", "make_generic_method")]
	[InlineData("method.make_generic_method([typeof<str>(), typeof<bool>()])", "ожидается аргументов типа")]
	public void Open_native_method_reports_missing_or_extra_type_arguments(string call, string expected)
	{
		string source = $$"""
			fun numbers() -> seq<i32> { yield 7 }
			fun run() -> object {
				var method = typeof<seq<i32>>().get_method("map")!
				{{call}}
			}
			""";

		Assert.Contains(expected, StdPipeline.RunPanics(source, "run").Message);
	}

	[Fact]
	public void Builtin_method_can_be_discovered_and_invoked()
	{
		const string source = """
			fun run() -> str {
				var t = typeof<str>()
				var method = t.get_method("upper")!
				var first = typeof<list<i32>>().get_method("first")!
				f"${t.methods.len > 0}/${method.is_static}/${method.params.len}/${method.call("kern", <object>[])}/${first.call(<i32>[7], <object>[])}"
			}
			""";

		Assert.Equal(KValue.Str("true/false/0/KERN/7"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Full_type_surface_reads_members_and_flags()
	{
		const string source = """
			type entity(str table)

			#[entity("users")]
			type User(str name, i32 age) {
				str email = ""

				fun greet(str who) -> str {
					f"привет ${who}"
				}
			}

			fun run() -> str {
				var t = typeof<User>()
				var u = User("Ян", 30)
				t.set(u, "name", "Аня")
				var fieldValue = t.get_field("name")
				var method = t.get_method("greet")
				f"${t.name}/${t.full_name}/${t.fields.len}/${t.methods.len}|" +
					f"${fieldValue!.get(u)}|${method!.params.len}|${t.get_methods("greet").len}|" +
					f"${t.is_unit}/${t.is_abstract}/${t.is_declared}|${t.has_attribute("entity")}|" +
					f"${t.is_instance(u)}|${t.is_assignable_from(typeof<User>())}"
			}
			""";

		Assert.Equal(
			KValue.Str("User/main.User/3/1|Аня|1|1|false/false/true|true|true|true"),
			StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Module_reflection_lists_types_and_functions()
	{
		const string source = """
			type entity(str table)

			#[entity("users")]
			type User(str name)

			#[entity("users")]
			fun find() -> i32 1

			fun run() -> str {
				var types = reflect.types()
				var functions = reflect.functions()
				f"${types.len > 0}/${reflect.find_type("User") != nil}/" +
					f"${functions.len > 0}/${reflect.find_function("find") != nil}/" +
					f"${reflect.functions_with_attribute("entity").len}/" +
					f"${reflect.module_attributes().len}"
			}
			""";

		Assert.Equal(KValue.Str("true/true/true/true/1/0"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Compile_time_names_cover_properties_methods_and_parents()
	{
		const string source = """
			type Base { i32 id = 1 }
			type User(str name) [Base] {
				str email => ""
				fun greet -> str name
			}

			fun props() -> list<str> property_names<User>()
			fun methods() -> list<str> method_names<User>()
			fun parents() -> list<str> parent_names<User>()
			""";

		Assert.Equal(KValue.I32(1), StdPipeline.Run("fun count() -> i32 property_names<User>().len" + Environment.NewLine + "type User(str name) [Base] { str email => \"\" }" + Environment.NewLine + "type Base { i32 id = 1 }", "count"));
		KValue methods = StdPipeline.Run(source, "methods");
		Assert.True(methods.Ref is Kern.Vm.Values.KList { Count: >= 1 });
		KValue parentList = StdPipeline.Run(source, "parents");
		Assert.True(parentList.Ref is Kern.Vm.Values.KList { Count: 1 });
	}

	[Fact]
	public void Define_type_adds_attributes_and_field_attributes()
	{
		const string source = """
			fun run() -> str {
				var builder = reflect.define_type("Point3").as_unit()
				builder = builder.field("x", f64).field_attribute("column")
				builder = builder.field("y", f64)
				builder = builder.attribute("entity", ["points"])
				var pointType = builder.build()
				var point = pointType.create(<object>[1.0, 2.0])
				f"${pointType.name}/${pointType.fields.len}/${pointType.has_attribute("entity")}/${pointType.get(point, "x")}"
			}
			""";

		Assert.Equal(KValue.Str("Point3/2/true/1"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Property_info_reads_and_sets_fields()
	{
		const string source = """
			type User {
				i32 x = 1
				i32 double => x * 2
			}

			fun run() -> str {
				var t = typeof<User>()
				var u = User()
				var property = t.get_property("double")
				f"${property!.get(u)}/${t.get_field("x")!.get(u)}"
			}
			""";

		Assert.Equal(KValue.Str("2/1"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Method_info_calls_static_functions_and_exposes_params()
	{
		const string source = """
			fun add(i32 a, i32 b) -> i32 a + b

			fun run() -> str {
				var info = reflect.find_function("add")
				f"${info!.params.len}/${info!.call_static([2, 3])}"
			}
			""";

		Assert.Equal(KValue.Str("2/5"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Method_info_calls_native_functions_used_by_module()
	{
		const string source = """
			fun run() -> str {
				var shown = to_debug(41)
				var info = reflect.find_function("to_debug")
				f"${shown}/${info != nil}/${info!.call_static([42])}"
			}
			""";

		Assert.Equal(KValue.Str("41/true/42"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Type_fields_attributes_and_method_call()
	{
		const string source = """
			type entity(str table)
			type column(str name)

			#[entity("users")]
			type User(str name, i32 age) {
				#[column("mail")]
				str email = ""

				fun greet(str who) -> str {
					ret f"Привет, ${who}, я ${name}"
				}
			}

			fun run() -> str {
				var t = typeof<User>()
				var u = User("Ян", 30)
				var m = t.get_method("greet")
				var v = t.create(<object>["Аня", 25])
				f"${t.name}|${m!.call(u, ["мир"])}|${t.get(v, "name")}|${t.has_attribute("entity")}"
			}
			""";

		Assert.Equal(
			KValue.Str("User|Привет, мир, я Ян|Аня|true"),
			StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Compile_time_meta_returns_lists_and_flags()
	{
		const string source = """
			type entity(str table)

			#[entity("users")]
			type User(str name, i32 age)

			fun names() -> list<str> field_names<User>()
			fun attrs() -> list<str> attribute_names<User>()
			fun has() -> bool has_attribute<User>("entity")
			""";

		KValue names = StdPipeline.Run(source, "names");
		Assert.Equal(2, names.Ref is Kern.Vm.Values.KList list ? list.Count : -1);
		Assert.Equal(
			KValue.Str("entity"),
			StdPipeline.Run(source, "attrs").Ref is Kern.Vm.Values.KList{ Count: 1 } attributes
				? attributes[0]
				: KValue.Nil);
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "has"));
	}

	[Fact]
	public void Type_reflection_sees_inherited_fields_and_methods()
	{
		const string source = """
			type Base {
				i32 x = 1

				fun describe() -> i32 x
			}

			type Child()[Base] {
				i32 y = 2
			}

			fun run() -> str {
				var info = typeof<Child>()
				var child = Child()
				f"${info.fields.len}/${info.get_method("describe") != nil}/" +
					f"${info.get_methods("describe").len}/${info.get(child, "x")}"
			}
			""";

		Assert.Equal(KValue.Str("2/true/1/1"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Define_type_supports_methods_and_properties()
	{
		const string source = """
			fun run() -> str {
				list<object> no_params = []
				list<object> no_args = []
				var builder = reflect.define_type("Point").as_unit().field("x", f64)
				builder = builder.method("double", no_params, f64, fun (object self) -> f64 42.0)
				builder = builder.property("value", f64, fun (object self) -> f64 7.0)
				builder = builder.property("value2", f64, fun (object self) -> f64 1.0,
					fun (object self, f64 v) { })
				var pointType = builder.build()
				var point = pointType.create(<object>[1.0])
				var method = pointType.get_method("double")
				var property = pointType.get_property("value")
				f"${pointType.methods.len}/${pointType.properties.len}/" +
					f"${method!.call(point, no_args).to_str()}/${property!.get(point).to_str()}/" +
					f"${method!.params.len}/${method!.return_type.name}"
			}
			""";

		Assert.Equal(KValue.Str("1/2/42/7/0/f64"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Define_type_property_setter_runs()
	{
		const string source = """
			fun run() -> str {
				var stored = 1.0
				var builder = reflect.define_type("Point").as_unit().field("x", f64)
				builder = builder.property("value", f64,
					fun (object self) -> f64 stored,
					fun (object self, f64 v) { stored = v })
				var pointType = builder.build()
				var point = pointType.create(<object>[0.0])
				var property = pointType.get_property("value")
				property!.set(point, 9.0)
				property!.get(point).to_str()
			}
			""";

		Assert.Equal(KValue.Str("9"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Define_type_at_runtime_creates_objects()
	{
		const string source = """
			fun run() -> str {
				var builder = reflect.define_type("Point3").as_unit()
				builder = builder.field("x", f64).field("y", f64).field("z", f64)
				var pointType = builder.build()
				var point = pointType.create(<object>[1.0, 2.0, 3.0])
				f"${pointType.get(point, "z")}"
			}
			""";

		Assert.Equal(KValue.Str("3"), StdPipeline.Run(source, "run"));
	}
}
