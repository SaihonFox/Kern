using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Bytecode;
using Kern.Runtime.Core;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Db.Orm;

public sealed partial class OrmTable
{
	internal string ColumnName(int slot) => _columns.FirstOrDefault(c => c.Slot == slot)?.Name
		?? throw new KernPanic("orm.query: неизвестный номер поля");

	internal string Quoted => Quote(Name);

	internal string Identifier(string name) => Quote(name);

	internal bool SharesConnection(OrmTable other) => ReferenceEquals(_db, other._db);

	internal KValue Project(string columns, string tail, KValue args) =>
		_db.QueryValue($"SELECT {columns} FROM {Quoted}{tail}", args);

	internal string ColumnSql(string field) => Quote(ResolveColumn(field).Name);

	internal KValue QueryValue(string field, KValue value) => ToDbValue(value, ResolveColumn(field).Type);

	private Column ResolveColumn(string field) => _columns.FirstOrDefault(c => c.Name == field)
		?? throw new KernPanic($"orm.query: у '{_type.Definition.Name}' нет поля '{field}'");

	internal KValue ReadQuery(string tail, KValue args, bool first)
	{
		var rows = Select(tail, args);
		if (!first)
			return WrapList(rows);
		if (!rows.IsOk)
			return KernResults.Err(_interpreter, _interpreter.Types.Prim(PrimKind.Str), KValue.Str(rows.Err));
		var list = (KList)rows.Ok.Ref!;
		return KernResults.Ok(_interpreter, _interpreter.Types.Nullable(_type), list.Count == 0 ? KValue.Nil : list.Items[0]);
	}

	internal KResult<long, string> CountQuery(string tail, KValue args)
	{
		var rows = _db.Scalar($"SELECT COUNT(*) FROM (SELECT 1 FROM {Quote(Name)}{tail}) AS q", args);
		return rows.IsOk ? KResult<long, string>.Success(rows.Ok.AsI64) : KResult<long, string>.Failure(rows.Err);
	}
}

/// <summary>Каждый шаг возвращает собственный план запроса. В SQL попадают только проверенные имена и операции.</summary>
[KernType("orm_query", GenericArity = 1)]
public sealed partial record OrmQuery(OrmTable Table)
{
	private string Filter { get; init; } = "";
	private (string Field, bool Descending)[] Sort { get; init; } = [];
	private KValue[] Arguments { get; init; } = [];
	private int? Take { get; init; }
	private int Skip { get; init; }

	internal KValue Box() => KValue.Obj(new KNativeBox(this));

	internal OrmQuery Where(string field, string comparison, KValue value, bool or = false) =>
		Append(Comparison(field, comparison, value), or);

	internal readonly record struct Condition(string Sql, KValue[] Args);

	internal OrmQuery Append(Condition condition, bool or) => this with
	{
		Filter = Filter.Length == 0 ? condition.Sql : $"({Filter} {(or ? "OR" : "AND")} {condition.Sql})",
		Arguments = [.. Arguments, .. condition.Args]
	};

	internal Condition Comparison(string field, string comparison, KValue value)
	{
		var (owner, column, name) = Resolve(field);
		string op = comparison switch
		{
			"==" or "=" => "=",
			"!=" or "<>" => "<>",
			">" or "<" or ">=" or "<=" => comparison,
			"like" or "LIKE" => "LIKE",
			_ => throw new KernPanic("orm.query: ожидался оператор =, !=, >, <, >=, <= или LIKE")
		};
		if (value.IsNilOrNone)
		{
			string test = op switch
			{
				"=" => "IS NULL",
				"<>" => "IS NOT NULL",
				_ => throw new KernPanic("orm.query: nil допускает только сравнения = и !=")
			};
			return new($"{name} {test}", []);
		}
		return new($"{name} {op} ?", [owner.QueryValue(column, value)]);
	}

	internal OrmQuery OrderBy(string field, bool descending) =>
		this with { Sort = [.. Sort, (Resolve(field).Sql, descending)] };

	internal OrmQuery Limit(int count) => count >= 0 ? this with { Take = count }
		: throw new KernPanic("orm.query: limit должен быть неотрицательным");

	internal OrmQuery Offset(int count) => count >= 0 ? this with { Skip = count }
		: throw new KernPanic("orm.query: offset должен быть неотрицательным");

	private (string Sql, KValue Args) Build()
	{
		string tail = string.Concat(Joins.Select(join => join.Sql));
		if (Filter.Length != 0) tail += " WHERE " + Filter;
		if (Groups.Length != 0) tail += " GROUP BY " + string.Join(", ", Groups);
		if (Sort.Length != 0)
		{
			if (Groups.Length != 0 && Sort.Any(order => !Groups.Contains(order.Field)))
				throw new KernPanic("orm.query: сортировка доступна только по полям group_by");
			tail += " ORDER BY " + string.Join(", ", Sort.Select(order => order.Field + (order.Descending ? " DESC" : " ASC")));
		}
		var parameters = new List<KValue>(Arguments);
		if (Take is not null || Skip > 0)
		{
			tail += " LIMIT ?";
			parameters.Add(KValue.I64(Take ?? long.MaxValue));
		}
		if (Skip > 0)
		{
			tail += " OFFSET ?";
			parameters.Add(KValue.I32(Skip));
		}
		return (tail, KValue.Obj(new KList(null, parameters)));
	}

	internal KValue Read(bool first)
	{
		if (Groups.Length > 0) throw new KernPanic("orm.query: после group_by используйте select или count");
		var (sql, args) = (first && Take != 0 ? Limit(1) : this).Build();
		return Table.ReadQuery(sql, args, first);
	}

	internal KResult<long, string> Count()
	{
		var (sql, args) = Build();
		return Table.CountQuery(sql, args);
	}
}
