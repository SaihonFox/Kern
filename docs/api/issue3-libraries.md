# Стандартные модули для приложений

Шесть модулей написаны на Kern. Компилятор подключает исходники из Kern.Std при импорте через `use kern.имя[...]` или `use kern.имя.*`. Модуль `kern.cli` уже входит в нативную стандартную библиотеку.

Расширения для приложений описаны отдельно в разделах [CLI](cli-extensions.md), [реактивные потоки](reactive-extensions.md), [терминальные окна](tui-widgets.md) и [типизированные графы](visual-graph.md). Для последних двух нужны внешние сборки.

## Терминал и командная строка

```kern
use kern.tui[menu, progress_bar]

fun main {
	var choices = menu(["Открыть", "Выйти"])
	choices.move(-1)
	println(choices.render())
	println(progress_bar(75, 4))   // [###-]
	println(choices.choose())
}
```

`move(delta)` циклически сдвигает выбор. `render()` возвращает строки меню с маркером. `choose()` читает команды построчно, поэтому после каждой клавиши нужно нажать Enter. Команды `j` и `k` перемещают курсор, пустая строка возвращает индекс с нуля. Команда `q`, конец ввода и пустое меню возвращают −1.

Для параметров запуска используйте `cli.args()` и `cli.parser`. Парсер принимает короткие и длинные опции, `--name=value`, позиционные аргументы и разделитель `--`.

```kern
fun main {
	var p = cli.parser("hello", "Приветствие")
	p.option("name", "n", "мир", "Имя")
	match p.parse(cli.args()) {
		Ok(args) => {
			if args.help_requested { println(p.usage()) }
			else { println("Привет, " + args.option("name")) }
		}
		Err(message) => println(message)
	}
}
```

## Блоки и генерация исходного кода

```kern
use kern.visual[block_graph]

fun main {
	var graph = block_graph()
	var a = graph.number(6)
	var b = graph.number(7)
	var product = graph.binary("*", a, b)
	println(graph.svg())
	println(graph.generate(product))
}
```

`block_graph` строит ориентированный граф вычислений. Блоки с числами `i32` и операциями `+`, `-`, `*` получают номера по порядку добавления. Входом может быть только ранее добавленный блок. Некорректный оператор или номер вызывает панику. `svg()` возвращает схему графа, `generate(output)` возвращает текст программы Kern до выбранного узла включительно. Сгенерированная программа печатает 42. Редактирование графа выполняется программно.

## Локализация

```kern
use kern.i18n[catalog]

fun main {
	var messages = catalog("en")
	messages.put("en", "name", "Name")
	messages.put("ru", "item.one", "{count} штука")
	messages.put("ru", "item.few", "{count} штуки")
	messages.put("ru", "item.many", "{count} штук")
	println(messages.translate("de", "name"))       // Name
	println(messages.plural("ru-RU", "item", 22))   // 22 штуки
}
```

Сначала проверяется точная локаль без учёта регистра, затем язык до дефиса и резервная локаль. Если перевод не найден, возвращается ключ. Для целых чисел русского языка поддерживаются формы `one`, `few`, `many`. Остальные локали используют английские правила `one` и `other`.

Для смены языка вызовите `messages.select_locale("ru-RU")`. Методы `text(key)` и `quantity(key, count)` используют выбранный язык. Пустая строка возвращает резервную локаль. `number(2.5)` выдаёт `2,50`, а `currency(2.5, "₽")` выдаёт `2,50 ₽`. Символ задаёт вызывающий код. Для ru, de и fr используется запятая и символ после суммы, для остальных — точка и символ перед суммой. Всегда два знака, без группировки разрядов.

`date(datetime)` формирует дату в порядке день, месяц, год для ru и de через точку, для fr и en-GB через косую черту. Для остальных en сначала идёт месяц. Прочие языки используют `yyyy-MM-dd`. Профили не зависят от локали ОС.

## Реактивные потоки и наблюдаемые данные

```kern
use kern.reactive[event_stream]
use kern.observable[observable_property, observable_list]

fun main {
	var source = event_stream<i32>()
	var selected = source.filter(fun(i32 x) -> bool x > 0)
	var mapped = selected.map<i32>(fun(i32 x) -> i32 x * 2)
	var log_item = fun(i32 x) { println(x) }
	mapped.subscribe(log_item)
	source.emit(21)   // 42
	mapped.unsubscribe(log_item)

	var prop = observable_property<i32>(1)
	prop.changed += log_item
	prop.update(7)    // 7
	prop.changed -= log_item
	println(prop.value)
	var items = observable_list<i32>([1, 2])
	println(items.len)   // 2
}
```

Уведомления синхронные. Для отписки передайте тот же обработчик. Вызов `dispose()` у результата `map` или `filter` отключает его от исходного потока. `update` уведомляет после каждой записи, включая повторную запись того же значения. `observable_list` создаёт существующий `observable<T>` из начальных элементов. Его метод `on_change` передаёт обработчику вид операции и элемент при добавлении или удалении, а при очистке передаёт `"clear"` и `none`.

## Векторный поиск

```kern
use kern.vector[vector_index, embed_text]

fun main {
	var idx = vector_index(64)
	idx.put("a", embed_text("apple", 64))
	idx.put("b", embed_text("berry", 64))
	println(idx.search(embed_text("BERRY", 64), 1)[0].id)   // b
}
```

`embed_text` переводит текст в нижний регистр, разбивает по пробелам, табуляции и переводам строк, затем хеширует слова в счётчики. Это лексическое представление допускает коллизии. Для семантического поиска можно передавать `list<f64>` из внешней модели.

`put(id, values)` сохраняет нормализованный вектор в памяти и заменяет запись с тем же идентификатором. `search(query, limit)` делает полный перебор и возвращает до `limit` записей `vector_hit` с полями `id` и `score` по убыванию косинусного сходства. При равенстве сохраняется порядок добавления. При неположительном лимите результат пуст. Нулевая длина вектора, несовпадение размерностей или нулевая норма вызывают панику при индексации и поиске. Пустой текст даёт вектор с нулевой нормой.
