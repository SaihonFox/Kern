using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Num;

public static partial class NumApi
{
	/// <summary>
	/// Минимизирует норму A·x − b для матрицы m×n полного столбцового ранга, m ≥ n.
	/// Возвращает n коэффициентов. Некорректные размеры или вырожденная система вызывают панику.
	/// </summary>
	[KernMember]
	[KernName("least_squares")]
	[KernReturn("list<f64>")]
	public static KValue LeastSquares(KValue matrix, KValue vector)
	{
		double[][] a = Matrix(matrix, "least_squares");
		double[] b = Doubles(vector, "least_squares");
		int rows = a.Length, columns = a[0].Length;
		if (b.Length != rows)
			throw new KernPanic($"num.least_squares: вектор длины {b.Length}, ожидалось {rows}");
		if (columns == 0 || rows < columns)
			throw new KernPanic("num.least_squares: нужно строк не меньше, чем столбцов, и хотя бы один столбец");

		// В копиях A и b накапливаем R и Qᵀb. Отражения Хаусхолдера не требуют явной Q.
		var v = new double[rows];
		for (int k = 0; k < columns; k++)
		{
			double norm = 0, scale = 0;
			for (int i = 0; i < rows; i++)
			{
				scale = System.Math.Max(scale, System.Math.Abs(a[i][k]));
				if (i >= k)
					norm = double.Hypot(norm, a[i][k]);
			}
			if (!double.IsFinite(norm) || norm <= scale * (rows * 2.220446049250313e-16))
				throw new KernPanic("num.least_squares: столбцы линейно зависимы или содержат неконечные числа");

			double sign = System.Math.CopySign(1.0, a[k][k]);
			for (int i = k; i < rows; i++)
				v[i] = a[i][k] / norm;
			v[k] += sign;
			double factor = 1.0 / (sign * v[k]);
			for (int j = k + 1; j < columns; j++)
			{
				double dot = 0;
				for (int i = k; i < rows; i++)
					dot += v[i] * a[i][j];
				for (int i = k; i < rows; i++)
					a[i][j] -= factor * dot * v[i];
			}

			double projection = 0;
			for (int i = k; i < rows; i++)
				projection += v[i] * b[i];
			for (int i = k; i < rows; i++)
				b[i] -= factor * projection * v[i];
			a[k][k] = -sign * norm;
		}

		for (int i = columns - 1; i >= 0; i--)
		{
			for (int j = i + 1; j < columns; j++)
				b[i] -= a[i][j] * b[j];
			b[i] /= a[i][i];
		}

		return Floats(b[..columns]);
	}
}
