using System.Globalization;
using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Num;

/// <summary>Вектор из двух <c>f64</c> (<c>vec2</c>).</summary>
[KernType("vec2")]
public sealed class KernVec2(double x, double y)
{
	public double X { get; } = x;
	public double Y { get; } = y;
}

/// <summary>Конструктор, члены и операторы <c>vec2</c>.</summary>
[KernType("vec2")]
public static class Vec2Api
{
	/// <summary><c>vec2(x, y)</c>.</summary>
	[KernCtor]
	[KernName("vec2")]
	public static KernVec2 Create(double x, double y) => new(x, y);

	/// <summary><c>v.x</c>.</summary>
	[KernProperty]
	public static double X(KNativeBox self) => Require(self).X;

	/// <summary><c>v.y</c>.</summary>
	[KernProperty]
	public static double Y(KNativeBox self) => Require(self).Y;

	/// <summary><c>v.length</c>: евклидова норма.</summary>
	[KernProperty]
	public static double Length(KNativeBox self) => VectorMath.Length([Require(self).X, Require(self).Y]);

	/// <summary><c>a.dot(b)</c>: скалярное произведение.</summary>
	[KernMember]
	public static double Dot(KNativeBox self, KernVec2 other) =>
		VectorMath.Dot([Require(self).X, Require(self).Y], [other.X, other.Y]);

	/// <summary><c>v.normalized()</c>: единичный вектор (паника для нулевого).</summary>
	[KernMember]
	public static KernVec2 Normalized(KNativeBox self) =>
		VectorMath.Normalize(Require(self), (x, y, _, _) => new(x, y));

	/// <summary><c>a + b</c>.</summary>
	[KernMember(Operator = "+")]
	public static KernVec2 Add(KNativeBox self, KernVec2 other) =>
		new(Require(self).X + other.X, Require(self).Y + other.Y);

	/// <summary><c>a - b</c>.</summary>
	[KernMember(Operator = "-")]
	public static KernVec2 Subtract(KNativeBox self, KernVec2 other) =>
		new(Require(self).X - other.X, Require(self).Y - other.Y);

	/// <summary><c>v * k</c>: умножение на скаляр.</summary>
	[KernMember(Operator = "*")]
	public static KernVec2 Multiply(KNativeBox self, double scalar) =>
		new(Require(self).X * scalar, Require(self).Y * scalar);

	/// <summary><c>v / k</c>: деление на скаляр (паника при нуле).</summary>
	[KernMember(Operator = "/")]
	public static KernVec2 Divide(KNativeBox self, double scalar) =>
		new(Require(self).X / VectorMath.Scalar(scalar), Require(self).Y / VectorMath.Scalar(scalar));

	/// <summary><c>a == b</c>.</summary>
	[KernMember(Operator = "==")]
	public static bool Equal(KNativeBox self, KernVec2 other) =>
		Require(self).X == other.X && Require(self).Y == other.Y;

	/// <summary><c>a != b</c>.</summary>
	[KernMember(Operator = "!=")]
	public static bool NotEqual(KNativeBox self, KernVec2 other) => !Equal(self, other);

	/// <summary><c>v.to_str()</c>: <c>vec2(1.5, -2)</c>.</summary>
	[KernMember]
	[KernName("to_str")]
	public static string ToStr(KNativeBox self)
	{
		KernVec2 value = Require(self);
		return VectorMath.Text("vec2", value.X, value.Y);
	}

	private static KernVec2 Require(KNativeBox self) => self.Value switch
	{
		KernVec2 value => value,
		_ => throw new KernPanic($"ожидался vec2, получено {self.Value.GetType().Name}"),
	};
}

/// <summary>Вектор из трёх <c>f64</c> (<c>vec3</c>).</summary>
[KernType("vec3")]
public sealed class KernVec3(double x, double y, double z)
{
	public double X { get; } = x;
	public double Y { get; } = y;
	public double Z { get; } = z;
}

/// <summary>Конструктор, члены и операторы <c>vec3</c>.</summary>
[KernType("vec3")]
public static class Vec3Api
{
	/// <summary><c>vec3(x, y, z)</c>.</summary>
	[KernCtor]
	[KernName("vec3")]
	public static KernVec3 Create(double x, double y, double z) => new(x, y, z);

	/// <summary><c>v.x</c>.</summary>
	[KernProperty]
	public static double X(KNativeBox self) => Require(self).X;

	/// <summary><c>v.y</c>.</summary>
	[KernProperty]
	public static double Y(KNativeBox self) => Require(self).Y;

	/// <summary><c>v.z</c>.</summary>
	[KernProperty]
	public static double Z(KNativeBox self) => Require(self).Z;

	/// <summary><c>v.length</c>: евклидова норма.</summary>
	[KernProperty]
	public static double Length(KNativeBox self) => VectorMath.Length([Require(self).X, Require(self).Y, Require(self).Z]);

	/// <summary><c>a.dot(b)</c>: скалярное произведение.</summary>
	[KernMember]
	public static double Dot(KNativeBox self, KernVec3 other) =>
		VectorMath.Dot([Require(self).X, Require(self).Y, Require(self).Z], [other.X, other.Y, other.Z]);

	/// <summary><c>v.normalized()</c>: единичный вектор (паника для нулевого).</summary>
	[KernMember]
	public static KernVec3 Normalized(KNativeBox self) =>
		VectorMath.Normalize(Require(self), (x, y, z, _) => new(x, y, z));

	/// <summary><c>a + b</c>.</summary>
	[KernMember(Operator = "+")]
	public static KernVec3 Add(KNativeBox self, KernVec3 other) =>
		new(Require(self).X + other.X, Require(self).Y + other.Y, Require(self).Z + other.Z);

	/// <summary><c>a - b</c>.</summary>
	[KernMember(Operator = "-")]
	public static KernVec3 Subtract(KNativeBox self, KernVec3 other) =>
		new(Require(self).X - other.X, Require(self).Y - other.Y, Require(self).Z - other.Z);

	/// <summary><c>v * k</c>: умножение на скаляр.</summary>
	[KernMember(Operator = "*")]
	public static KernVec3 Multiply(KNativeBox self, double scalar) =>
		new(Require(self).X * scalar, Require(self).Y * scalar, Require(self).Z * scalar);

	/// <summary><c>v / k</c>: деление на скаляр (паника при нуле).</summary>
	[KernMember(Operator = "/")]
	public static KernVec3 Divide(KNativeBox self, double scalar)
	{
		double divisor = VectorMath.Scalar(scalar);
		KernVec3 value = Require(self);
		return new(value.X / divisor, value.Y / divisor, value.Z / divisor);
	}

	/// <summary><c>a == b</c>.</summary>
	[KernMember(Operator = "==")]
	public static bool Equal(KNativeBox self, KernVec3 other) =>
		Require(self).X == other.X && Require(self).Y == other.Y && Require(self).Z == other.Z;

	/// <summary><c>a != b</c>.</summary>
	[KernMember(Operator = "!=")]
	public static bool NotEqual(KNativeBox self, KernVec3 other) => !Equal(self, other);

	/// <summary><c>v.to_str()</c>: <c>vec3(1, 2, 3)</c>.</summary>
	[KernMember]
	[KernName("to_str")]
	public static string ToStr(KNativeBox self)
	{
		KernVec3 value = Require(self);
		return VectorMath.Text("vec3", value.X, value.Y, value.Z);
	}

	private static KernVec3 Require(KNativeBox self) => self.Value switch
	{
		KernVec3 value => value,
		_ => throw new KernPanic($"ожидался vec3, получено {self.Value.GetType().Name}"),
	};
}

/// <summary>Вектор из четырёх <c>f64</c> (<c>vec4</c>).</summary>
[KernType("vec4")]
public sealed class KernVec4(double x, double y, double z, double w)
{
	public double X { get; } = x;
	public double Y { get; } = y;
	public double Z { get; } = z;
	public double W { get; } = w;
}

/// <summary>Конструктор, члены и операторы <c>vec4</c>.</summary>
[KernType("vec4")]
public static class Vec4Api
{
	/// <summary><c>vec4(x, y, z, w)</c>.</summary>
	[KernCtor]
	[KernName("vec4")]
	public static KernVec4 Create(double x, double y, double z, double w) => new(x, y, z, w);

	/// <summary><c>v.x</c>.</summary>
	[KernProperty]
	public static double X(KNativeBox self) => Require(self).X;

	/// <summary><c>v.y</c>.</summary>
	[KernProperty]
	public static double Y(KNativeBox self) => Require(self).Y;

	/// <summary><c>v.z</c>.</summary>
	[KernProperty]
	public static double Z(KNativeBox self) => Require(self).Z;

	/// <summary><c>v.w</c>.</summary>
	[KernProperty]
	public static double W(KNativeBox self) => Require(self).W;

	/// <summary><c>v.length</c>: евклидова норма.</summary>
	[KernProperty]
	public static double Length(KNativeBox self) =>
		VectorMath.Length([Require(self).X, Require(self).Y, Require(self).Z, Require(self).W]);

	/// <summary><c>a.dot(b)</c>: скалярное произведение.</summary>
	[KernMember]
	public static double Dot(KNativeBox self, KernVec4 other) =>
		VectorMath.Dot(
			[Require(self).X, Require(self).Y, Require(self).Z, Require(self).W],
			[other.X, other.Y, other.Z, other.W]);

	/// <summary><c>v.normalized()</c>: единичный вектор (паника для нулевого).</summary>
	[KernMember]
	public static KernVec4 Normalized(KNativeBox self) =>
		VectorMath.Normalize(Require(self), (x, y, z, w) => new(x, y, z, w));

	/// <summary><c>a + b</c>.</summary>
	[KernMember(Operator = "+")]
	public static KernVec4 Add(KNativeBox self, KernVec4 other) =>
		new(Require(self).X + other.X, Require(self).Y + other.Y, Require(self).Z + other.Z,
			Require(self).W + other.W);

	/// <summary><c>a - b</c>.</summary>
	[KernMember(Operator = "-")]
	public static KernVec4 Subtract(KNativeBox self, KernVec4 other) =>
		new(Require(self).X - other.X, Require(self).Y - other.Y, Require(self).Z - other.Z,
			Require(self).W - other.W);

	/// <summary><c>v * k</c>: умножение на скаляр.</summary>
	[KernMember(Operator = "*")]
	public static KernVec4 Multiply(KNativeBox self, double scalar)
	{
		KernVec4 value = Require(self);
		return new(value.X * scalar, value.Y * scalar, value.Z * scalar, value.W * scalar);
	}

	/// <summary><c>v / k</c>: деление на скаляр (паника при нуле).</summary>
	[KernMember(Operator = "/")]
	public static KernVec4 Divide(KNativeBox self, double scalar)
	{
		double divisor = VectorMath.Scalar(scalar);
		KernVec4 value = Require(self);
		return new(value.X / divisor, value.Y / divisor, value.Z / divisor, value.W / divisor);
	}

	/// <summary><c>a == b</c>.</summary>
	[KernMember(Operator = "==")]
	public static bool Equal(KNativeBox self, KernVec4 other) =>
		Require(self).X == other.X && Require(self).Y == other.Y &&
		Require(self).Z == other.Z && Require(self).W == other.W;

	/// <summary><c>a != b</c>.</summary>
	[KernMember(Operator = "!=")]
	public static bool NotEqual(KNativeBox self, KernVec4 other) => !Equal(self, other);

	/// <summary><c>v.to_str()</c>: <c>vec4(1, 2, 3, 4)</c>.</summary>
	[KernMember]
	[KernName("to_str")]
	public static string ToStr(KNativeBox self)
	{
		KernVec4 value = Require(self);
		return VectorMath.Text("vec4", value.X, value.Y, value.Z, value.W);
	}

	private static KernVec4 Require(KNativeBox self) => self.Value switch
	{
		KernVec4 value => value,
		_ => throw new KernPanic($"ожидался vec4, получено {self.Value.GetType().Name}"),
	};
}

/// <summary>Общая арифметика векторов: норма, скалярное произведение, нормализация.</summary>
internal static class VectorMath
{
	public static double Length(double[] values) => ScaledLength(values, out double scale) * scale;

	private static double ScaledLength(double[] values, out double scale)
	{
		scale = 0;
		foreach (double value in values)
			scale = System.Math.Max(scale, System.Math.Abs(value));
		if (scale == 0 || !double.IsFinite(scale))
			scale = 1;

		double sum = 0;
		foreach (double value in values)
		{
			double scaled = value / scale;
			sum += scaled * scaled;
		}
		return System.Math.Sqrt(sum);
	}

	public static double Dot(double[] left, double[] right)
	{
		double sum = 0;
		for (var index = 0; index < left.Length; index++)
			sum += left[index] * right[index];
		return sum;
	}

	/// <summary>Проверить скаляр-делитель и вернуть его (паника при нуле).</summary>
	public static double Scalar(double value)
	{
		if (value == 0)
			throw new KernPanic("вектор: деление на нулевой скаляр");
		return value;
	}

	/// <summary>Нормализовать компоненты; длины хватает для любого <c>vec2/vec3/vec4</c>.</summary>
	public static TVector Normalize<TVector>(TVector vector, Func<double, double, double, double, TVector> create)
		where TVector : class
	{
		double[] values = Components(vector);
		double norm = ScaledLength(values, out double scale);
		if (norm == 0)
			throw new KernPanic("вектор: нельзя нормализовать нулевой вектор");
		return create((values[0] / scale) / norm, (values[1] / scale) / norm,
			values.Length > 2 ? (values[2] / scale) / norm : 0,
			values.Length > 3 ? (values[3] / scale) / norm : 0);
	}

	/// <summary>Текстовое представление <c>vecN(...)</c> с инвариантной культурой.</summary>
	public static string Text(string name, params double[] values) =>
		name + "(" + string.Join(", ", values.Select(value => value.ToString("R", CultureInfo.InvariantCulture))) + ")";

	private static double[] Components(object vector) => vector switch
	{
		KernVec2 value => [value.X, value.Y],
		KernVec3 value => [value.X, value.Y, value.Z],
		KernVec4 value => [value.X, value.Y, value.Z, value.W],
		_ => throw new KernPanic($"ожидался вектор, получено {vector.GetType().Name}"),
	};
}
