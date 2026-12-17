using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Db.Orm;

public sealed partial record OrmQuery
{
	private sealed record Joined(OrmTable Table, string Alias, string Sql);
	private Joined[] Joins { get; init; } = [];
	private string[] Groups { get; init; } = [];

	private static string Validate(string identifier)
	{
		if (identifier.Length is 0 or > 63 || char.IsDigit(identifier[0]) ||
			identifier.Any(ch => ch != '_' && !char.IsLetterOrDigit(ch)))
			throw new KernPanic($"orm.query: недопустимое имя '{identifier}'");
		return identifier;
	}

	private (OrmTable Table, string Column, string Sql) Resolve(string field)
	{
		int dot = field.IndexOf('.');
		string alias = dot == -1 ? Table.Name : field[..dot];
		string column = field[(dot + 1)..];
		var owner = alias == Table.Name ? Table : Joins.FirstOrDefault(join => join.Alias == alias)?.Table
			?? throw new KernPanic($"orm.query: не подключена таблица '{alias}'");
		return (owner, column, Table.Identifier(alias) + "." + owner.ColumnSql(column));
	}

	internal OrmQuery Join(KValue value, string left, string right, string? alias, bool outer)
	{
		if (value.Ref is not KNativeBox { Value: OrmTable other } || !Table.SharesConnection(other))
			throw new KernPanic("orm.query: join требует таблицу на том же соединении");
		alias = Validate(alias ?? other.Name);
		if (StringComparer.OrdinalIgnoreCase.Equals(Table.Name, alias) ||
			Joins.Any(j => StringComparer.OrdinalIgnoreCase.Equals(j.Alias, alias)))
			throw new KernPanic($"orm.query: повтор псевдонима '{alias}'");
		string quoted = Table.Identifier(alias);
		string sql = $" {(outer ? "LEFT" : "INNER")} JOIN {other.Quoted} AS {quoted}" +
			$" ON {Resolve(left).Sql} = {quoted}.{other.ColumnSql(right)}";
		return this with { Joins = [.. Joins, new Joined(other, alias, sql)] };
	}

	internal OrmQuery GroupBy(string field)
	{
		string sql = Resolve(field).Sql;
		return Groups.Contains(sql) ? this : this with { Groups = [.. Groups, sql] };
	}

	// Список выражений ограничен полями и пятью агрегатами. Исходная строка в SQL не копируется.
	internal KValue Select(IEnumerable<string> fields)
	{
		var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var columns = new List<string>();
		bool aggregate = false, regular = false;
		foreach (string item in fields)
		{
			string[] parts = item.Trim().Split(" as ", StringSplitOptions.TrimEntries);
			if (parts.Length > 2) throw new KernPanic("orm.query: ожидался один псевдоним после as");
			string field = parts[0];
			string sql, key;
			int start = field.IndexOf('(');
			if (start >= 0 && field.EndsWith(')'))
			{
				string op = field[..start].ToLowerInvariant();
				if (op is not ("count" or "min" or "max" or "avg" or "sum"))
					throw new KernPanic($"orm.query: неизвестный агрегат '{op}'");
				string input = field[(start + 1)..^1].Trim();
				string operand = input == "*" && op == "count" ? "*" : Resolve(input).Sql;
				sql = $"{op.ToUpperInvariant()}({operand})";
				key = op;
				aggregate = true;
			}
			else
			{
				var column = Resolve(field);
				sql = column.Sql;
				key = column.Column;
				if (Groups.Length != 0 && !Groups.Contains(sql))
					throw new KernPanic($"orm.query: поле '{field}' отсутствует в group_by");
				regular = true;
			}
			if (parts.Length == 2) key = Validate(parts[1]);
			if (!aliases.Add(key)) throw new KernPanic($"orm.query: повтор столбца '{key}', задайте псевдоним через as");
			columns.Add($"{sql} AS {Table.Identifier(key)}");
		}
		if (columns.Count == 0) throw new KernPanic("orm.query: select требует хотя бы один столбец");
		if (aggregate && Groups.Length == 0 && (regular || Sort.Length != 0))
			throw new KernPanic("orm.query: для полей вместе с агрегатами нужен group_by");
		var (tail, args) = Build();
		return Table.Project(string.Join(", ", columns), tail, args);
	}
}

public static partial class OrmQueryApi
{
	[KernMember, KernReturn("orm_query<T>")]
	public static KValue Join(KNativeBox self, KValue table, string left, string right) =>
		Query(self).Join(table, left, right, null, false).Box();

	[KernMember, KernReturn("orm_query<T>")]
	public static KValue Join(KNativeBox self, KValue table, string left, string right, string alias) =>
		Query(self).Join(table, left, right, alias, false).Box();

	[KernMember, KernReturn("orm_query<T>")]
	public static KValue LeftJoin(KNativeBox self, KValue table, string left, string right) =>
		Query(self).Join(table, left, right, null, true).Box();

	[KernMember, KernReturn("orm_query<T>")]
	public static KValue LeftJoin(KNativeBox self, KValue table, string left, string right, string alias) =>
		Query(self).Join(table, left, right, alias, true).Box();

	[KernMember, KernReturn("orm_query<T>")]
	public static KValue GroupBy(KNativeBox self, string field) => Query(self).GroupBy(field).Box();

	[KernMember, KernReturn("result<list<dict<str, object>>, str>")]
	public static KValue Select(KNativeBox self, Kern.Binding.Values.KList<string> fields) => Query(self).Select(fields);

	[KernMember, KernReturn("result<list<dict<str, object>>, str>")]
	public static KValue Select(KNativeBox self, string field) => Query(self).Select([field]);

	[KernMember, KernReturn("orm_query<T>")]
	public static KValue OrWhere(KNativeBox self, string field, KValue value) =>
		Query(self).Where(field, "=", value, true).Box();

	[KernMember, KernReturn("orm_query<T>")]
	public static KValue OrWhere(KNativeBox self, string field, string comparison, KValue value) =>
		Query(self).Where(field, comparison, value, true).Box();
}
