using System.Numerics;
using Kern.Vm.Execution;

namespace Kern.Runtime.Num;

/// <summary>
/// Собственные значения и векторы действительной (не обязательно симметричной) матрицы:
/// приведение к форме Хессенберга, QR-алгоритм со сдвигом Уилкинсона и обратный ход для
/// векторов. Значения и векторы комплексные (spec §16).
/// </summary>
internal static class EigenMath
{
	public static (Complex[] Values, Complex[][] Vectors) Compute(double[][] source, int iterations)
	{
		if (iterations <= 0 || iterations > 10_000)
			throw new KernPanic("num.eigen: число итераций должно быть 1..10 000");

		int size = source.Length;
		var h = new Complex[size, size];
		for (int row = 0; row < size; row++)
			for (int column = 0; column < size; column++)
				h[row, column] = source[row][column];

		Hessenberg(h);
		Complex[] values = Eigenvalues(h, iterations);
		var vectors = new Complex[size][];
		for (int index = 0; index < size; index++)
			vectors[index] = Eigenvector(source, values[index]);
		return (values, vectors);
	}

	/// <summary>Приведение к верхней форме Хессенберга отражениями Хаусхолдера.</summary>
	private static void Hessenberg(Complex[,] h)
	{
		int size = h.GetLength(0);
		for (int column = 0; column + 2 < size; column++)
		{
			int start = column + 1;
			int length = size - start;
			var vector = new Complex[length];
			for (int index = 0; index < length; index++)
				vector[index] = h[start + index, column];

			double norm = 0;
			foreach (Complex item in vector)
				norm += item.Magnitude * item.Magnitude;
			norm = System.Math.Sqrt(norm);
			if (norm == 0)
				continue;

			Complex first = vector[0];
			Complex phase = first == Complex.Zero ? Complex.One : first / Complex.Abs(first);
			vector[0] -= -phase * norm;
			double length2 = 0;
			foreach (Complex item in vector)
				length2 += item.Magnitude * item.Magnitude;
			length2 = System.Math.Sqrt(length2);
			if (length2 == 0)
				continue;
			for (int index = 0; index < length; index++)
				vector[index] /= length2;

			// Слева умножаем строки start..size-1 на (I - 2 v v^H).
			for (int j = 0; j < size; j++)
			{
				Complex sum = Complex.Zero;
				for (int index = 0; index < length; index++)
					sum += Complex.Conjugate(vector[index]) * h[start + index, j];
				for (int index = 0; index < length; index++)
					h[start + index, j] -= 2 * vector[index] * sum;
			}

			// Справа умножаем столбцы start..size-1 на ту же матрицу.
			for (int i = 0; i < size; i++)
			{
				Complex sum = Complex.Zero;
				for (int index = 0; index < length; index++)
					sum += h[i, start + index] * vector[index];
				for (int index = 0; index < length; index++)
					h[i, start + index] -= 2 * Complex.Conjugate(vector[index]) * sum;
			}
		}
	}

	private static Complex[] Eigenvalues(Complex[,] h, int iterations)
	{
		int size = h.GetLength(0);
		int last = size - 1;
		int steps = 0;
		while (last > 0)
		{
			if (steps++ >= iterations)
				throw new KernPanic($"num.eigen: QR-алгоритм не сошёлся за {iterations} итераций");
			int start = Deflate(h, last);
			if (start == last)
			{
				last--;
				continue;
			}

			QrStep(h, start, last, Wilkinson(h, last));
		}

		var values = new Complex[size];
		for (int index = 0; index < size; index++)
			values[index] = h[index, index];
		Array.Sort(values, (left, right) =>
		{
			int real = left.Real.CompareTo(right.Real);
			return real != 0 ? real : left.Imaginary.CompareTo(right.Imaginary);
		});
		return values;
	}

	/// <summary>Отсоединяет пренебрежимо малый поддиагональный элемент; возвращает начало блока.</summary>
	private static int Deflate(Complex[,] h, int last)
	{
		const double epsilon = 1e-14;
		for (int index = last; index >= 1; index--)
		{
			double scale = Complex.Abs(h[index - 1, index - 1]) + Complex.Abs(h[index, index]);
			double threshold = epsilon * (scale == 0 ? 1 : scale);
			if (Complex.Abs(h[index, index - 1]) <= threshold)
			{
				h[index, index - 1] = Complex.Zero;
				return index;
			}
		}

		return 0;
	}

	/// <summary>Сдвиг Уилкинсона по хвостовому блоку 2×2.</summary>
	private static Complex Wilkinson(Complex[,] h, int last)
	{
		Complex a = h[last - 1, last - 1];
		Complex b = h[last - 1, last];
		Complex c = h[last, last - 1];
		Complex d = h[last, last];
		Complex delta = (a - d) / 2;
		Complex root = Complex.Sqrt(delta * delta + b * c);
		Complex denominator = Complex.Abs(delta + root) >= Complex.Abs(delta - root)
			? delta + root
			: delta - root;
		if (Complex.Abs(denominator) < 1e-300)
			return d;
		return d - b * c / denominator;
	}

	/// <summary>Один шаг QR со сдвигом над блоком h[start..last, start..last].</summary>
	private static void QrStep(Complex[,] h, int start, int last, Complex shift)
	{
		for (int index = start; index <= last; index++)
			h[index, index] -= shift;

		for (int pivot = start; pivot < last; pivot++)
		{
			Complex x = h[pivot, pivot];
			Complex y = h[pivot + 1, pivot];
			double magnitude = Complex.Abs(y);
			if (magnitude < 1e-300)
				continue;

			double xMagnitude = Complex.Abs(x);
			double total = System.Math.Sqrt(xMagnitude * xMagnitude + magnitude * magnitude);
			double c = xMagnitude / total;
			Complex s = xMagnitude == 0
				? Complex.Conjugate(y) / magnitude
				: x / xMagnitude * Complex.Conjugate(y) / total;

			for (int j = pivot; j <= last; j++)
			{
				Complex left = h[pivot, j];
				Complex right = h[pivot + 1, j];
				h[pivot, j] = c * left + s * right;
				h[pivot + 1, j] = -Complex.Conjugate(s) * left + c * right;
			}

			for (int i = start; i <= last; i++)
			{
				Complex left = h[i, pivot];
				Complex right = h[i, pivot + 1];
				h[i, pivot] = c * left + Complex.Conjugate(s) * right;
				h[i, pivot + 1] = -s * left + c * right;
			}
		}

		for (int index = start; index <= last; index++)
			h[index, index] += shift;
	}

	/// <summary>Собственный вектор для значения: (A - λI)v = 0, метод Гаусса.</summary>
	private static Complex[] Eigenvector(double[][] source, Complex value)
	{
		int size = source.Length;
		var b = new Complex[size, size];
		double scale = 1;
		for (int row = 0; row < size; row++)
			for (int column = 0; column < size; column++)
			{
				b[row, column] = source[row][column] - (row == column ? value : Complex.Zero);
				scale = System.Math.Max(scale, Complex.Abs(b[row, column]));
			}

		double tolerance = 1e-9 * scale;
		var pivotColumns = new List<int>(size);
		int pivotRow = 0;
		for (int column = 0; column < size && pivotRow < size; column++)
		{
			int best = pivotRow;
			for (int candidate = pivotRow + 1; candidate < size; candidate++)
				if (Complex.Abs(b[candidate, column]) > Complex.Abs(b[best, column]))
					best = candidate;
			if (Complex.Abs(b[best, column]) <= tolerance)
				continue;

			if (best != pivotRow)
				for (int j = 0; j < size; j++)
					(b[pivotRow, j], b[best, j]) = (b[best, j], b[pivotRow, j]);

			Complex pivot = b[pivotRow, column];
			for (int j = column; j < size; j++)
				b[pivotRow, j] /= pivot;
			for (int candidate = 0; candidate < size; candidate++)
			{
				if (candidate == pivotRow)
					continue;
				Complex factor = b[candidate, column];
				if (factor == Complex.Zero)
					continue;
				for (int j = column; j < size; j++)
					b[candidate, j] -= factor * b[pivotRow, j];
			}

			pivotColumns.Add(column);
			pivotRow++;
		}

		int free = size - 1;
		while (free >= 0 && pivotColumns.Contains(free))
			free--;
		if (free < 0)
			free = size - 1;

		var vector = new Complex[size];
		vector[free] = Complex.One;
		for (int index = pivotRow - 1; index >= 0; index--)
		{
			int column = pivotColumns[index];
			Complex sum = Complex.Zero;
			for (int j = column + 1; j < size; j++)
				if (j != free)
					sum += b[index, j] * vector[j];
			vector[column] = -(b[index, free] + sum);
		}

		double length = 0;
		foreach (Complex item in vector)
			length += item.Magnitude * item.Magnitude;
		length = System.Math.Sqrt(length);
		if (length < 1e-300)
		{
			Array.Clear(vector);
			vector[free] = Complex.One;
			return vector;
		}

		for (int index = 0; index < size; index++)
			vector[index] /= length;
		return vector;
	}
}
