using System.Numerics;
using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Num;

/// <summary>
/// Результат <c>num.eigen</c>: собственные значения и соответствующие им векторы.
/// Значения — <c>list&lt;complex&gt;</c> по возрастанию (сначала действительная часть, затем
/// мнимая), строки <c>vectors</c> — единичные комплексные собственные векторы.
/// </summary>
[KernType("eigen_result")]
public sealed class KernEigenResult(KValue values, KValue vectors)
{
	public KValue Values { get; } = values;
	public KValue Vectors { get; } = vectors;
}

/// <summary>Члены нативного типа <c>eigen_result</c>.</summary>
[KernType("eigen_result")]
public static class EigenResultApi
{
	/// <summary><c>result.values</c>: собственные значения.</summary>
	[KernProperty]
	[KernReturn("list<complex>")]
	public static KValue Values(KNativeBox self) => Require(self).Values;

	/// <summary><c>result.vectors</c>: собственные векторы (по строкам).</summary>
	[KernProperty]
	[KernReturn("list<list<complex>>")]
	public static KValue Vectors(KNativeBox self) => Require(self).Vectors;

	private static KernEigenResult Require(KNativeBox self) => self.Value switch
	{
		KernEigenResult result => result,
		_ => throw new KernPanic($"ожидался eigen_result, получено {self.Value.GetType().Name}"),
	};
}

/// <summary>Общие собственные значения <c>kern.num</c> (продолжение <see cref="NumApi"/>).</summary>
public static partial class NumApi
{
	/// <summary>
	/// <c>eigen(a[, iterations])</c>: собственные значения и векторы действительной матрицы
	/// (не обязательно симметричной). Результат <c>eigen_result</c> с полями <c>values</c> и
	/// <c>vectors</c>; для симметричных матриц по-прежнему есть <c>eigen_symmetric</c>.
	/// </summary>
	[KernMember]
	public static KernEigenResult Eigen(KValue matrix) => Eigen(matrix, 100);

	/// <summary><c>eigen(a, iterations)</c>: QR-алгоритм с ограничением числа шагов.</summary>
	[KernMember]
	public static KernEigenResult Eigen(KValue matrix, int iterations)
	{
		double[][] source = Square(matrix, "eigen");
		var (values, vectors) = EigenMath.Compute(source, iterations);
		return new KernEigenResult(
			KValue.Obj(new KList(null, values.Select(ComplexValue))),
			KValue.Obj(new KList(null, vectors.Select(row =>
				KValue.Obj(new KList(null, row.Select(ComplexValue)))))));
	}

	private static KValue ComplexValue(Complex value) =>
		KValue.Obj(new KNativeBox(new KernComplex(value.Real, value.Imaginary)));
}
