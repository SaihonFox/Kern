using Kern.Binding.Resolution;
using Kern.Compiler.Optimization;
using Kern.Lib.Db.Sqlite;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class OrmQueryTests
{
	private static KValue Run(string body, bool optimize = false)
	{
		string source = $$"""
			use kern.db.sqlite[sqlite]
			use kern.db[orm, table]

			unit person(i64 id, str name, i32 age)
			unit purchase(i64 id, i64 owner_id, i32 amount)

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
		if (optimize) PeepholeOptimizer.Optimize(ConstantFolder.Fold(program.Module));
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

	[Theory]
	[InlineData("u.age < 18 || (u.age >= minimum && u.name != \"Ann\")", "2", true)]
	[InlineData("!(u.age < 18 || u.age > 30)", "1")]
	[InlineData("(u.age >= 18 && u.age <= 35) || u.name == \"Cara\"", "3")]
	public void Nested_conditions_keep_parentheses(string predicate, string expected, bool optimize = false)
	{
		var result = Run($$"""
			var minimum = 18
			var chosen = query.where(fun(person u) -> bool {{predicate}})
			match chosen.count() {
				Ok(n) => f"${n}"
				Err(e) => e
			}
			""", optimize);
		Assert.Equal(KValue.Str(expected), result);
	}

	[Fact]
	public void Join_group_and_projection_bind_fields_and_values()
	{
		var result = Run("""
			table<purchase> orders = orm.table<purchase>(db)
			_ = orders.create()
			_ = orders.insert(purchase(0, 1, 100))
			_ = orders.insert(purchase(0, 1, 50))
			_ = orders.insert(purchase(0, 2, 20))
			var joined = query.join(orders, "id", "owner_id", "o").where("o.amount", ">", 25)
			var grouped = joined.group_by("name")
			match grouped.select(["name as buyer", "sum(o.amount) as total", "count(*) as n"]) {
				Ok(rows) => {
					var entry = rows[0]
					match grouped.count() {
						Ok(count) => f"${entry["buyer"]}:${entry["total"]}:${entry["n"]}:${count}"
						Err(e) => e
					}
				}
				Err(e) => e
			}
			""");
		Assert.Equal(KValue.Str("Ann:150:2:1"), result);
	}

	[Fact]
	public void Left_join_retains_rows_and_does_not_replace_base_fields()
	{
		var result = Run("""
			table<purchase> orders = orm.table<purchase>(db)
			_ = orders.create()
			_ = orders.insert(purchase(0, 2, 20))
			var joined = query.left_join(orders, "id", "owner_id")
			var page = joined.where("age", "<", 16).or_where("name", "Ben").order_by("id")
			match page.all() {
				Ok(rows) => f"${rows[0].id}:${rows[1].id}"
				Err(e) => e
			}
			""");
		Assert.Equal(KValue.Str("2:3"), result);
	}

	[Theory]
	[InlineData("select(\"name as x;drop\")")]
	[InlineData("select(\"sum(age) + 1\")")]
	[InlineData("select([\"name\", \"age as name\"])")]
	[InlineData("group_by(\"age\").select(\"name\")")]
	[InlineData("group_by(\"name\").all()")]
	[InlineData("join(people, \"id\", \"id\", \"bad alias\")")]
	public void Invalid_query_shapes_fail_at_construction(string step)
	{
		var panic = Assert.Throws<KernPanic>(() => Run($"var invalid = query.{step}\n\"error\""));
		Assert.Contains("orm.query", panic.Message);
	}
}
