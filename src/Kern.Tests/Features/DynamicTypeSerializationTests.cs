using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Декларативные <c>reflect.define_type</c>: константная цепочка попадает в
/// <c>TypePool</c> и переживает <c>.kbc</c>; цепочки с методами/переменными остаются
/// runtime-only (spec §18, <c>docs/KNOWN_ISSUES.md</c>).
/// </summary>
public sealed class DynamicTypeSerializationTests
{
	private static KbcModule Compile(string source) => StdPipeline.Compile(source).Module;

	private static Interpreter Loaded(KbcModule module) =>
		new(KbcReader.Read(KbcWriter.Write(module)), new NativeResolver(StdPipeline.Catalog()));

	[Fact]
	public void Constant_type_is_available_before_builder_and_open_generic_fields_are_deferred()
	{
		const string source = """
			fun declare_schema() {
				reflect.define_type("Schema").field("names", typeof<list<str>>()).build()
			}
			fun late<T>() {
				reflect.define_type("Late").field("items", typeof<list<T>>()).build()
			}
			fun lookup() -> str reflect.find_type("Schema")!.name
			fun create_late() { late<i32>() }
			""";

		Interpreter interpreter = Loaded(Compile(source));
		Assert.Equal(KValue.Str("Schema"), interpreter.Run("lookup"));
		Assert.DoesNotContain(interpreter.Module.TypePool, type => type.Name == "Late");
		interpreter.Run("create_late");
		Assert.Equal("list<i32>", interpreter.Module.FindType("Late")!.Fields[0].Type.Canonical);
		interpreter.Run("declare_schema");
		Assert.Equal("list<str>", interpreter.Module.FindType("Schema")!.Fields[0].Type.Canonical);
	}

	[Fact]
	public void Constant_chain_is_emitted_and_survives_round_trip()
	{
		const string source = """
			type Base {
				i32 id = 0
			}

			fun main() {
				reflect.define_type("Child").as_unit()
					.parent(typeof<Base>())
					.field("x", f64)
					.field_attribute("column")
					.attribute("entity", ["children"])
					.build()
			}
			""";

		KbcModule module = Compile(source);
		TypeDef child = Assert.Single(module.TypePool, type => type.Name == "Child");
		Assert.Equal("Child", child.FullName);
		Assert.Equal(TypeDefKind.Unit, child.Kind);
		Assert.Equal(["id", "x"], child.Fields.Select(field => field.Name));
		Assert.Equal(["i32", "f64"], child.Fields.Select(field => field.Type.Canonical));
		Assert.Equal("column", Assert.Single(child.Fields[1].Attributes).Name);
		Assert.Equal(["main.Base"], child.Parents.Select(parent => parent.Canonical));
		AttributeUse entity = Assert.Single(child.Attributes);
		Assert.Equal("entity", entity.Name);
		Assert.Equal(KConst.Str("children"), Assert.Single(entity.Args));

		TypeDef stored = Assert.Single(
			Loaded(module).Module.TypePool, type => type.Name == "Child");
		Assert.Equal(["id", "x"], stored.Fields.Select(field => field.Name));
		Assert.Equal(["main.Base"], stored.Parents.Select(parent => parent.Canonical));
		Assert.Equal("column", Assert.Single(stored.Fields[1].Attributes).Name);
		Assert.Equal(KConst.Str("children"), Assert.Single(Assert.Single(stored.Attributes).Args));
	}

	[Fact]
	public void Declared_type_is_visible_after_loading_and_build_reuses_it()
	{
		const string source = """
			fun run() -> str {
				reflect.define_type("P").as_unit().field("x", f64).field("y", i32).build()
				var found = reflect.find_type("P")!
				var declared = found.is_declared
				var fields = found.fields.len
				var instance = found.create(<object>[1.5, 7])
				var created = found.get(instance, "y")
				var rebuilt = reflect.define_type("P").as_unit().field("x", f64).field("y", i32).build()
				f"${declared}/${fields}/${created}/${rebuilt.name}"
			}
			""";

		Interpreter interpreter = Loaded(Compile(source));
		Assert.Equal(KValue.Str("true/2/7/P"), interpreter.Run("run"));
		// build() переиспользовал декларативный TypeDef: дубликата в пуле нет.
		Assert.Single(interpreter.Module.TypePool, type => type.Name == "P");
	}

	[Fact]
	public void Chain_with_method_stays_runtime_only_and_still_works()
	{
		const string source = """
			fun run() -> str {
				var t = reflect.define_type("Q").as_unit().field("x", f64)
					.method("double", <object>[], f64, fun (object self) -> f64 2.0)
					.build()
				var value = t.create(<object>[3.0])
				var method = t.get_method("double")
				f"${t.name}/${t.fields.len}/${method!.call(value, <object>[]).to_str()}"
			}
			""";

		KbcModule module = Compile(source);
		Assert.DoesNotContain(module.TypePool, type => type.Name == "Q");

		Interpreter interpreter = new(module, new NativeResolver(StdPipeline.Catalog()));
		Assert.Equal(KValue.Str("Q/1/2"), interpreter.Run("run"));
		Assert.Single(interpreter.Module.TypePool, type => type.Name == "Q");
	}

	[Fact]
	public void Chain_with_variable_name_stays_runtime_only()
	{
		const string source = """
			fun run() -> str {
				str name = "Named"
				var t = reflect.define_type(name).as_unit().field("x", f64).build()
				f"${t.name}/${t.fields.len}"
			}
			""";

		KbcModule module = Compile(source);
		Assert.DoesNotContain(module.TypePool, type => type.Name == "Named");
		Assert.Equal(KValue.Str("Named/1"), StdPipeline.Run(source, "run"));
	}

	[Fact]
	public void Non_constant_type_argument_bails_out_to_runtime_only()
	{
		const string source = """
			fun run() -> str {
				var fieldType = typeof<f64>()
				var t = reflect.define_type("R").as_unit().field("x", fieldType).build()
				var value = t.create(<object>[5.0])
				f"${t.name}/${t.fields.len}/${t.get(value, "x").to_str()}"
			}
			""";

		KbcModule module = Compile(source);
		Assert.DoesNotContain(module.TypePool, type => type.Name == "R");
		Assert.Equal(KValue.Str("R/1/5"), StdPipeline.Run(source, "run"));
	}
}
