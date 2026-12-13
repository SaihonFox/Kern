using Kern.Binding.Resolution;
using Kern.Lib.Db.Sqlite;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class OrmQueryTests
{
	private static KValue Run(string body)
	{
		string source = $$"""
			use kern.db.sqlite[sqlite]
			use kern.db[orm, table]

			unit person(i64 id, str name, i32 age)

			fun probe(sqlite db) -> str {
				table<person> people = orm.table<person>(db)
				_ = people.create()
				_ = people.insert(person(0, "Ann", 28))
				_ = people.insert(person(0, "Ben", 34))
				_ = people.insert(person(0, "Cara", 14))
				var query = people.query()
				{{body}}
			}
			""";
		var catalog = StdPipeline.Catalog(typeof(KernSqlite).Assembly);
		var program = StdPipeline.Compile(source, catalog);
		var interpreter = new Interpreter(program.Module, new NativeResolver(catalog));
		using var db = new KernSqlite(interpreter, ":memory:");
		return interpreter.Run("probe", KValue.Obj(new KNativeBox(db)));
	}

	[Fact]
	public void Query_preserves_types_orders_and_paginates_without_mutation()
	{
		var result = Run("""
			var adults = query.where("age", ">=", 18).order_by_desc("age")
			var page = adults.offset(1).limit(1)
			match page.all() {
				Ok(rows) => match adults.count() {
					Ok(n) => f"${rows[0].name}:${n}"
					Err(e) => e
				}
				Err(e) => e
			}
			""");
		Assert.Equal(KValue.Str("Ann:2"), result);
	}

	[Theory]
	[InlineData("u.age >= 18")]
	[InlineData("u.age >= minimum")]
	[InlineData("u.name == \"Ann\"")]
	public void Typed_filter_binds_literal_or_capture(string predicate)
	{
		var result = Run($$"""
			var minimum = 18
			var adults = query.where(fun(person u) -> bool {{predicate}})
			minimum = 33
			match adults.order_by("age").first() {
				Ok(found) => found?.name ?: "empty"
				Err(e) => e
			}
			""");
		Assert.Equal(KValue.Str("Ann"), result);
	}

	[Fact]
	public void Values_are_bound_as_data()
	{
		var result = Run("""
			match query.where("name", "O'Brien").all() {
				Ok(rows) => f"${rows.len}"
				Err(e) => e
			}
			""");
		Assert.Equal(KValue.Str("0"), result);
	}

	[Theory]
	[InlineData("order_by(\"age desc\")")]
	[InlineData("where(\"unknown\", 2)")]
	[InlineData("where(\"age\", \"between\", 2)")]
	[InlineData("limit(-1)")]
	[InlineData("where(fun(person u) -> bool u.age + 1 > 18)")]
	public void Rejects_unknown_fields_operators_and_unsupported_lambda(string step)
	{
		var panic = Assert.Throws<KernPanic>(() => Run($"var invalid = query.{step}\n\"error\""));
		Assert.Contains("orm.query", panic.Message);
	}
}
