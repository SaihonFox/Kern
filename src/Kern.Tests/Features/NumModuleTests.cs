using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary><c>kern.num</c>: статистика, векторы/матрицы, интерполяция, интеграл/корень, FFT, complex.</summary>
[Collection("timing")]
public sealed class NumModuleTests
{
	[Fact]
	public void Minimum_norm_handles_dependent_columns_wide_systems_and_zero_rank()
	{
		Assert.Equal(0.4, StdPipeline.Run("fun run() -> f64 num.least_squares_svd([[1, 2], [2, 4]], [1, 2])[1]", "run").AsF64, 12);
		var x = Runtime.Num.NumApi.MinimumNorm([[1, 2], [2, 4]], [1, 2]);
		Assert.Equal(0.2, x[0], 12);
		Assert.Equal(0.4, x[1], 12);
		var y = Runtime.Num.NumApi.MinimumNorm([[1, 1, 0]], [8]);
		Assert.Equal(4, y[0], 12);
		Assert.Equal(4, y[1], 12);
		Assert.Equal(0, y[2], 12);
		Assert.Equal([0.0, 0.0], Runtime.Num.NumApi.MinimumNorm([[0, 0]], [1]));
		Assert.Throws<KernPanic>(() => Runtime.Num.NumApi.MinimumNorm([[1]], []));
	}

	[Fact]
	public void Least_squares_minimizes_residual_and_rejects_invalid_systems()
	{
		const string source = """
			fun mean() -> f64 num.least_squares([[1.0], [1.0], [1.0]], [1.0, 3.0, 8.0])[0]
			fun singular() -> list<f64> least_squares([[1, 2], [2, 4]], [1, 2])
			fun wide() -> list<f64> least_squares([[1, 2]], [1])
			fun short_rhs() -> list<f64> least_squares([[1], [2]], [1])
			""";

		Assert.Equal(4.0, StdPipeline.Run(source, "mean").AsF64, 12);
		string[] invalid = ["singular", "wide", "short_rhs"];
		foreach (string name in invalid)
			Assert.Contains("least_squares", StdPipeline.RunPanics(source, name).Message);
	}

	[Fact]
	public void Least_squares_finds_the_fit()
	{
		const string source = """
			fun intercept() -> f64 least_squares([[1.0, 1.0], [1.0, 2.0], [1.0, 3.0]], [2.0, 3.0, 4.0])[0]
			fun slope() -> f64 least_squares([[1.0, 1.0], [1.0, 2.0], [1.0, 3.0]], [2.0, 3.0, 4.0])[1]
			""";

		Assert.Equal(1.0, (double)StdPipeline.Run(source, "intercept").AsF64, 6);
		Assert.Equal(1.0, (double)StdPipeline.Run(source, "slope").AsF64, 6);
	}

	[Fact]
	public void Rational_operators_reduce_before_checking_i64_bounds()
	{
		const string source = """
			fun sum() -> str (rational(1, 2) + rational(-1, -3)).to_str()
			fun product() -> str (rational(9223372036854775807i64, 2) * rational(2, 9223372036854775807i64)).to_str()
			fun equal() -> bool rational(2, -4) == rational(-1, 2)
			fun overflow() -> rational rational(9223372036854775807i64, 1) + 1
			fun zero_divisor() -> rational rational(1, 2) / rational(0, 1)
			""";

		Assert.Equal("5/6", StdPipeline.Run(source, "sum").AsStr);
		Assert.Equal("1", StdPipeline.Run(source, "product").AsStr);
		Assert.True(StdPipeline.Run(source, "equal").AsBool);
		Assert.Contains("переполнение i64", StdPipeline.RunPanics(source, "overflow").Message);
		Assert.Contains("деление на ноль", StdPipeline.RunPanics(source, "zero_divisor").Message);
	}

	[Fact]
	public void Fixed_vectors_normalize_small_and_large_coordinates()
	{
		const string source = """
			fun small() -> f64 vec2(3e-200, 4e-200).normalized().x
			fun large() -> f64 (vec3(3e200, 4e200, 0.0).length) / 1e200
			fun wide() -> f64 vec4(1e308, 1e308, 1e308, 1e308).normalized().w
			fun dot_value() -> f64 (vec4(1.0, 2.0, 3.0, 4.0) * 2.0).dot(vec4(1.0, 1.0, 1.0, 1.0))
			fun zero() -> vec2 vec2(0.0, 0.0).normalized()
			""";

		Assert.Equal(0.6, StdPipeline.Run(source, "small").AsF64, 12);
		Assert.Equal(5.0, StdPipeline.Run(source, "large").AsF64, 12);
		Assert.Equal(0.5, StdPipeline.Run(source, "wide").AsF64, 12);
		Assert.Equal(20.0, StdPipeline.Run(source, "dot_value").AsF64);
		Assert.Contains("нулевой вектор", StdPipeline.RunPanics(source, "zero").Message);
	}

	[Fact]
	public void Statistics_and_regression()
	{
		const string source = """
			fun mean_value() -> f64 mean([1.0, 2.0, 3.0, 4.0])
			fun median_value() -> f64 median([3.0, 1.0, 2.0, 4.0])
			fun variance_value() -> f64 variance([1.0, 2.0, 3.0])
			fun correlation_value() -> f64 correlation([1.0, 2.0, 3.0], [2.0, 4.0, 6.0])
			fun slope() -> f64 regression([1.0, 2.0, 3.0], [3.0, 5.0, 7.0])[0]
			""";

		Assert.Equal(2.5, (double)StdPipeline.Run(source, "mean_value").AsF64);
		Assert.Equal(2.5, (double)StdPipeline.Run(source, "median_value").AsF64);
		Assert.Equal(1.0, (double)StdPipeline.Run(source, "variance_value").AsF64);
		Assert.Equal(1.0, (double)StdPipeline.Run(source, "correlation_value").AsF64);
		Assert.Equal(2.0, (double)StdPipeline.Run(source, "slope").AsF64);
	}

	[Fact]
	public void Matrices_and_vectors()
	{
		const string source = """
			fun product() -> f64 dot_product([1.0, 2.0], [3.0, 4.0])
			fun multiply() -> f64 matmul([[1.0, 2.0], [3.0, 4.0]], [[2.0], [1.0]])[0][0]
			fun solution() -> f64 solve([[2.0, 1.0], [1.0, 3.0]], [3.0, 5.0])[0]
			""";

		Assert.Equal(11.0, (double)StdPipeline.Run(source, "product").AsF64);
		Assert.Equal(4.0, (double)StdPipeline.Run(source, "multiply").AsF64);
		Assert.Equal(0.8, (double)StdPipeline.Run(source, "solution").AsF64);
	}

	[Fact]
	public void Interpolation_integration_and_roots()
	{
		const string source = """
			fun midpoint() -> f64 interpolate([0.0, 10.0], [0.0, 100.0], 5.0)
			fun square() -> f64 integrate(fun (f64 x) -> f64 x * x, 0.0, 3.0)
			fun root_two() -> f64 root(fun (f64 x) -> f64 x * x - 4.0, 0.0, 10.0)
			""";

		Assert.Equal(50.0, (double)StdPipeline.Run(source, "midpoint").AsF64);
		Assert.Equal(9.0, (double)StdPipeline.Run(source, "square").AsF64, 6);
		Assert.Equal(2.0, (double)StdPipeline.Run(source, "root_two").AsF64, 6);
	}

	[Fact]
	public void Fft_returns_interleaved_pairs()
	{
		const string source = """
			fun values() -> list<f64> fft([1.0, 0.0, 0.0, 0.0])
			""";

		var list = (Kern.Vm.Values.KList)StdPipeline.Run(source, "values").Ref!;
		Assert.Equal(1.0, list[0].AsF64);
		Assert.Equal(1.0, list[2].AsF64);
		Assert.Equal(1.0, list[4].AsF64);
		Assert.Equal(1.0, list[6].AsF64);
	}

	[Fact]
	public void Qr_handles_wide_tall_singular_and_scaled_matrices()
	{
		const string source = """
			fun factor(list<list<f64>> matrix) -> list<list<list<f64>>> num.qr(matrix)
			""";
		double[][][] cases =
		[
			[[1, 2, 3], [4, 5, 6]],
			[[1, 2], [3, 5], [7, 11], [13, 17]],
			[[1, 2], [2, 4]],
			[[0, 1, 3], [0, 2, 4], [0, 3, 5]],
			[[0, 0], [0, 0]],
			[[-3, 2, -1]],
			[[3e-200], [4e-200]],
			[[3e200], [4e200]],
		];
		foreach (double[][] matrix in cases)
		{
			var argument = Kern.Runtime.Num.NumApi.MatrixValue(matrix);
			var parts = StdPipeline.Run(source, "factor", argument).AsObject<KList>();
			Assert.Equal(2, parts.Count);
			double[][] q = ReadMatrix(parts[0]);
			double[][] r = ReadMatrix(parts[1]);
			int m = matrix.Length, n = matrix[0].Length, size = Math.Min(m, n);
			Assert.Equal(m, q.Length);
			Assert.Equal(size, r.Length);
			Assert.All(q, row => Assert.Equal(size, row.Length));
			Assert.All(r, row => Assert.Equal(n, row.Length));

			for (int i = 0; i < size; i++)
			{
				Assert.True(r[i][i] >= 0);
				for (int j = 0; j < i; j++)
					Assert.Equal(0.0, r[i][j]);
				for (int j = 0; j < size; j++)
					Assert.Equal(i == j ? 1.0 : 0.0, q.Sum(row => row[i] * row[j]), 12);
			}

			for (int j = 0; j < n; j++)
			{
				double tolerance = matrix.Max(row => Math.Abs(row[j])) * 1e-12;
				for (int i = 0; i < m; i++)
				{
					double actual = 0;
					for (int k = 0; k < size; k++)
						actual += q[i][k] * r[k][j];
					Assert.InRange(Math.Abs(actual - matrix[i][j]), 0, tolerance);
				}
			}
		}

		static double[][] ReadMatrix(KValue value) =>
			[.. value.AsObject<KList>().Items.Select(row => row.AsObject<KList>().Items.Select(item => item.AsF64).ToArray())];
	}

	[Fact]
	public void Determinant_inverse_rank_qr_and_eigen()
	{
		const string source = """
			fun determinant() -> f64 det([[1.0, 2.0], [3.0, 4.0]])
			fun inverse_first() -> f64 inverse([[4.0, 7.0], [2.0, 6.0]])[0][0]
			fun inverse_second() -> f64 inverse([[4.0, 7.0], [2.0, 6.0]])[1][0]
			fun rank_of_dependent() -> i32 matrix_rank([[1.0, 2.0], [2.0, 4.0]])
			fun rank_of_full() -> i32 matrix_rank([[1.0, 2.0], [3.0, 4.0]])
			fun qr_roundtrip() -> f64 matmul(qr([[1.0, 0.0], [0.0, 1.0]])[0], qr([[1.0, 0.0], [0.0, 1.0]])[1])[1][1]
			fun eigen_values() -> list<f64> eigen_symmetric([[2.0, 1.0], [1.0, 2.0]])[0]
			""";

		Assert.Equal(-2.0, (double)StdPipeline.Run(source, "determinant").AsF64, 6);
		Assert.Equal(0.6, (double)StdPipeline.Run(source, "inverse_first").AsF64, 6);
		Assert.Equal(-0.2, (double)StdPipeline.Run(source, "inverse_second").AsF64, 6);
		Assert.Equal(1, StdPipeline.Run(source, "rank_of_dependent").AsI32);
		Assert.Equal(2, StdPipeline.Run(source, "rank_of_full").AsI32);
		Assert.Equal(1.0, (double)StdPipeline.Run(source, "qr_roundtrip").AsF64, 6);
		var values = (Kern.Vm.Values.KList)StdPipeline.Run(source, "eigen_values").Ref!;
		Assert.Equal(1.0, values[0].AsF64, 6);
		Assert.Equal(3.0, values[1].AsF64, 6);
	}

	[Fact]
	public void Complex_numbers_use_operators()
	{
		const string source = """
			fun modulus() -> f64 complex(3.0, 4.0).abs()
			fun product() -> str (complex(1.0, 2.0) * complex(1.0, -2.0)).to_str()
			""";

		Assert.Equal(5.0, (double)StdPipeline.Run(source, "modulus").AsF64);
		Assert.Equal(KValue.Str("5+0i"), StdPipeline.Run(source, "product"));
	}

	[Fact]
	public void Sparse_matrices_expose_shape_and_operations()
	{
		const string source = """
			fun rows() -> i32 sparse(2, 3, [[0.0, 1.0, 4.0]]).rows
			fun cols() -> i32 sparse(2, 3, [[0.0, 1.0, 4.0]]).cols
			fun nonzeros() -> i32 sparse(2, 3, [[0.0, 1.0, 4.0], [0.0, 1.0, 1.0], [1.0, 2.0, 0.0]]).nonzeros
			fun dense() -> f64 sparse(2, 2, [[0.0, 1.0, 5.0]]).to_dense()[0][1]
			fun missing() -> f64 sparse(2, 2, [[0.0, 1.0, 5.0]]).get(1, 0)
			fun transposed() -> f64 sparse(2, 3, [[0.0, 1.0, 5.0]]).transpose().get(1, 0)
			fun sum() -> f64 sparse(2, 2, [[0.0, 0.0, 1.0]]).add(sparse(2, 2, [[0.0, 0.0, 2.0], [1.0, 1.0, 3.0]])).get(1, 1)
			fun product() -> f64 sparse(2, 2, [[0.0, 0.0, 1.0], [0.0, 1.0, 2.0], [1.0, 0.0, 3.0], [1.0, 1.0, 4.0]]).matmul(sparse(2, 2, [[0.0, 0.0, 5.0], [1.0, 1.0, 6.0]])).get(1, 0)
			fun vector_product() -> f64 sparse(2, 2, [[0.0, 0.0, 1.0], [0.0, 1.0, 2.0], [1.0, 1.0, 3.0]]).matvec([1.0, 10.0])[0]
			""";

		Assert.Equal(2, StdPipeline.Run(source, "rows").AsI32);
		Assert.Equal(3, StdPipeline.Run(source, "cols").AsI32);
		Assert.Equal(1, StdPipeline.Run(source, "nonzeros").AsI32);
		Assert.Equal(5.0, (double)StdPipeline.Run(source, "dense").AsF64);
		Assert.Equal(0.0, (double)StdPipeline.Run(source, "missing").AsF64);
		Assert.Equal(5.0, (double)StdPipeline.Run(source, "transposed").AsF64);
		Assert.Equal(3.0, (double)StdPipeline.Run(source, "sum").AsF64);
		Assert.Equal(15.0, (double)StdPipeline.Run(source, "product").AsF64);
		Assert.Equal(21.0, (double)StdPipeline.Run(source, "vector_product").AsF64);
	}

	[Fact]
	public void Sparse_rejects_out_of_range_entries()
	{
		const string source = """
			fun run() {
				var matrix = sparse(2, 2, [[2.0, 0.0, 1.0]])
			}
			""";

		KernPanic panic = StdPipeline.RunPanics(source, "run");
		Assert.Contains("вне диапазона", panic.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void General_eigen_returns_complex_values_and_vectors()
	{
		const string source = """
			fun rotation_values() -> list<complex> eigen([[0.0, -1.0], [1.0, 0.0]]).values
			fun rotation_vectors() -> list<list<complex>> eigen([[0.0, -1.0], [1.0, 0.0]]).vectors
			fun triangular_values() -> list<complex> eigen([[2.0, 1.0], [0.0, 3.0]]).values
			""";

		var values = (KList)StdPipeline.Run(source, "rotation_values").Ref!;
		Assert.Equal(2, values.Count);
		Assert.Equal(0.0, AsComplex(values[0]).Real, 6);
		Assert.Equal(-1.0, AsComplex(values[0]).Imaginary, 6);
		Assert.Equal(0.0, AsComplex(values[1]).Real, 6);
		Assert.Equal(1.0, AsComplex(values[1]).Imaginary, 6);

		var vectors = (KList)StdPipeline.Run(source, "rotation_vectors").Ref!;
		Assert.Equal(2, vectors.Count);
		AssertEigenResidual([[0.0, -1.0], [1.0, 0.0]], values, vectors);

		var triangular = (KList)StdPipeline.Run(source, "triangular_values").Ref!;
		Assert.Equal(2.0, AsComplex(triangular[0]).Real, 6);
		Assert.Equal(0.0, AsComplex(triangular[0]).Imaginary, 6);
		Assert.Equal(3.0, AsComplex(triangular[1]).Real, 6);
		Assert.Equal(0.0, AsComplex(triangular[1]).Imaginary, 6);
	}

	private static System.Numerics.Complex AsComplex(KValue value) =>
		value.Ref is KNativeBox { Value: Kern.Runtime.Num.KernComplex complex }
			? new System.Numerics.Complex(complex.Re, complex.Im)
			: throw new InvalidOperationException($"не complex: {value.TypeName}");

	private static void AssertEigenResidual(double[][] matrix, KList values, KList vectors)
	{
		for (int index = 0; index < values.Count; index++)
		{
			System.Numerics.Complex value = AsComplex(values[index]);
			var vector = (KList)vectors[index].Ref!;
			for (int row = 0; row < matrix.Length; row++)
			{
				System.Numerics.Complex sum = System.Numerics.Complex.Zero;
				for (int column = 0; column < matrix.Length; column++)
					sum += matrix[row][column] * AsComplex(vector[column]);
				Assert.Equal(0.0, (sum - value * AsComplex(vector[row])).Magnitude, 6);
			}
		}
	}
}
