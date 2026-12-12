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

		FactorQr(a, b);
		for (int i = columns - 1; i >= 0; i--)
		{
			for (int j = i + 1; j < columns; j++)
				b[i] -= a[i][j] * b[j];
			b[i] /= a[i][i];
		}

		return Floats(b[..columns]);
	}

	/// <summary>
	/// Верхняя часть матрицы хранит R, под диагональю записаны хвосты векторов v
	/// с неявным первым элементом 1. Если передана правая часть, сразу вычисляем Qᵀb.
	/// </summary>
	private static double[] FactorQr(double[][] a, double[]? b = null)
	{
		int rows = a.Length, columns = a[0].Length;
		var factors = new double[System.Math.Min(rows, columns)];
		for (int k = 0; k < factors.Length; k++)
		{
			double norm = 0, scale = 0;
			for (int i = 0; i < rows; i++)
			{
				scale = System.Math.Max(scale, System.Math.Abs(a[i][k]));
				if (i >= k)
					norm = double.Hypot(norm, a[i][k]);
			}
			if (!double.IsFinite(norm) || !double.IsFinite(scale))
				throw new KernPanic(b is null ? "num.qr: неконечная норма столбца" :
					"num.least_squares: неконечная норма столбца");

			if (norm <= scale * (rows * 2.220446049250313e-16))
			{
				if (b is not null)
					throw new KernPanic("num.least_squares: столбцы линейно зависимы");
				a[k][k] = 0;
				continue;
			}

			// Знак исключает вычитание близких чисел. Деление до сложения защищает от переполнения.
			double diagonal = -System.Math.CopySign(norm, a[k][k]);
			double factor = 1 - a[k][k] / diagonal;
			factors[k] = factor;
			for (int i = k + 1; i < rows; i++)
				a[i][k] = -(a[i][k] / diagonal) / factor;
			a[k][k] = diagonal;
			ApplyReflection(a, k, factor, a, k + 1);
			if (b is null)
				continue;

			double projection = b[k];
			for (int i = k + 1; i < rows; i++)
				projection += a[i][k] * b[i];
			b[k] -= factor * projection;
			for (int i = k + 1; i < rows; i++)
				b[i] -= factor * projection * a[i][k];
		}

		return factors;
	}

	private static void ApplyReflection(double[][] a, int k, double factor, double[][] target, int firstColumn)
	{
		if (factor == 0)
			return;
		for (int j = firstColumn; j < target[0].Length; j++)
		{
			double dot = target[k][j];
			for (int i = k + 1; i < a.Length; i++)
				dot += a[i][k] * target[i][j];
			target[k][j] -= factor * dot;
			for (int i = k + 1; i < a.Length; i++)
				target[i][j] -= factor * dot * a[i][k];
		}
	}
}
