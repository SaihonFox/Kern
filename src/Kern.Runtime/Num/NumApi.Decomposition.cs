#if !NETWASM
using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using MathNet.Numerics.LinearAlgebra.Double;

namespace Kern.Runtime.Num;

[KernType("svd_result")]
public sealed record SingularValues(double[][] U, double[] Values, double[][] Vt);

[KernType("svd_result")]
public static class SingularMembers
{
	[KernProperty, KernReturn("list<list<f64>>")]
	public static KValue U(KNativeBox self) => NumApi.MatrixValue(((SingularValues)self.Value).U);

	[KernProperty, KernReturn("list<f64>")]
	public static KValue Values(KNativeBox self) => NumApi.Floats(((SingularValues)self.Value).Values);

	[KernProperty, KernReturn("list<list<f64>>")]
	public static KValue Vt(KNativeBox self) => NumApi.MatrixValue(((SingularValues)self.Value).Vt);
}

[KernType("pca_result")]
public sealed record PrincipalComponents(double[][] Scores, double[][] Components, double[] Mean, double[] Ratio);

[KernType("pca_result")]
public static class PrincipalMembers
{
	[KernProperty, KernReturn("list<list<f64>>")]
	public static KValue Scores(KNativeBox self) => NumApi.MatrixValue(((PrincipalComponents)self.Value).Scores);

	[KernProperty, KernReturn("list<list<f64>>")]
	public static KValue Components(KNativeBox self) => NumApi.MatrixValue(((PrincipalComponents)self.Value).Components);

	[KernProperty, KernReturn("list<f64>")]
	public static KValue Mean(KNativeBox self) => NumApi.Floats(((PrincipalComponents)self.Value).Mean);

	[KernProperty, KernReturn("list<f64>")]
	public static KValue ExplainedRatio(KNativeBox self) => NumApi.Floats(((PrincipalComponents)self.Value).Ratio);
}

public static partial class NumApi
{
	/// <summary>Аргумент минимума унимодальной функции на отрезке. Метод золотого сечения.</summary>
	[KernMember]
	public static double Minimize(Interpreter interpreter, [KernParameterType("fun(f64)->f64")] KValue function,
		double left, double right)
	{
		if (!(left < right) || !double.IsFinite(right - left))
			throw new KernPanic("num.minimize: нужны конечные границы left < right");
		double Evaluate(double x)
		{
			double result = Call(interpreter, function, x);
			return double.IsFinite(result) ? result : throw new KernPanic("num.minimize: функция должна быть конечной");
		}
		const double ratio = 0.6180339887498949;
		double x = right - ratio * (right - left), y = left + ratio * (right - left);
		double fx = Evaluate(x), fy = Evaluate(y);
		for (int i = 0; i < 96 && x < y; i++)
		{
			if (fx <= fy)
			{
				right = y;
				y = x;
				fy = fx;
				x = right - ratio * (right - left);
				fx = Evaluate(x);
			}
			else
			{
				left = x;
				x = y;
				fx = fy;
				y = left + ratio * (right - left);
				fy = Evaluate(y);
			}
		}
		return left + (right - left) / 2;
	}

	/// <summary>Экономичное SVD. Столбцы U и строки Vt соответствуют сингулярным числам по убыванию.</summary>
	[KernMember]
	public static SingularValues Svd(KValue matrix) => Decompose(Matrix(matrix, "svd"));

	/// <summary>Решение наименьших квадратов минимальной нормы для прямоугольной матрицы любого ранга.</summary>
	[KernMember, KernName("least_squares_svd"), KernReturn("list<f64>")]
	public static KValue LeastSquaresSvd(KValue matrix, KValue vector) =>
		Floats(MinimumNorm(Matrix(matrix, "least_squares_svd"), Doubles(vector, "least_squares_svd")));

	// Решение минимальной нормы через псевдообратную матрицу V·S⁺·Uᵀ.
	internal static double[] MinimumNorm(double[][] a, double[] b)
	{
		int m = a.Length, n = a[0].Length;
		if (b.Length != m || b.Any(v => !double.IsFinite(v)))
			throw new KernPanic($"num: ожидался вектор из {m} конечных чисел");
		var svd = Decompose(a);
		var result = new double[n];
		double tolerance = svd.Values[0] * (System.Math.Max(m, n) * 2.220446049250313e-16);
		for (int k = 0; k < svd.Values.Length; k++)
		{
			if (svd.Values[k] <= tolerance)
				continue;
			double projection = 0;
			for (int i = 0; i < m; i++)
				projection += svd.U[i][k] * b[i];
			double coefficient = projection / svd.Values[k];
			for (int j = 0; j < n; j++)
				result[j] += coefficient * svd.Vt[k][j];
		}
		return result;
	}

	private static SingularValues Decompose(double[][] a)
	{
		int m = a.Length, n = a[0].Length, k = System.Math.Min(m, n);
		if (n == 0 || a.Any(row => row.Any(v => !double.IsFinite(v))))
			throw new KernPanic("num.svd: нужна непустая матрица конечных чисел");
		if ((long)m * m + (long)n * n > 16_000_000)
			throw new KernPanic("num.svd: превышен предел размера рабочих матриц");
		var factor = DenseMatrix.OfRowArrays(a).Svd();
		return new(factor.U.SubMatrix(0, m, 0, k).ToRowArrays(), factor.S.ToArray(),
			factor.VT.SubMatrix(0, k, 0, n).ToRowArrays());
	}

	/// <summary>Метод главных компонент. Строки — наблюдения, столбцы — признаки. Центрирование без масштабирования.</summary>
	[KernMember]
	public static PrincipalComponents Pca(KValue matrix, int count)
	{
		var a = Matrix(matrix, "pca");
		int m = a.Length, n = a[0].Length;
		if (count < 1 || count > System.Math.Min(m - 1, n))
			throw new KernPanic("num.pca: число компонент от 1 до min(строки - 1, столбцы)");
		var mean = new double[n];
		for (int j = 0; j < n; j++)
		{
			mean[j] = a.Average(row => row[j]);
			foreach (var row in a) row[j] -= mean[j];
		}
		var svd = Decompose(a);
		var weights = svd.Values.Select(v => svd.Values[0] == 0 ? 0 : System.Math.Pow(v / svd.Values[0], 2)).ToArray();
		double total = weights.Sum();
		return new([.. svd.U.Select(row => row.Take(count).Select((v, j) => v * svd.Values[j]).ToArray())],
			svd.Vt[..count], mean, [.. weights.Take(count).Select(v => total == 0 ? 0 : v / total)]);
	}
}
#endif
