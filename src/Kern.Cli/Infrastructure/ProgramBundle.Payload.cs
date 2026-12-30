using System.Buffers.Binary;

namespace Kern.Cli.Infrastructure;

internal static partial class ProgramBundle
{
	internal static ReadOnlySpan<byte> Marker => "KERN-KBC-END"u8;
	internal static readonly int PayloadLength = FindPayload();
	public static bool HasPayload => PayloadLength > 0;

	private static int FindPayload()
	{
		if (Environment.ProcessPath is not { } path)
			return 0;
		using var file = File.OpenRead(path);
		Span<byte> tail = stackalloc byte[sizeof(int) + Marker.Length];
		if (file.Length < tail.Length)
			return 0;
		file.Seek(-tail.Length, SeekOrigin.End);
		file.ReadExactly(tail);
		int length = BinaryPrimitives.ReadInt32LittleEndian(tail);
		return tail[sizeof(int)..].SequenceEqual(Marker) && length <= file.Length - tail.Length ? length : 0;
	}

	public static byte[]? ReadPayload()
	{
		if (!HasPayload)
			return null;
		using var file = File.OpenRead(Environment.ProcessPath!);
		file.Seek(-(long)PayloadLength - sizeof(int) - Marker.Length, SeekOrigin.End);
		byte[] bytes = new byte[PayloadLength];
		file.ReadExactly(bytes);
		return bytes;
	}
}
