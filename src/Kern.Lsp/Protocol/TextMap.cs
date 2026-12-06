namespace Kern.Lsp.Protocol;

/// <summary>
/// Перевод между абсолютным смещением в тексте и LSP-позицией (строка/символ).
/// Смещения C# и LSP совпадают: обе считают UTF-16 code units.
/// </summary>
public sealed class TextMap
{
	private readonly int _length;
	private readonly List<int> _lineStarts = [0];
	private readonly List<int> _lineEnds = [];

	public TextMap(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		_length = text.Length;
		for (var index = 0; index < text.Length; index++)
		{
			if (text[index] is not ('\r' or '\n'))
				continue;
			_lineEnds.Add(index);
			if (text[index] == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
				index++;
			_lineStarts.Add(index + 1);
		}
		_lineEnds.Add(_length);
	}

	public (int Line, int Character) Position(int offset)
	{
		offset = System.Math.Clamp(offset, 0, _length);
		int line = _lineStarts.BinarySearch(offset);
		if (line < 0)
			line = ~line - 1;
		return (line, System.Math.Min(offset, _lineEnds[line]) - _lineStarts[line]);
	}

	public int Offset(int line, int character)
	{
		if (line < 0)
			return 0;
		if (line >= _lineStarts.Count)
			return _length;
		int start = _lineStarts[line];
		return start + System.Math.Clamp(character, 0, _lineEnds[line] - start);
	}

	/// <summary>LSP-диапазон по началу и длине (для <c>TextSpan</c>).</summary>
	public object Range(int start, int length)
	{
		var from = Position(start);
		var to = Position(start + System.Math.Max(0, length));
		return new
		{
			start = new { line = from.Line, character = from.Character },
			end = new { line = to.Line, character = to.Character },
		};
	}
}
