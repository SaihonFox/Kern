using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Num;

/// <summary>
/// Разреженная матрица <c>sparse_matrix</c>: COO-хранилище «(строка, столбец) → значение»;
/// нулевые элементы не хранятся, повторяющиеся координаты складываются.
/// </summary>
[KernType("sparse_matrix")]
public sealed class KernSparseMatrix(
	int rows,
	int columns,
	IReadOnlyDictionary<(int Row, int Column), double> values)
{
	public int Rows { get; } = rows;
	public int Columns { get; } = columns;
	public IReadOnlyDictionary<(int Row, int Column), double> Values { get; } = values;
}

/// <summary>Члены нативного типа <c>sparse_matrix</c>.</summary>
[KernType("sparse_matrix")]
public static class SparseMatrixApi
{
	/// <summary><c>a.rows</c>: число строк.</summary>
	[KernProperty]
	public static int Rows(KNativeBox self) => Require(self).Rows;

	/// <summary><c>a.cols</c>: число столбцов.</summary>
	[KernProperty]
	[KernName("cols")]
	public static int Columns(KNativeBox self) => Require(self).Columns;

	/// <summary><c>a.nonzeros</c>: число сохранённых ненулевых элементов.</summary>
	[KernProperty]
	public static int Nonzeros(KNativeBox self) => Require(self).Values.Count;

	/// <summary><c>a.get(row, col)</c>: элемент матрицы; вне матрицы — паника.</summary>
	[KernMember]
	public static double Get(KNativeBox self, int row, int column)
	{
		KernSparseMatrix matrix = Require(self);
		SparseMath.Check(matrix, row, column, "get");
		return matrix.Values.GetValueOrDefault((row, column));
	}

	/// <summary><c>a.to_dense()</c>: обычная матрица <c>list&lt;list&lt;f64&gt;&gt;</c>.</summary>
	[KernMember]
	[KernReturn("list<list<f64>>")]
	public static KValue ToDense(KNativeBox self) => SparseMath.ToDense(Require(self));

	/// <summary><c>a.transpose()</c>: транспонированная разреженная матрица.</summary>
	[KernMember]
	public static KernSparseMatrix Transpose(KNativeBox self) => SparseMath.Transpose(Require(self));

	/// <summary><c>a.add(b)</c>: сумма разреженных матриц одинакового размера.</summary>
	[KernMember]
	public static KernSparseMatrix Add(KNativeBox self, KernSparseMatrix other) =>
		SparseMath.Add(Require(self), other);

	/// <summary><c>a.matmul(b)</c>: произведение разреженных матриц.</summary>
	[KernMember]
	[KernName("matmul")]
	public static KernSparseMatrix MatMul(KNativeBox self, KernSparseMatrix other) =>
		SparseMath.MatMul(Require(self), other);

	/// <summary><c>a.matvec(x)</c>: произведение разреженной матрицы на плотный вектор.</summary>
	[KernMember]
	[KernName("matvec")]
	[KernReturn("list<f64>")]
	public static KValue MatVec(KNativeBox self, KValue vector) => SparseMath.MatVec(Require(self), vector);

	private static KernSparseMatrix Require(KNativeBox self) => self.Value switch
	{
		KernSparseMatrix matrix => matrix,
		_ => throw new KernPanic($"ожидался sparse_matrix, получено {self.Value.GetType().Name}"),
	};
}

/// <summary>Операции над <see cref="KernSparseMatrix"/>.</summary>
internal static class SparseMath
{
	public static KernSparseMatrix Create(int rows, int columns, KValue entries)
	{
		if (rows < 0 || columns < 0)
			throw new KernPanic("num.sparse: размеры не могут быть отрицательными");
		if (rows > 10_000 || columns > 10_000)
			throw new KernPanic("num.sparse: размеры должны быть не больше 10 000");
		if (entries.Ref is not KList list)
			throw new KernPanic(
				$"num.sparse: ожидался список троек [строка, столбец, значение], получено {entries.TypeName}");

		var values = new Dictionary<(int, int), double>();
		for (int index = 0; index < list.Count; index++)
		{
			if (list[index].Ref is not KList triple || triple.Count != 3)
				throw new KernPanic($"num.sparse: элемент {index} — не тройка [строка, столбец, значение]");
			int row = Index(triple[0], rows, $"элемент {index}: строка");
			int column = Index(triple[1], columns, $"элемент {index}: столбец");
			double value = Number(triple[2], $"элемент {index}: значение");
			double sum = values.GetValueOrDefault((row, column)) + value;
			if (sum == 0)
				values.Remove((row, column));
			else
				values[(row, column)] = sum;
		}

		return new KernSparseMatrix(rows, columns, values);
	}

	public static void Check(KernSparseMatrix matrix, int row, int column, string name)
	{
		if (row < 0 || row >= matrix.Rows || column < 0 || column >= matrix.Columns)
			throw new KernPanic(
				$"num.{name}: индекс ({row}, {column}) вне матрицы {matrix.Rows}x{matrix.Columns}");
	}

	public static KValue ToDense(KernSparseMatrix matrix)
	{
		var rows = new List<KValue>(matrix.Rows);
		for (int row = 0; row < matrix.Rows; row++)
		{
			double[] values = new double[matrix.Columns];
			foreach (var (position, value) in matrix.Values)
				if (position.Row == row)
					values[position.Column] = value;
			rows.Add(NumApi.Floats(values));
		}

		return KValue.Obj(new KList(null, rows));
	}

	public static KernSparseMatrix Transpose(KernSparseMatrix matrix)
	{
		var values = new Dictionary<(int, int), double>(matrix.Values.Count);
		foreach (var (position, value) in matrix.Values)
			values[(position.Column, position.Row)] = value;
		return new KernSparseMatrix(matrix.Columns, matrix.Rows, values);
	}

	public static KernSparseMatrix Add(KernSparseMatrix left, KernSparseMatrix right)
	{
		if (left.Rows != right.Rows || left.Columns != right.Columns)
			throw new KernPanic(
				$"num.sparse.add: размеры должны совпадать ({left.Rows}x{left.Columns} и {right.Rows}x{right.Columns})");

		var values = new Dictionary<(int, int), double>(left.Values);
		foreach (var (position, value) in right.Values)
		{
			double sum = values.GetValueOrDefault(position) + value;
			if (sum == 0)
				values.Remove(position);
			else
				values[position] = sum;
		}

		return new KernSparseMatrix(left.Rows, left.Columns, values);
	}

	public static KernSparseMatrix MatMul(KernSparseMatrix left, KernSparseMatrix right)
	{
		if (left.Columns != right.Rows)
			throw new KernPanic(
				$"num.sparse.matmul: число столбцов A ({left.Columns}) должно равняться числу строк B ({right.Rows})");

		var values = new Dictionary<(int, int), double>();
		foreach (var (position, value) in left.Values)
		{
			for (int column = 0; column < right.Columns; column++)
			{
				double other = right.Values.GetValueOrDefault((position.Column, column));
				if (other == 0)
					continue;
				var target = (position.Row, column);
				values[target] = values.GetValueOrDefault(target) + value * other;
			}
		}

		RemoveZeros(values);
		return new KernSparseMatrix(left.Rows, right.Columns, values);
	}

	public static KValue MatVec(KernSparseMatrix matrix, KValue vector)
	{
		double[] source = NumApi.Doubles(vector, "sparse.matvec");
		if (source.Length != matrix.Columns)
			throw new KernPanic(
				$"num.sparse.matvec: длина вектора ({source.Length}) должна равняться числу столбцов ({matrix.Columns})");

		double[] result = new double[matrix.Rows];
		foreach (var (position, value) in matrix.Values)
			result[position.Row] += value * source[position.Column];
		return NumApi.Floats(result);
	}

	private static void RemoveZeros(Dictionary<(int, int), double> values)
	{
		foreach (var (position, value) in values.ToArray())
			if (value == 0)
				values.Remove(position);
	}

	private static int Index(KValue value, int limit, string name)
	{
		double raw = Number(value, name);
		if (!double.IsFinite(raw) || raw != System.Math.Truncate(raw))
			throw new KernPanic($"num.sparse: {name} должен быть целым числом, получено {raw}");
		int index = (int)raw;
		if (index < 0 || index >= limit)
			throw new KernPanic($"num.sparse: {name} {index} вне диапазона 0..{limit - 1}");
		return index;
	}

	private static double Number(KValue value, string name) => value.Kind switch
	{
		ValueKind.F64 or ValueKind.F32 or ValueKind.F16 or
		ValueKind.I8 or ValueKind.I16 or ValueKind.I32 or ValueKind.I64 or
		ValueKind.U8 or ValueKind.U16 or ValueKind.U32 or ValueKind.U64 => value.AsF64,
		_ => throw new KernPanic($"num.sparse: {name} — {value.TypeName}, ожидалось число"),
	};
}
