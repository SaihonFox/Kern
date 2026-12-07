using Kern.Binding.Attributes;
using Kern.Vm.Values;

namespace Kern.Runtime.Num;

/// <summary>Разреженные матрицы <c>kern.num</c> (продолжение <see cref="NumApi"/>).</summary>
public static partial class NumApi
{
	/// <summary>
	/// <c>sparse(rows, cols, entries)</c>: разреженная матрица <c>rows×cols</c> из COO-троек
	/// <c>[строка, столбец, значение]</c>. Повторяющиеся координаты складываются, нули не
	/// хранятся; координаты и размеры проверяются.
	/// </summary>
	[KernMember]
	public static KernSparseMatrix Sparse(int rows, int columns, KValue entries) =>
		SparseMath.Create(rows, columns, entries);
}
