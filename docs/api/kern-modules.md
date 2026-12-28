# Модули и типы, написанные на Kern

[К справочнику](README.md) · [Нативный API](Kern.Runtime.md)

При `use kern.parse[parse_integer]` вызывается экспорт из исходника стандартной библиотеки. У `kern.ansi` доступны также нативные экспорты. Их сигнатуры перечислены на странице стандартной библиотеки. При конфликте имён используй выборочный импорт либо названия-синонимы. Файл с именем `csv.kern` может импортировать `kern.csv`, если сам не объявляет этот модуль.

## kern.units

Подключи `use kern.units.*`. Свойства расширения работают у `i32`, `i64`, `f32` и `f64`, в том числе у переменных и результатов выражений.

```kern
use kern.units.*

fun route() -> distance 50.km + 1.5.km

fun main {
	var minutes_on_road = 30
	var average = route() / minutes_on_road.minutes
	println(average.kmh)            // 103
	println((90.kmh * 2.hours).km)  // 180
	println(1.5.gib.mib)           // 1536
}
```

| Свойства числа | Результат и конструктор | Как получить число |
| --- | --- | --- |
| `km`, `m`, `meters`, `cm`, `mm` | `distance(f64 meters)` | Одноимённые свойства типа `f64` |
| `mps`, `kmh` | `speed(f64 mps)` | `mps` в м/с, `kmh` в км/ч |
| `kg`, `g`, `mg` | `mass(f64 kilograms)` | `kilograms`, `kg`, `g`, `mg` |
| `deg`, `rad` | `angle(f64 radians)` | `radians`, `rad`, `deg`, без ограничения одним оборотом |
| `ms`, `seconds`, `minutes`, `hours` | `duration` из `kern.time` | `total_ms` в миллисекундах |
| `bytes`, `kb`, `mb`, `gb`, `kib`, `mib`, `gib` | `data_size(i64 bytes)` | `bytes` имеет тип `i64`, остальные одноимённые свойства возвращают `f64` |
| `celsius`, `fahrenheit`, `kelvin` | `temperature(f64 kelvin)` | Абсолютная температура, перевод между тремя шкалами |
| `m2`, `cm2`, `km2`, `ha` | `area(f64 square_meters)` | Площадь в квадратных единицах или гектарах |
| `m3`, `liters`, `ml` | `volume(f64 cubic_meters)` | Объём в кубометрах, литрах или миллилитрах |
| `pa`, `kpa`, `bar`, `atm` | `pressure(f64 pascals)` | Стандартная атмосфера равна 101325 Па |
| `j`, `kj`, `wh`, `kwh` | `energy(f64 joules)` | Джоули, килоджоули, ватт-часы, киловатт-часы |
| `w`, `kw`, `mw` | `power(f64 watts)` | Ватты, киловатты, мегаватты |
| `hz`, `khz`, `mhz`, `ghz` | `frequency(f64 hertz)` | Герцы, килогерцы, мегагерцы, гигагерцы |
| `percent` | `f64` | `75.percent` равно `0.75` |
| `dp` | `logical_size(f64 dp)` | `dp`, `px(f64 density) -> f64` |
| `sp` | `text_size(f64 sp)` | `sp`, `px(f64 density, f64 font_scale = 1.0) -> f64` |

- Расстояния, скорости, массы, углы и объёмы данных одного типа можно складывать, вычитать и сравнивать. Выражение `1.km + 1.kg` не скомпилируется. Первые четыре типа также можно умножать и делить на `f64` справа.
- `distance / duration` даёт `speed`, а `speed * duration` даёт `distance`. Деление на ноль вызывает панику.
- Длина, умноженная на длину, даёт площадь. Площадь, умноженная на длину, даёт объём. `(2.m * 3.m * 4.m).liters` равно 24000. Мощность, умноженная на длительность, даёт энергию. `(2.kw * 3.hours).kwh` равно 6. Обратная операция — деление энергии на ненулевую длительность.
- В `1.kb` ровно 1000 байт, в `1.kib` — 1024. При переводе дробных значений в байты и миллисекунды дробная часть отбрасывается после пересчёта. Результат должен помещаться в `i64`.
- Плотность и масштаб шрифта задаёт приложение. Например, `14.sp.px(2.0, 1.25)` даёт 35 пикселей.

[Пример с запуском](../../examples/43_units/src/main.kern) · [Исходный код](../../src/Kern.Std/std/kern/units.kern)

## kern.parse

| Сигнатура | Результат |
| --- | --- |
| `parse_ident(str text) -> result<str, str>` | `Ok(text)`, если вся строка — идентификатор. Начало должно быть буквой или `_`, остальные символы могут быть буквами, цифрами или `_`. `Err` содержит причину и позицию для недопустимого символа после первого. |
| `parse_integer(str text) -> result<i64, str>` | Знаковое целое `i64`. Неверный ввод или переполнение дают `Err`. |
| `parse_number(str text) -> result<f64, str>` | Конечное число `f64` в инвариантном формате. Неверный ввод даёт `Err`. |
| `parse_quoted(str text) -> result<str, str>` | Строка без внешних двойных кавычек, с декодированием `\\n`, `\\t`, `\\r`, `\\\\`, экранированной кавычки и `\\uNNNN`. Ошибка внешних кавычек или escape-последовательности возвращается как `Err`. |
| `parse_error(str text, i32 offset) -> str` | Диагностика со строкой, колонкой, исходной строкой и указателем позиции. Смещение ограничивается длиной текста. |
| `is_ident(str text) -> bool` | Признак успешного разбора идентификатора. |

### Грамматики PEG

`parse.peg(str grammar) -> result<parser<str>, str>` компилирует PEG с первым правилом в качестве точки входа. `p.run(text, pos)` возвращает совпавший текст и следующую позицию, `parse_text(p, text)` требует полный разбор. Ошибки грамматики и разбора возвращаются через `Err`.

```kern
use kern.parse[peg, parse_text]

fun main {
	match peg("pair <- number ',' number; number <- '-'? [0-9]+") {
		Ok(p) => println(parse_text(p, "12,-5")) // Ok(value="12,-5")
		Err(message) => println(message) // Сообщение об ошибке грамматики, если она некорректна
	}
}
```

Правила разделяются переводом строки или `;`. Поддерживаются строки в одинарных и двойных кавычках, классы `[a-z]`, точка, последовательность, группировка, упорядоченный выбор `/` и суффиксы `?`, `*`, `+`. Проверки `&` и `!` не потребляют символов. Комментарий `#` продолжается до конца строки. Пробелы во входном тексте нужно описывать явно. Левая рекурсия и повторения без продвижения дают ошибку при разборе. Ограничения на запуск — 128 вложенных вызовов правил, 250 000 записей кэша и 4 млн шагов.

### Комбинаторы

`parser<T>` хранит функцию `reader` типа `fun(str, i32) -> result<parse_ok<T>, str>`. Вызов `p.run(text, pos)` читает с позиции `pos` и возвращает `Ok(parse_ok<T>(value, pos))` с разобранным значением и следующей позицией либо `Err(message)`. Позиция вне диапазона от 0 до длины текста возвращает `Err`. Смещения в строке считаются в кодовых единицах UTF-16 с нуля.

| Сигнатура | Что делает |
| --- | --- |
| `literal(str expected) -> parser<str>` | Сопоставляет точный текст. |
| `char(char expected) -> parser<char>` | Читает заданный символ. |
| `digit() -> parser<char>` | Читает одну цифру от 0 до 9. |
| `letter() -> parser<char>` | Читает букву по правилу `is_letter()`. |
| `then<A, B>(parser<A> first, parser<B> second) -> parser<(A, B)>` | Последовательно применяет два парсера. |
| `or<T>(parser<T> left, parser<T> right) -> parser<T>` | При ошибке слева запускает правый парсер с исходной позиции. |
| `map<T, U>(parser<T> p, fun(T) -> U transform) -> parser<U>` | Преобразует успешный результат. |
| `many<T>(parser<T> item) -> parser<list<T>>` | Читает до первого несовпадения. Пустой список допустим. |
| `sep_by<T, S>(parser<T> item, parser<S> separator) -> parser<list<T>>` | Читает элементы с разделителем. После разделителя обязателен элемент. |
| `optional<T>(parser<T> item) -> parser<T?>` | При несовпадении возвращает `nil` без продвижения. |
| `parse_text<T>(parser<T> p, str text) -> result<T, str>` | Требует полного разбора от начала до конца строки. |
| `fail(str text, i32 pos, str what) -> str` | Формирует сообщение с ожидаемым значением, позицией и указателем ошибки. |

`many` и `sep_by` отклоняют повторение без продвижения. [Разбор строки с числами и аппроксимация прямой](../../examples/41_parsers_and_fit/src/main.kern)

## kern.csv

| Сигнатура | Результат |
| --- | --- |
| `parse_rows(str text) -> list<list<str>>` | Строки и ячейки CSV. Поддерживает запятые внутри кавычек и удвоенные кавычки. Разбор допускает конец ввода внутри кавычек. |
| `parse(str text) -> result<list<list<str>>, str>`, `csv_parse(str text) -> result<list<list<str>>, str>` | Версия на Kern оборачивает `parse_rows(text)` в `Ok`. |
| `parse_dicts(str text) -> result<list<dict<str, str>>, str>`, `csv_parse_dicts(str text) -> result<list<dict<str, str>>, str>` | Использует первую строку как заголовок. В словарь строки попадают пары до конца заголовка или строки, в зависимости от того, что короче. |
| `to_str(list<list<str>> rows) -> str`, `csv_to_str(list<list<str>> rows) -> str` | Сериализует строки. Экранирует ячейки с запятой, кавычкой или переводом строки, удваивая внутренние кавычки. |

## kern.ansi

| Сигнатура | Результат |
| --- | --- |
| `escape(str code) -> str` | Строит последовательность SGR для текстового кода `code`. |
| `wrap(str code, str text) -> str` | Применяет SGR к `text` и добавляет сброс стиля. |
| `red(str text) -> str`, `green(str text) -> str`, `yellow(str text) -> str`, `blue(str text) -> str`, `magenta(str text) -> str`, `cyan(str text) -> str`, `white(str text) -> str` | Окрашивают текст стандартным цветом. |
| `bold(str text) -> str`, `dim(str text) -> str`, `italic(str text) -> str`, `underline(str text) -> str` | Применяют указанный стиль и добавляют сброс. |
| `reset() -> str` | Возвращает код сброса SGR. |
| `color256(i32 code, str text) -> str` | Задаёт цвет по индексу в палитре из 256 цветов. |
| `rgb(i32 red, i32 green, i32 blue, str text) -> str` | Задаёт цвет по трём компонентам RGB. Версия на Kern вставляет компоненты в SGR напрямую. |
| `strip(str text) -> str` | Удаляет последовательности от ESC до `m`. |
| `supports() -> bool` | Версия на Kern возвращает `true`. У нативной версии свои правила определения поддержки. |

## kern.build

Эти типы доступны в `build.kern`. [Руководство по сборке](../BUILDER.md) описывает запуск, выбор профиля и поиск пакетов.

| Тип и конструктор | Поля |
| --- | --- |
| `workspace()` | `str name = ""`, `str version = "0.0.0"`, `str root = ""`, `compiler_settings compiler`, пустые списки `list<str> includes`, `list<str> lib_paths`, `list<profile> profiles`, `list<target> targets`, `list<build_task> tasks`. CLI устанавливает `root` при создании рабочего пространства. |
| `target(str name)` | `str name`, `str kind = "app"`, `list<str> src = ["src"]`, `str entry = "main"`, `compiler_settings compiler`. Пустые списки `list<str> deps`, `list<str> kbc_paths`, `list<str> libs`, `list<str> lib_paths`, `list<str> args`, `list<package> packages`, `list<build_task> tasks`. `dict<str, str> env` по умолчанию пуст. |
| `profile(str name)` | `str name`, `i32 optimize = 1`, `bool warnings_as_errors = false`, пустой `dict<str, str> env`. |
| `compiler_settings()` | `i32 optimize = 1`, `bool warnings_as_errors = false`, `bool macros = true`, `bool debug_info = true`. |
| `build_task(str name, list<str> after, fun() -> void action)` | `name`, `after` с именами задач-предшественников и `action` с телом задачи. |
| `package(str name, str url, str sha256)` | `name`, `url` архива и `sha256` ожидаемого содержимого. |

| Член | Действие или результат |
| --- | --- |
| `workspace.include(str path) -> void` | Регистрирует подключаемый проект. |
| `workspace.lib_path(str path) -> void` | Добавляет путь поиска библиотек. |
| `workspace.profile(str name, fun(profile) -> void configure) -> void` | Создаёт профиль, вызывает настройку и регистрирует профиль. |
| `workspace.target(str name, fun(target) -> void configure) -> target` | Создаёт, настраивает, регистрирует и возвращает цель. |
| `workspace.task(str name, list<str> after, fun() -> void action) -> void` | Регистрирует задачу с зависимостями. |
| `workspace.task(str name, fun() -> void action) -> void` | Регистрирует задачу без зависимостей. |
| `workspace.env(str name) -> str?` | Читает переменную окружения сборки; отсутствующая переменная даёт `nil`. |
| `target.kbc(str path) -> void` | Добавляет зависимость от байткода. |
| `target.pkg(str name, str url, str sha256) -> void` | Добавляет пакет с адресом и контрольной суммой. |
| `target.lib(str module) -> void` | Добавляет библиотеку по имени модуля. |
| `target.lib_path(str path) -> void` | Добавляет путь поиска библиотек для цели. |
| `target.task(str name, fun() -> void action) -> void` | Регистрирует задачу для цели. |

Исходники: [parse.kern](../../src/Kern.Std/std/kern/parse.kern), [csv.kern](../../src/Kern.Std/std/kern/csv.kern), [ansi.kern](../../src/Kern.Std/std/kern/ansi.kern), [BuildPrelude.cs](../../src/Kern.Runtime/Build/BuildPrelude.cs).
