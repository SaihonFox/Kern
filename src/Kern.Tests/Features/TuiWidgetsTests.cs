using Kern.Lib.Tui;
using Kern.Tests.Features.Support;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class TuiWidgetsTests
{
	[Fact]
	public void Focus_skips_panels_and_tables_and_edits_the_active_field()
	{
		const string source = """
			use kern.tui.widgets[tui_window]
			fun run() -> str {
				var w = tui_window("Kern")
				w.panel("A", 1)
				w.choices(["X", "Y"])
				w.table(2, ["a", "1", "ab", "2"])
				w.field("N", "J")
				w.key("up")
				w.key("o")
				w.key("x")
				w.key("backspace")
				w.click(1, 4)
				w.theme(2)
				w.selected().to_str() + "/" + w.value("N") + "/" + w.render()
			}
			""";
		var result = StdPipeline.RunWithLibraries(source, "run", [typeof(Window).Assembly]);
		Assert.Equal(KValue.Str("1/Jo/+---------+\n|  Kern   |\n|   [A]   |\n|   X     |\n|\x1b[32m>  Y     \x1b[0m|\n|   a  | 1|\n|   ab | 2|\n|   N: Jo |\n+---------+"), result);
	}

	[Fact]
	public void Sgr_mouse_coordinates_are_relative_to_the_window()
	{
		var box = new KNativeBox(Window.Create("test"));
		Window.Field(box, "a", "");
		Window.Field(box, "b", "");
		Assert.False(Window.Mouse(box, "\x1b[<0;6;13m", 5, 10));
		Assert.False(Window.Mouse(box, "\x1b[<0;6;10M", 5, 10));
		Assert.True(Window.Mouse(box, "\x1b[<0;6;13M", 5, 10));
		Window.Key(box, "я");
		Assert.Equal("я", Window.Value(box, "b"));
	}
}
