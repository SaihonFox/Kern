using System.Globalization;
using System.Text;
using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Tui;

[KernModule("kern.tui.widgets")]
public static class Widgets
{
	[KernMember]
	public static string ReadKey()
	{
		if (Console.IsInputRedirected)
			throw new KernPanic("tui: для чтения клавиш нужен терминал");
		var key = Console.ReadKey(true);
		return key.Key switch
		{
			ConsoleKey.UpArrow => "up",
			ConsoleKey.DownArrow => "down",
			ConsoleKey.Tab => "tab",
			ConsoleKey.Backspace => "backspace",
			ConsoleKey.Enter => "enter",
			ConsoleKey.Escape => "escape",
			_ => char.IsControl(key.KeyChar) ? "" : key.KeyChar.ToString()
		};
	}
}

/// <summary>Окно с вертикальной компоновкой и общим фокусом для списков и полей.</summary>
[KernType("tui_window")]
public sealed class Window
{
	private sealed record Row(string Text, string? Field = null, int Index = -1)
	{
		public bool Selectable => Field != null || Index >= 0;
	}

	private readonly List<Row> _rows = [];
	private readonly Dictionary<string, string> _fields = [];
	private int _focus = -1;
	private int _indent;
	private int _color;

	private static Window Get(KNativeBox self) => (Window)self.Value;
	private static string Clean(string text) => new([.. text.Where(c => !char.IsControl(c))]);

	private void Add(Row row)
	{
		if (_focus < 0 && row.Selectable)
			_focus = _rows.Count;
		_rows.Add(row with { Text = new string(' ', _indent) + Clean(row.Text) });
	}

	[KernCtor]
	[KernName("tui_window")]
	public static Window Create(string title)
	{
		var window = new Window();
		window.Add(new Row(title));
		return window;
	}

	[KernMember]
	public static void Theme(KNativeBox self, int color)
	{
		if (color is < 0 or > 7)
			throw new KernPanic("tui: цвет должен быть от 0 до 7");
		Get(self)._color = color;
	}

	[KernMember]
	public static void Panel(KNativeBox self, string title, int indent)
	{
		if (indent is < 0 or > 128)
			throw new KernPanic("tui: отступ должен быть от 0 до 128");
		var window = Get(self);
		window._indent = indent;
		window.Add(new Row($"[{title}]"));
	}

	[KernMember]
	public static void Choices(KNativeBox self, KList<string> labels)
	{
		int index = 0;
		foreach (string label in labels.ToArray())
			Get(self).Add(new Row(label, Index: index++));
	}

	[KernMember]
	public static void Field(KNativeBox self, string name, string initial)
	{
		var window = Get(self);
		if (!window._fields.TryAdd(name, Clean(initial)))
			throw new KernPanic($"tui: поле «{name}» уже существует");
		window.Add(new Row(name + ": ", name));
	}

	[KernMember]
	public static string Value(KNativeBox self, string name) =>
		Get(self)._fields.TryGetValue(name, out string? value) ? value : throw new KernPanic($"tui: нет поля «{name}»");

	[KernMember]
	public static void Table(KNativeBox self, int columns, KList<string> cells)
	{
		var data = cells.ToArray().Select(Clean).ToArray();
		if (columns <= 0 || data.Length % columns != 0)
			throw new KernPanic("tui: нужна прямоугольная таблица с положительным числом столбцов");
		if (data.Length == 0)
			return;
		var widths = new int[columns];
		for (int i = 0; i < data.Length; i++)
			widths[i % columns] = Math.Max(widths[i % columns], data[i].Length);
		foreach (var row in data.Chunk(columns))
			Get(self).Add(new Row(string.Join(" | ", row.Select((cell, i) => cell.PadRight(widths[i])))));
	}

	[KernMember]
	public static int Selected(KNativeBox self)
	{
		var window = Get(self);
		return window._focus < 0 ? -1 : window._rows[window._focus].Index;
	}

	[KernMember]
	public static bool Click(KNativeBox self, int x, int y)
	{
		var window = Get(self);
		if (y < 1 || y > window._rows.Count || x < 1 || x > window.Width() || !window._rows[y - 1].Selectable)
			return false;
		window._focus = y - 1;
		return true;
	}

	/// <summary>Левая кнопка в режиме SGR. Координаты начала окна отсчитываются от единицы.</summary>
	[KernMember]
	public static bool Mouse(KNativeBox self, string report, int left, int top)
	{
		if (left < 1 || top < 1 || !report.StartsWith("\x1b[<0;", StringComparison.Ordinal) || !report.EndsWith('M'))
			return false;
		string[] parts = report[5..^1].Split(';');
		return parts.Length == 2 &&
			int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int x) &&
			int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int y) &&
			Click(self, x - left, y - top);
	}

	[KernMember]
	public static void Key(KNativeBox self, string key)
	{
		var window = Get(self);
		if (window._focus < 0)
			return;
		if (key is "up" or "down" or "tab")
		{
			int count = window._rows.Count;
			do
			{
				window._focus = (window._focus + count + (key == "up" ? -1 : 1)) % count;
			} while (!window._rows[window._focus].Selectable);
		}
		else if (window._rows[window._focus].Field is string name)
		{
			string value = window._fields[name];
			if (key == "backspace" && value.Length > 0)
				window._fields[name] = value[..StringInfo.ParseCombiningCharacters(value)[^1]];
			else if (key.Length > 0 && StringInfo.ParseCombiningCharacters(key).Length == 1)
				window._fields[name] += Clean(key);
		}
	}

	private string Label(Row row) => row.Text + (row.Field == null ? "" : _fields[row.Field]);
	private int Width() => _rows.Max(row => Label(row).Length) + 2;

	[KernMember]
	public static string Render(KNativeBox self)
	{
		var window = Get(self);
		int width = window.Width();
		string border = "+" + new string('-', width) + "+";
		var output = new StringBuilder(border);
		for (int i = 0; i < window._rows.Count; i++)
		{
			bool active = i == window._focus;
			output.Append("\n|");
			if (active && window._color != 0)
				output.Append($"\x1b[3{window._color}m");
			output.Append(active ? "> " : "  ").Append(window.Label(window._rows[i]).PadRight(width - 2));
			if (active && window._color != 0)
				output.Append("\x1b[0m");
			output.Append('|');
		}
		return output.Append('\n').Append(border).ToString();
	}
}
