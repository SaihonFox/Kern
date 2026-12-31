using System.Text;

namespace Kern.Cli.Commands;

/// <summary>Один каталог команд для общего списка, краткой и подробной справки.</summary>
internal static class HelpText
{
	private sealed record Entry(string Name, string Summary, string Arguments, string Details, params string[] Examples);
	private sealed record Group(string Title, Entry[] Entries);

	private static readonly Group[] Groups =
	[
		new("Запуск и проверка", [
			new("new", "Создать проект", "<app|lib|service> <папка>", """
				Шаблоны
				  app       Приложение с src/main.kern (также exe, console)
				  lib       Библиотека с src/lib.kern (также library, classlib)
				  service   HTTP-сервис с kern.backend и kern.di

				В шаблоне есть build.kern. Папка должна быть пустой или новой.
				""", "new app hello"),
			new("run", "Запуск .kern или .kbc", "[параметры] <файл.kern|папка|файл.kbc> [аргументы…]", """
				Запускает fun main из файла .kern, готового .kbc или папки проекта.
				Готовый .kbc выполняется без компиляции в каталоге файла.
				Параметры компиляции применяются только к исходникам.
				Аргументы получает main(list<str> args). Для флагов программы используйте --.

				Параметры запуска
				  --watch              Перезапускать при изменении исходников или .kbc
				  --profile            Показать время функций и горячие строки
				  --deny <список>      Запретить возможности, например net,fs.write

				Отладка
				  --debug              Запустить сервер и напечатать PID
				  --debug-wait         Дождаться отладчика перед запуском
				  --debug-port <порт>  Задать порт сервера

				Режим --watch несовместим с отладкой. Если main возвращает i32,
				значение становится кодом выхода процесса.
				""", "run hello", "run app.kbc -- --verbose", "run --watch main.kern", "run --debug-wait ."),
			new("lint", "Анализ кода", "[параметры] <путь>", """
				Проверяет файл или проект без запуска и сообщает о подозрительных конструкциях.
				Флаг --deny-warnings делает предупреждения ошибкой проверки.
				""", "lint .", "lint --deny-warnings main.kern"),
			new("check", "Проверить код", "[параметры] <путь>", """
				Проверяет файл .kern или все цели проекта без записи байткода.
				Ошибки и предупреждения содержат путь, строку и столбец.
				""", "check --deny-warnings ."),
			new("test", "Выполнить тесты", "[параметры] <путь>", """
				Выполняет тесты файла .kern или всех целей проекта. Для каждого запуска
				создаёт новую VM и при необходимости экземпляр типа.

				Атрибуты
				  #[test]             Пометить функцию или метод как тест
				  #[test(i32, str)]   Передать типы владельца, затем метода
				  #[test_case(1, 2)]  Передать значения параметров

				Атрибуты с типами и значениями можно повторять. После паники остальные
				тесты продолжаются. Если тестов нет, команда возвращает 0.
				""", "test ."),
			new("repl", "Открыть консоль", "", """
				Принимает многострочные объявления, выражения и макросы.
				Объявления и присваивания воспроизводятся перед следующим вводом.

				Команды консоли
				  :help     Открыть список команд
				  :cancel   Отменить незавершённый ввод
				  :quit     Выйти
				"""),
		]),
		new("Сборка и публикация", [
			new("build", "Собрать .kbc или EXE", "[параметры] <путь>", """
				Без build.kern компилирует один файл или исходники из src/ либо корня
				проекта. При наличии build.kern выполняет сценарий и собирает его цели.
				Запускайте только доверенные сценарии — они могут выполнять произвольный код.

				Параметры сборки
				  -o <путь>        Файл .kbc для одной цели или каталог для --native или --tiny
				  --native         Встроить байткод и VM в исполняемый файл
				  --tiny           Только Tiny VM, без перехода на полный хост
				  --full           Только полная VM, в том числе для отладки
				  --target <rid>   Выбрать платформу для --native, например linux-x64

				Результат по умолчанию
				  Файл             Рядом с исходником, с расширением .kbc
				  Проект           out/<цель>.kbc
				  Автономный EXE   dist/native/<имя>[.exe]

				На Windows x64 --native использует Tiny VM. Нужны MSVC и Windows SDK.
				Дополнительные функции std компонуются через .NET SDK 11 и NativeAOT.
				При ошибке сборка останавливается. Для запуска .NET не требуется.
				Параметры --tiny и --full у build также включают выпуск EXE.
				Режим сборки можно посмотреть с --verbose.
				Для kern.image в режиме NativeAOT переносите библиотеку libSkiaSharp
				вместе с исполняемым файлом.
				""", "build main.kern -o app.kbc", "build --native --verbose .", "build --tiny ."),
			new("wasm", "Собрать WebAssembly", "[--target wasi|browser] [-o <путь>] <исходник>", """
				Принимает файл .kern или папку приложения. Для публикации нужен .NET SDK,
				при первом восстановлении пакетов нужен доступ к NuGet.

				Цели
				  wasi      Компонент WASI Preview 2, по умолчанию dist/wasm/<имя>.wasm
				  browser   Каталог сайта с index.html, по умолчанию dist/wasm/<имя>

				Для browser укажите отдельный каталог после -o и раздавайте его по HTTP.
				""", "wasm . -o app.wasm", "wasm --target browser . -o site"),
			new("dll", "Создать библиотеку", "<папка> [-o <файл.kbc>] [-O0..-O2] [-p <профиль>]", """
				Собирает единственную lib-цель build.kern или проект без main.
				Байткод с интерфейсными исходниками сохраняется в out/<имя>.kbc.
				Для подключения используйте t.kbc("../mathx/out/mathx.kbc").
				""", "dll mathx"),
			new("exe", "EXE из проекта или .kbc", "[--tiny | --full] [--native] <папка | файл.kbc> [-O0..-O2] [-p <профиль>]", """
				Создаёт dist/<имя>[.exe] со встроенным байткодом.
				На Windows x64 используется Tiny VM без автоматической смены хоста.
				Нужны MSVC, Windows SDK и для части стандартной библиотеки .NET SDK 11.
				--tiny требует Tiny VM. --full выбирает полный хост с отладчиком.
				--native требует автономный EXE. Локальная сборка с --full
				без --native может требовать .NET 11.
				Для проверки режима укажите --verbose.
				Для проекта dist находится в его корне, для .kbc — рядом с файлом.
				Нужна точка входа main. Готовый .kbc не перекомпилируется.
				Если создан каталог dist/libs/, переносите его вместе с программой.
				Для поиска внешних библиотек можно задать KERN_LIBS.
				""", "exe .", "exe app.kbc"),
			new("expand", "Раскрыть макросы", "<файл.kern|папка|файл.kbc>", """
				Печатает исходники после раскрытия макросов без запуска main.
				Для проекта могут выполняться build.kern и макросы.
				Для .kbc выводит инструкции VM, как kernc dis.
				Чтобы сохранить результат, перенаправьте стандартный вывод в файл.
				""", "expand .", "expand main.kern > expanded.kern", "expand app.kbc"),
			new("dist", "Подготовить поставку", "<папка> [--tiny | --full] [--native [--target <rid>]] [-O0..-O2] [-p <профиль>]", """
				В dist/<имя>/ помещается приложение. Выбор VM такой же, как у exe.
				С --full без --native хост, program.kbc и библиотеки лежат отдельно.
				С --native создаётся один автономный исполняемый файл. Параметр --target
				задаёт платформу публикации.
				""", "dist .", "dist . --native"),
		]),
		new("Проект и исходники", [
			new("tasks", "Список целей и задач", "[папка]", """
				Показывает цели проекта, зависимости, задачи и порядок after.
				Подпроекты w.include выводятся отдельно. По умолчанию берётся текущая папка.
				""", "tasks ."),
			new("do", "Выполнить задачу", "<задача> [папка] [-p <профиль>]", """
				Допустимы имя задачи w.task, <цель>:<задача> из t.task и встроенные задачи.
				Зависимости after выполняются перед задачей по одному разу. Цикл — ошибка.

				Встроенные задачи
				  :compile, :clean    Собрать или очистить проект
				  <цель>:<действие>   compile, run, exe, dist, dll, check, dis, test
				""", "do :compile", "do app:test ."),
			new("clean", "Удалить out/ и dist/", "<папка>", """
				Удаляет каталоги результатов сборки вместе с их содержимым.
				Отсутствующие каталоги пропускаются.
				""", "clean ."),
			new("fmt", "Форматировать код", "[путь…] [--check] [--stdout]", """
				Пересчитывает отступы и приводит окончания строк к CRLF. Сохраняет
				комментарии, литералы и аргументы макросов. По умолчанию обходит текущую
				папку. При ошибке синтаксиса исходник остаётся без изменений.

				Параметры
				  --check    Проверить без записи. Код 1 означает, что нужны изменения
				  --stdout   Напечатать результат для одного файла без записи
				""", "fmt --check .", "fmt --stdout main.kern"),
			new("doc", "Собрать документацию", "<путь> [-o <папка>]", """
				Создаёт Markdown из комментариев ///. По умолчанию пишет в doc/.
				Блоки кода Kern компилируются. При наличии fun main пример запускается,
				а строки // expect: задают ожидаемый вывод.
				""", "doc . -o docs/api"),
			new("help", "Открыть справку", "[команда]", """
				Показывает обзор команд или подробности выбранной команды.
				""", "help build", "run --help"),
		]),
		new("Отладка и инструменты", [
			new("debug", "Запустить отладчик", "<путь> [аргументы…]", """
				Останавливается при входе в main. При подключении по PID программа
				должна быть запущена через kernc run --debug или --debug-wait.

				Режимы
				  --attach <pid>      Подключиться к процессу
				  --dap <порт>        Запустить сервер DAP
				  --dap-stdio         Обмен DAP по stdin/stdout, в том числе с --attach

				Команды отладчика
				  continue, step, next, finish    Управление выполнением
				  break, delete, info             Точки останова
				  locals, stack, print(expr)      Значения и стек вызовов
				  detach, terminate, quit         Отключение, завершение или выход

				Код 130 означает прерывание отладки.
				""", "debug main.kern", "debug --attach 1234"),
			new("dis", "Показать байткод", "<файл.kbc>", """
				Печатает пулы строк, констант и типов, определения функций,
				инструкции и привязки к строкам исходника.
				""", "dis app.kbc"),
			new("explain-type", "Объяснить тип", "<файл.kern> \"<выражение>\"", """
				Анализирует выражение в модуле файла. Показывает выведенный тип,
				выбранную перегрузку и фактические аргументы обобщённых типов.
				""", "explain-type main.kern \"1 + 2\""),
			new("lsp", "Языковой сервер", "[--execute-project-code]", """
				Запускает языковой сервер по stdin/stdout для редактора.
				Флаг --execute-project-code разрешает выполнять build.kern и макросы
				при анализе. Используйте его только для доверенного проекта.
				"""),
			new("version", "Версия компилятора", "", """
				Печатает версию kernc. Короткие формы — -v и --version.
				"""),
		]),
	];

	private static readonly Dictionary<string, Entry> Commands =
		Groups.SelectMany(group => group.Entries).ToDictionary(entry => entry.Name, StringComparer.Ordinal);

	public static bool Contains(string command) => Commands.ContainsKey(command);

	public static void Overview(TextWriter output)
	{
		int width = 80;
		if (ReferenceEquals(output, Console.Out) && !Console.IsOutputRedirected)
		{
			try { width = Console.WindowWidth; }
			catch (IOException) { }
		}
		output.WriteLine(General(width));
	}

	internal static string General(int width)
	{
		var text = new StringBuilder();
		text.AppendLine($"Kern {KernCli.Version}  ·  Компилятор и виртуальная машина");
		text.AppendLine("kernc <команда> [параметры] [аргументы]");
		for (int index = 0; index < Groups.Length; index += 2)
		{
			string[] left = Lines(Groups[index]);
			string[] right = Lines(Groups[index + 1]);
			text.AppendLine();
			int offset = Math.Max(36, left.Max(line => line.Length) + 5);
			if (offset + right.Max(line => line.Length) <= width)
			{
				for (int i = 0; i < Math.Max(left.Length, right.Length); i++)
				{
					string first = i < left.Length ? left[i] : "";
					text.AppendLine(i < right.Length ? first.PadRight(offset) + right[i] : first);
				}
			}
			else
			{
				foreach (string line in left)
					text.AppendLine(line);
				text.AppendLine();
				foreach (string line in right)
					text.AppendLine(line);
			}
		}

		text.AppendLine();
		text.AppendLine("Быстрый старт");
		text.AppendLine(width >= 66
			? "  kernc new app hello   →   kernc run hello   →   kernc test hello"
			: "  kernc new app hello\n  kernc run hello\n  kernc test hello".ReplaceLineEndings());
		text.AppendLine();
		text.AppendLine("Байткод и раскрытие макросов");
		text.AppendLine("  kernc build main.kern -o app.kbc");
		text.AppendLine("  kernc run app.kbc");
		text.AppendLine("  kernc exe app.kbc");
		text.AppendLine("  kernc expand main.kern");
		text.AppendLine();
		return text.Append(width >= 61
			? "Подробнее о команде   kernc help run   или   kernc run --help"
			: "Подробнее   kernc help run").ToString();
	}

	private static string[] Lines(Group group)
	{
		int padding = group.Entries.Max(entry => entry.Name.Length) + 3;
		return [group.Title, .. group.Entries.Select(e => $"  {e.Name.PadRight(padding)}{e.Summary}")];
	}

	public static bool TryGet(string command, out string? text)
	{
		text = null;
		if (!Commands.TryGetValue(command, out var entry))
			return false;

		var result = new StringBuilder();
		result.AppendLine($"{entry.Name}  ·  {entry.Summary}");
		result.AppendLine($"  kernc {command} {entry.Arguments}".TrimEnd()).AppendLine();
		result.AppendLine(entry.Details);

		if (command is "run" or "check" or "lint" or "build" or "test" or "wasm")
		{
			result.AppendLine();
			result.AppendLine("Параметры компиляции");
			result.AppendLine("  -O0, -O1, -O2     Уровень оптимизации (по умолчанию -O1)");
			result.AppendLine("  -p <профиль>      Профиль из build.kern");
			result.AppendLine("  --deny-warnings   Считать предупреждения ошибками");
			result.AppendLine("  --verbose         Показать пропущенные сигнатуры use dotnet");
			result.AppendLine("  --time            Напечатать время выполнения команды");
		}

		if (entry.Examples.Length > 0)
		{
			result.AppendLine().AppendLine(entry.Examples.Length == 1 ? "Пример" : "Примеры");
			foreach (string example in entry.Examples)
				result.AppendLine($"  kernc {example}");
		}

		text = result.ToString().TrimEnd();
		return true;
	}
}
