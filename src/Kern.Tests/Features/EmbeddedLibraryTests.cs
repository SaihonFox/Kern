using Kern.Cli;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class EmbeddedLibraryTests
{
	[Fact]
	public void Libraries_compose_and_generated_program_runs()
	{
		const string source = """
			use kern.tui[menu, progress_bar]
			use kern.i18n[catalog]
			use kern.reactive[event_stream]
			use kern.observable[observable_property, observable_list]
			use kern.visual[block_graph]
			use kern.vector[vector_index, embed_text]

			fun main {
				var choices = menu(["a", "b"])
				choices.move(-1)
				println(choices.render())
				println(progress_bar(75, 4))
				var messages = catalog("en")
				messages.put("ru", "item.few", "{count} штуки")
				messages.put("en", "name", "Name")
				println(messages.plural("ru-RU", "item", 22))
				println(messages.translate("de", "name"))
				var source = event_stream<i32>()
				var selected = source.filter(fun(i32 x) -> bool x > 0)
				var mapped = selected.map<i32>(fun(i32 x) -> i32 x * 2)
				var log_item = fun(i32 x) { println(x) }
				mapped.subscribe(log_item)
				source.emit(-1)
				source.emit(21)
				mapped.unsubscribe(log_item)
				source.emit(11)
				var prop = observable_property<i32>(1)
				prop.changed += log_item
				println(prop.value)
				prop.update(7)
				var items = observable_list<i32>([1, 2])
				println(items.len)
				var idx = vector_index(64)
				idx.put("a", embed_text("apple", 64))
				idx.put("b", embed_text("berry", 64))
				println(idx.search(embed_text("BERRY", 64), 1)[0].id)
				idx.put("b", embed_text("apple", 64))
				println(idx.search(embed_text("apple", 64), 2)[0].id)
				var graph = block_graph()
				var a = graph.number(6)
				var b = graph.number(7)
				var product = graph.binary("*", a, b)
				println(graph.svg().contains("<path"))
				println(graph.generate(product))
			}
			""";
		string text = Run(source);
		int start = text.IndexOf("fun main", StringComparison.Ordinal);
		Assert.True(start > 0, text);
		Assert.Equal("  a\n> b\n[###-]\n22 штуки\nName\n42\n1\n7\n2\nb\na\ntrue\n", text[..start]);
		Assert.Equal("42\n", Run(text[start..]));
	}

	[Fact]
	public void Locale_switch_changes_translation_and_formatting()
	{
		const string source = """
			use kern.i18n[catalog]
			use kern.time[datetime]
			fun main {
				var c = catalog("en")
				c.put("en", "title", "Items")
				c.put("ru", "item.few", "{count} штуки")
				var day = datetime.of(2026, 12, 30)
				println(c.date(day))
				println(c.currency(2.5, "$"))
				c.select_locale("ru-RU")
				println(c.text("title"))
				println(c.quantity("item", 22))
				println(c.currency(2.5, "₽"))
				println(c.date(day))
				c.select_locale("en-GB")
				println(c.date(day))
			}
			""";
		Assert.Equal("12/30/2026\n$2.50\nItems\n22 штуки\n2,50 ₽\n30.12.2026\n30/12/2026\n", Run(source));
	}

	private static string Run(string source)
	{
		string directory = Directory.CreateTempSubdirectory("kern-libraries-").FullName;
		TextWriter previous = Console.Out;
		try
		{
			string path = Path.Combine(directory, "app.kern");
			File.WriteAllText(path, source);
			using var output = new StringWriter();
			using var error = new StringWriter();
			Console.SetOut(output);
			int code = KernCli.Run(["run", path], output, error);
			Assert.True(code == 0, error.ToString());
			return output.ToString().Replace("\r\n", "\n");
		}
		finally
		{
			Console.SetOut(previous);
			Directory.Delete(directory, recursive: true);
		}
	}
}
