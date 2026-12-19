# Работа с данными, изображениями и задачами

[Полные сигнатуры](Kern.Runtime.md) · [Пример с семью модулями](../../examples/44_std/src/main.kern) · [Матрицы и рефлексия](../../examples/45_analysis/src/main.kern)

## Вычисление вызовов при компиляции

```kern
fun factorial(i32 n) -> i32 {
	if n <= 1 { ret 1 }
	n * factorial(n - 1)
}

fun main() -> i32 factorial(5)
```

При `-O1` (обычная сборка) и `-O2` в теле `main` остаётся возврат числа 120. Для проверки соберите файл командой `kernc build -O1 main.kern` и посмотрите `kernc dis main.kbc`. Объявление функции и вызов пишутся как обычно. Никаких атрибутов не требуется.

Компилятор разбирает прямые вызовы функций верхнего уровня с константными аргументами. Он умеет работать с примитивами, локальными переменными, условиями, циклами и рекурсией. При встрече с неизвестной операцией, нативным вызовом, обращением к внешнему состоянию, небезопасным вычислением или превышением лимита оставляет вызов виртуальной машине. Для отдельного вызова отведено до 10 000 инструкций и 64 уровней вложенности. Это оптимизация, результат не считается литералом в синтаксисе атрибутов.

Уровень `-O0` сохраняет вызовы. Он используется по умолчанию для отладки и `run --profile`. Явный флаг уровня оптимизации имеет приоритет.

## Валидация и кеш

```kern
use kern.validation.*
use kern.units.*
use kern.cache.*

unit account(#[email] str email, #[range(18, 120)] i32 age)

fun main {
	var users = cache<i32, account>(capacity: 20, ttl: 5.minutes)
	var person = account("bad", 10)
	var report = validate(person)
	if report.is_valid {
		users.set(1, person)
	}
	loop var error in report.errors {
		println(f"${error.field} — ${error.message}")
	}
}
```

Вызов `validate` нужен явно. Ошибки содержат `field`, `rule` и `message`. Правила можно ставить на поля, включая объявленные в основном конструкторе, и свойства экземпляров `type` и `unit`.

| Проверка | Условие |
| --- | --- |
| `#[required]` | Значение задано. Строка содержит хотя бы один непробельный символ |
| `#[not_empty]` | Строка или коллекция не пуста |
| `#[length(min, max)]`, `#[range(min, max)]` | Длина или число в заданных границах включительно |
| `#[positive]`, `#[negative]` | Строго положительное или отрицательное число |
| `#[email]`, `#[url]` | Адрес почты или абсолютный HTTP(S) URL |
| `#[one_of("a", "b")]` | Одно из перечисленных значений |
| `#[pattern("...")]` | Совпадение с регулярным выражением, до 200 мс |

Пустая ссылка пропускается всеми правилами, кроме `required`, `not_empty` и `one_of`.

У `cache<K,V>` обязательна ёмкость в записях. Необязательный `ttl` отсчитывается от записи, чтение не продлевает срок. По умолчанию вытесняется давно не использованная запись (`"lru"`). Политика `"lfu"` вытесняет наименее востребованную. `get` возвращает значение или `nil`, `get_or` возвращает запасное значение без записи. `get_or_add` и `get_or_add_async` вычисляют отсутствующее значение и сохраняют его. Конкурентные обращения могут вызвать фабрику несколько раз. Счётчики доступны через `hits`, `misses`, `evictions`, `expired`. Для простой мемоизации функции есть `#[memo]`.

## Цвет и изображения

```kern
use kern.color.*
use kern.image.*

fun main {
	var white = color.hex("#fff")
	var blue = color.rgb(20, 70, 180)
	var logo = image.create(128, 64, white).rect(8, 8, 48, 48, blue)
	println(logo.pixel(10, 10).hex)
	println(white.contrast(blue))
}
```

- `color.hex` принимает RGB, RGBA, RRGGBB или RRGGBBAA, с ведущим `#` или без него. Каналы `r`, `g`, `b`, `a` лежат в пределах 0–255. В `alpha`, `lighten`, `darken`, `mix` используется доля от 0 до 1. `gradient(other, steps)` включает оба конца.
- `color.hsl` и `color.hsv` принимают угол в градусах и две доли. Свойства `hsl` и `hsv` возвращают эти три числа. `color.oklch` принимает светлоту, цветность и угол. Выход за охват sRGB ограничивается. `luminance` и `contrast` используют RGB без смешивания с фоном.
- `image.open(path)` возвращает `result<bitmap,str>`, `image.exif(path)` — строки тегов EXIF. Для чтения требуется `fs.read`. `bitmap.save(path)` требует `fs.write` и выбирает PNG, JPEG или WebP по расширению. Метаданные автоматически не переносятся.
- Операции возвращают новое изображение. `resize` задаёт точные размеры, `thumbnail` вписывает с сохранением пропорций без увеличения. Доступны `crop`, `flip`, `rotate`, `grayscale`, `blur`, `rect`, `text`. Начало координат в левом верхнем углу. Предел одного изображения — 32 млн пикселей.

## Markdown и сравнение

`markdown.parse(text)` возвращает документ со свойством `block_count` и методами `to_html()`, `to_text()`. Есть прямые вызовы `markdown.to_html(text)` и `markdown.to_text(text)`. Разрешены таблицы и списки задач. Встроенный HTML отключён. Перед показом недоверенного HTML в браузере нужна дополнительная проверка ссылок и очистка.

`diff.lines(before, after)` возвращает `line_diff` со свойством `changed` и методом `unified()` или `unified(old_name, new_name)`. Для совпадающих текстов результат пустой. `diff.objects(before, after)` сравнивает сериализуемые данные по полям и индексам. Каждый элемент содержит путь `name`, вид `kind` (`added`, `removed`, `changed`) и строки JSON `before`, `after`. Отсутствие значения обозначается пустой строкой.

## Расписание и настройки

```kern
use kern.config.*
use kern.schedule.*
use kern.units.*

async fun main {
	var settings = config.empty()
	var job = schedule.every(1.seconds, fun() {
		match config.reload_if_changed("app.json", settings) {
			Ok(changed) => { if changed { println("Настройки обновлены") } }
			Err(reason) => println(reason)
		}
	})
	await tasks.delay(2500)
	job.cancel()
	await job.wait()
}
```

Каждая проверка требует `fs.read`. Обновляется существующий объект `config`. Ошибка чтения сохраняет предыдущие настройки. Типизированный `config.load<T>` возвращает самостоятельный снимок.

`schedule.every` ждёт интервал после окончания предыдущего вызова. `daily("09:00", callback)` и `cron("0 9 * * 1-5", callback)` используют UTC. `next_cron(expression, after)` вычисляет следующий момент строго после указанного. Обработчики синхронные, выполняются в цикле событий VM и не удерживают завершившееся приложение. У задания есть `pause()`, `resume()`, `cancel()`, `wait()`, `runs`, `paused`, `cancelled`. При панике обработчика задание останавливается и передаёт ошибку ожидающему `wait()`.

## Другие дополнения

- `tasks.debounce(interval).trigger()` завершает последнюю задачу значением `true` после паузы. У предыдущих задач результат `false`. Сохраняйте один объект для всех событий серии. У `tasks.throttle(interval)` и `tasks.rate_limit(count, interval)` есть `try_acquire()` и `wait()`. Очередь `tasks.priority_queue()` принимает `enqueue(priority, callback)` и `enqueue_async(priority, callback)`. После `await queue.run()` задачи выполнены от большего приоритета к меньшему, при равенстве — в порядке добавления.
- `json.query(document, path)` возвращает JSON-массив совпадений JSONPath. `json.patch(document, operations)` применяет JSON Patch. Оба принимают и возвращают текст через `result<str,str>`. `json.validate_schema(document, schema)` возвращает `Ok(false)` при несоответствии схеме и `Err` при ошибке обработки.
- `num.svd(matrix)` возвращает компактное разложение с полями `u`, `values`, `vt`. `num.pca(matrix, count)` центрирует столбцы и возвращает `mean`, `components`, `scores`, `explained_ratio`. Строки соответствуют наблюдениям. `num.minimize(function, left, right)` ищет аргумент минимума унимодальной функции методом золотого сечения. Эти операции доступны в .NET-профиле.
- `text.fuzzy_distance(text, part)` находит минимальное расстояние Левенштейна от образца до подстроки любой длины. `fuzzy_contains` учитывает вставки и удаления.
- У `method_info` доступны `source_file`, `source_line` (при отсутствии данных — пустая строка и 0) и `expression`. Дерево построено по байткоду после оптимизации. Узел имеет `kind`, `value`, `line` и `children`. Дерево описывает вызовы, присваивания, условия и циклы. Для переходов вне распознанных конструкций возвращается граф блоков. Для нативного метода или метода без подходящего байткода возвращается `nil`. `nameof<T>()` возвращает имя типа, `nameof(symbol)` — имя переменной, параметра, типа, функции или члена, включая формы `nameof(user.age)` и `nameof(person.age)`.
- У `http_client` есть `before_send(callback)` для заголовков и `after_receive(callback)` для тела ответа. `retry(attempts, delay)` повторяет GET при временных ошибках. Число попыток включает первую. `cache_responses(capacity, ttl)` кеширует публичные GET с явным `max-age` без пользовательских заголовков, `Set-Cookie` и `Vary`. Для сброса есть `clear_cache()`.
- [Снимки, бенчмарки и тестовые данные](test-extras.md) · [Запросы ORM](orm-query.md) · [OpenAPI и Swagger UI](backend-openapi.md)
