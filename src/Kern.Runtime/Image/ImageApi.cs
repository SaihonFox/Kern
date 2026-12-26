using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Runtime.Color;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using SkiaSharp;

namespace Kern.Runtime.Image;

[KernType("bitmap")]
public sealed record Bitmap(int Width, int Height, SKColor[] Pixels)
{
	internal SKBitmap Copy() => new(Width, Height) { Pixels = Pixels };
	internal static Bitmap Read(SKBitmap source) => new(source.Width, source.Height, source.Pixels);
	internal static SKColor Pixel(Rgba c) => new((byte)c.R, (byte)c.G, (byte)c.B, (byte)c.A);
	internal static void Check(int width, int height)
	{
		if (width <= 0 || height <= 0 || (long)width * height > 32_000_000)
			throw new KernPanic("image: размеры должны быть положительными, не более 32 млн пикселей");
	}
}

[KernModule("kern.image")]
public static class ImageApi
{
	[KernMember]
	public static Bitmap Create(int width, int height, Rgba background)
	{
		Bitmap.Check(width, height);
		var pixels = new SKColor[width * height];
		Array.Fill(pixels, Bitmap.Pixel(background));
		return new(width, height, pixels);
	}

	/// <summary>Теги EXIF из файла в виде строк с именем секции и тега.</summary>
	[KernMember, KernCapability("fs.read", PathArgument = 0)]
	public static KResult<KList<string>, string> Exif(string path)
	{
		try
		{
			using var stream = File.OpenRead(path);
			var tags = MetadataExtractor.ImageMetadataReader.ReadMetadata(stream)
				.OfType<MetadataExtractor.Formats.Exif.ExifDirectoryBase>()
				.SelectMany(d => d.Tags.Select(tag => KValue.Str($"{d.Name}.{tag.Name}={tag.Description}")));
			return KResult<KList<string>, string>.Success(new(KValue.Obj(new Kern.Vm.Values.KList(null, tags))));
		}
		catch (Exception e) when (e is not OutOfMemoryException)
		{
			return KResult<KList<string>, string>.Failure($"Не удалось прочитать EXIF: {e.Message}");
		}
	}

	[KernMember, KernCapability("fs.read", PathArgument = 0)]
	public static KResult<Bitmap, string> Open(string path)
	{
		try
		{
			using var stream = File.OpenRead(path);
			using var codec = SKCodec.Create(stream);
			if (codec == null) return KResult<Bitmap, string>.Failure("image.open: неизвестный формат");
			Bitmap.Check(codec.Info.Width, codec.Info.Height);
			using var bitmap = new SKBitmap(codec.Info.Width, codec.Info.Height);
			if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
				return KResult<Bitmap, string>.Failure("image.open: повреждённое изображение");
			return KResult<Bitmap, string>.Success(Bitmap.Read(bitmap));
		}
		catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException or KernPanic or NotSupportedException)
		{
			return KResult<Bitmap, string>.Failure($"Не удалось открыть изображение: {e.Message}");
		}
	}
}

[KernType("bitmap")]
public static class BitmapMembers
{
	private static Bitmap Get(KNativeBox self) => (Bitmap)self.Value;

	[KernProperty] public static int Width(KNativeBox self) => Get(self).Width;
	[KernProperty] public static int Height(KNativeBox self) => Get(self).Height;

	[KernMember]
	public static Rgba Pixel(KNativeBox self, int x, int y)
	{
		var b = Get(self);
		if ((uint)x >= b.Width || (uint)y >= b.Height) throw new KernPanic("image: пиксель вне изображения");
		var c = b.Pixels[y * b.Width + x];
		return new(c.Red, c.Green, c.Blue, c.Alpha);
	}

	[KernMember, KernCapability("fs.write", PathArgument = 1)]
	public static KResult<bool, string> Save(KNativeBox self, string path)
	{
		try
		{
			SKEncodedImageFormat format = Path.GetExtension(path).ToLowerInvariant() switch
			{
				".png" => SKEncodedImageFormat.Png,
				".jpg" or ".jpeg" => SKEncodedImageFormat.Jpeg,
				".webp" => SKEncodedImageFormat.Webp,
				_ => throw new ArgumentException("Ожидается расширение .png, .jpg, .jpeg или .webp")
			};
			using var bitmap = Get(self).Copy();
			using var data = bitmap.Encode(format, 92);
			if (data == null) return KResult<bool, string>.Failure("image.save: формат не поддерживается");
			using var stream = File.Create(path);
			data.SaveTo(stream);
			return KResult<bool, string>.Success(true);
		}
		catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException or NotSupportedException)
		{
			return KResult<bool, string>.Failure($"Не удалось сохранить изображение: {e.Message}");
		}
	}

	private static Bitmap Draw(KNativeBox self, int width, int height, Action<SKCanvas, SKBitmap> paint)
	{
		Bitmap.Check(width, height);
		using var source = Get(self).Copy();
		using var target = new SKBitmap(width, height);
		using var canvas = new SKCanvas(target);
		canvas.Clear(SKColors.Transparent);
		paint(canvas, source);
		canvas.Flush();
		return Bitmap.Read(target);
	}

	[KernMember]
	public static Bitmap Resize(KNativeBox self, int width, int height)
	{
		Bitmap.Check(width, height);
		using var source = Get(self).Copy();
		using var target = source.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKFilterMode.Linear));
		return Bitmap.Read(target ?? throw new KernPanic("image.resize: не удалось изменить размер"));
	}

	[KernMember]
	public static Bitmap Thumbnail(KNativeBox self, int maxWidth, int maxHeight)
	{
		Bitmap.Check(maxWidth, maxHeight);
		var b = Get(self);
		double scale = System.Math.Min((double)maxWidth / b.Width, (double)maxHeight / b.Height);
		return scale >= 1 ? b : Resize(self, System.Math.Max(1, (int)System.Math.Round(b.Width * scale)),
			System.Math.Max(1, (int)System.Math.Round(b.Height * scale)));
	}

	[KernMember]
	public static Bitmap Crop(KNativeBox self, int x, int y, int width, int height)
	{
		if (x < 0 || y < 0 || (long)x + width > Width(self) || (long)y + height > Height(self))
			throw new KernPanic("image.crop: область выходит за границы изображения");
		return Draw(self, width, height, (c, b) => c.DrawBitmap(b, -x, -y, new SKSamplingOptions(SKFilterMode.Nearest)));
	}

	[KernMember]
	public static Bitmap Flip(KNativeBox self, bool horizontal) =>
		Draw(self, Width(self), Height(self), (c, b) =>
		{
			c.Scale(horizontal ? -1 : 1, horizontal ? 1 : -1, b.Width / 2f, b.Height / 2f);
			c.DrawBitmap(b, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
		});

	[KernMember]
	public static Bitmap Rotate(KNativeBox self, double degrees)
	{
		if (!double.IsFinite(degrees)) throw new KernPanic("image.rotate: неверный угол");
		double angle = degrees % 360 * System.Math.PI / 180;
		double x = System.Math.Abs(System.Math.Cos(angle)), y = System.Math.Abs(System.Math.Sin(angle));
		int w = (int)System.Math.Ceiling(Width(self) * x + Height(self) * y - 1e-8);
		int h = (int)System.Math.Ceiling(Height(self) * x + Width(self) * y - 1e-8);
		return Draw(self, w, h, (c, b) =>
		{
			c.Translate(w / 2f, h / 2f);
			c.RotateDegrees((float)(degrees % 360));
			c.DrawBitmap(b, -b.Width / 2f, -b.Height / 2f, new SKSamplingOptions(SKFilterMode.Nearest));
		});
	}

	[KernMember]
	public static Bitmap Grayscale(KNativeBox self)
	{
		var image = Get(self);
		return image with { Pixels = Array.ConvertAll(image.Pixels, pixel =>
		{
			byte gray = (byte)((299 * pixel.Red + 587 * pixel.Green + 114 * pixel.Blue + 500) / 1000);
			return new SKColor(gray, gray, gray, pixel.Alpha);
		}) };
	}

	[KernMember]
	public static Bitmap Blur(KNativeBox self, int radius)
	{
		if (radius is < 0 or > 256) throw new KernPanic("image.blur: радиус от 0 до 256");
		if (radius == 0) return Get(self);
		return Draw(self, Width(self), Height(self), (c, b) =>
		{
			using var filter = SKImageFilter.CreateBlur(radius, radius, SKShaderTileMode.Clamp);
			using var paint = new SKPaint { ImageFilter = filter };
			c.DrawBitmap(b, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest), paint);
		});
	}

	[KernMember]
	public static Bitmap Rect(KNativeBox self, int x, int y, int width, int height, Rgba color) =>
		Draw(self, Width(self), Height(self), (c, b) =>
		{
			c.DrawBitmap(b, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
			using var paint = new SKPaint { Color = Bitmap.Pixel(color) };
			c.DrawRect(x, y, width, height, paint);
		});

	[KernMember]
	public static Bitmap Text(KNativeBox self, string text, int x, int y, int size, Rgba color) =>
		Draw(self, Width(self), Height(self), (c, b) =>
		{
			if (size is < 1 or > 4096) throw new KernPanic("image.text: размер от 1 до 4096");
			c.DrawBitmap(b, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
			using var font = new SKFont(SKTypeface.Default, size);
			using var paint = new SKPaint { Color = Bitmap.Pixel(color), IsAntialias = true };
			c.DrawText(text, x, y, SKTextAlign.Left, font, paint);
		});
}
