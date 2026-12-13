using System.Globalization;
using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using M = System.Math;

namespace Kern.Runtime.Color;

[KernType("rgba_color")]
public sealed record Rgba(int R, int G, int B, int A = 255)
{
	public override string ToString() => $"#{R:X2}{G:X2}{B:X2}" + (A == 255 ? "" : $"{A:X2}");
}

[KernModule("kern.color")]
public static class ColorApi
{
	[KernMember]
	public static Rgba Hex(string text)
	{
		string hex = text.StartsWith('#') ? text[1..] : text;
		if (hex.Length is 3 or 4)
			hex = string.Concat(hex.Select(c => new string(c, 2)));
		if (hex.Length == 6) hex += "ff";
		if (hex.Length != 8 || !uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint value))
			throw new KernPanic("color.hex: ожидается RGB, RGBA, RRGGBB или RRGGBBAA");
		return new((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
	}

	[KernMember]
	public static Rgba Rgb(int red, int green, int blue) => Rgba(red, green, blue, 255);

	[KernMember]
	public static Rgba Rgba(int red, int green, int blue, int alpha)
	{
		if ((uint)red > 255 || (uint)green > 255 || (uint)blue > 255 || (uint)alpha > 255)
			throw new KernPanic("color.rgba: компоненты должны быть от 0 до 255");
		return new(red, green, blue, alpha);
	}

	internal static double Fraction(double x) => x is >= 0 and <= 1 ? x :
		throw new KernPanic("color: доля должна быть от 0 до 1");

	private static Rgba Polar(double hue, double chroma, double offset)
	{
		if (!double.IsFinite(hue)) throw new KernPanic("color: нужен конечный угол");
		double h = ((hue % 360 + 360) % 360) / 60;
		double x = chroma * (1 - M.Abs(h % 2 - 1));
		(double r, double g, double b) = (int)h switch
		{
			0 => (chroma, x, 0d), 1 => (x, chroma, 0d), 2 => (0d, chroma, x),
			3 => (0d, x, chroma), 4 => (x, 0d, chroma), _ => (chroma, 0d, x)
		};
		int Component(double c) => (int)M.Round((c + offset) * 255);
		return new(Component(r), Component(g), Component(b));
	}

	[KernMember]
	public static Rgba Hsl(double hue, double saturation, double lightness)
	{
		double c = (1 - M.Abs(2 * Fraction(lightness) - 1)) * Fraction(saturation);
		return Polar(hue, c, lightness - c / 2);
	}

	[KernMember]
	public static Rgba Hsv(double hue, double saturation, double value)
	{
		double c = Fraction(value) * Fraction(saturation);
		return Polar(hue, c, value - c);
	}

	[KernMember]
	public static Rgba Oklch(double lightness, double chroma, double hue)
	{
		Fraction(lightness);
		if (!double.IsFinite(hue) || !double.IsFinite(chroma) || chroma < 0 || chroma > 1)
			throw new KernPanic("color.oklch: нужен конечный угол и насыщенность от 0 до 1");
		double a = chroma * M.Cos(hue % 360 * M.PI / 180);
		double b = chroma * M.Sin(hue % 360 * M.PI / 180);
		double l = M.Pow(lightness + .3963377774 * a + .2158037573 * b, 3);
		double m = M.Pow(lightness - .1055613458 * a - .0638541728 * b, 3);
		double s = M.Pow(lightness - .0894841775 * a - 1.291485548 * b, 3);
		static int Encode(double v) => (int)M.Round(255 * M.Clamp(v <= .0031308 ? 12.92 * v :
			1.055 * M.Pow(v, 1 / 2.4) - .055, 0, 1));
		return new(Encode(4.0767416621*l - 3.3077115913*m + .2309699292*s),
			Encode(-1.2684380046*l + 2.6097574011*m - .3413193965*s),
			Encode(-.0041960863*l - .7034186147*m + 1.707614701*s));
	}
}

[KernType("rgba_color")]
public static class ColorMembers
{
	private static Rgba Get(KNativeBox self) => (Rgba)self.Value;

	[KernProperty] public static string Hex(KNativeBox self) => Get(self).ToString();
	[KernProperty] public static int R(KNativeBox self) => Get(self).R;
	[KernProperty] public static int G(KNativeBox self) => Get(self).G;
	[KernProperty] public static int B(KNativeBox self) => Get(self).B;
	[KernProperty] public static int A(KNativeBox self) => Get(self).A;
	[KernProperty] public static double Luminance(KNativeBox self) => Light(Get(self));

	/// <summary>Тон в градусах, насыщенность и светлота от 0 до 1.</summary>
	[KernProperty, KernReturn("list<f64>")]
	public static KValue Hsl(KNativeBox self) => Polar(self, false);

	[KernProperty, KernReturn("list<f64>")]
	public static KValue Hsv(KNativeBox self) => Polar(self, true);

	private static KValue Polar(KNativeBox self, bool hsv)
	{
		double r = R(self) / 255d, g = G(self) / 255d, b = B(self) / 255d;
		double hi = M.Max(r, M.Max(g, b)), lo = M.Min(r, M.Min(g, b));
		double range = hi - lo, l = (hi + lo) / 2;
		double hue = range == 0 ? 0 : hi == r ? (g - b) / range :
			hi == g ? 2 + (b - r) / range : 4 + (r - g) / range;
		double s = range == 0 ? 0 : range / (hsv ? hi : 1 - M.Abs(2 * l - 1));
		return KValue.Obj(new KList(null, [KValue.F64((hue * 60 + 360) % 360),
			KValue.F64(M.Clamp(s, 0, 1)), KValue.F64(hsv ? hi : l)]));
	}

	/// <summary>Линейный градиент в sRGB, включая оба конца.</summary>
	[KernMember, KernReturn("list<rgba_color>")]
	public static KValue Gradient(KNativeBox self, Rgba other, int steps)
	{
		if (steps is < 2 or > 65536) throw new KernPanic("color.gradient: нужно от 2 до 65536 цветов");
		return KValue.Obj(new KList(null, Enumerable.Range(0, steps).Select(i =>
			KValue.Obj(new KNativeBox(Mix(self, other, (double)i / (steps - 1)))))));
	}

	private static double Light(Rgba c)
	{
		static double Linear(double v) => v <= .04045 ? v / 12.92 : M.Pow((v + .055) / 1.055, 2.4);
		return .2126 * Linear(c.R / 255d) + .7152 * Linear(c.G / 255d) + .0722 * Linear(c.B / 255d);
	}

	[KernMember]
	public static double Contrast(KNativeBox self, Rgba other)
	{
		double a = Luminance(self), b = Light(other);
		return (M.Max(a, b) + .05) / (M.Min(a, b) + .05);
	}

	[KernMember]
	public static Rgba Alpha(KNativeBox self, double opacity) =>
		Get(self) with { A = (int)M.Round(255 * ColorApi.Fraction(opacity)) };

	[KernMember]
	public static Rgba Mix(KNativeBox self, Rgba other, double amount)
	{
		ColorApi.Fraction(amount);
		var c = Get(self);
		int Blend(int a, int b) => (int)M.Round(a + (b - a) * amount);
		return new(Blend(c.R, other.R), Blend(c.G, other.G), Blend(c.B, other.B), Blend(c.A, other.A));
	}

	[KernMember] public static Rgba Lighten(KNativeBox self, double amount) => Mix(self, new(255, 255, 255, A(self)), amount);
	[KernMember] public static Rgba Darken(KNativeBox self, double amount) => Mix(self, new(0, 0, 0, A(self)), amount);
}
