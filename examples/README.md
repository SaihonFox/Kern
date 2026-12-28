# Примеры Kern

Каждая папка — отдельный проект по соглашению (`src/` + `main.kern`; `kern.toml` упразднён, настройки — в необязательном `build.kern`). Запуск: `kernc run examples/01_basics`.

**Golden-тесты (первый этап):** рядом с `src/` лежит `expected.out` (создаёт QA-агент по спецификации; см. `docs/TESTING.md`). `.compile-only` означает только проверку типов, `.pending` — ожидаемый вывод ещё не согласован; `prebuild.txt` задаёт команды `kernc` для предварительной сборки.

Для примеров 13, 15, 20, 25, 26, 27, 57, 58 и 59 соберите внешние библиотеки командой
`dotnet build libs/Kern.Libs.slnx`. Установленный в VS Code `kernc` находит их
в `libs/_out` родительской папки репозитория. Пример 19 описывает будущий API `kern.ui`.
Для анализа приложения 31 в редакторе предварительно соберите `kernc dll examples/31_kbc/mathx`.
Команда `kernc build` сохраняет `.kbc` в `<пример>/out/`.

| Папка | Тема |
|---|---|
| 01_basics | переменные, строки, интерполяция, `**`, `nil`/`none`, `?:`, smart cast, `T!` |
| 02_types | коллекции, кортежи, деструктуризация, union, `in`/`is` |
| 03_units | `unit`/`unit!`, операторы, деструктуризация, union из unit («enum с данными»), generic unit |
| 04_flow | `if`/`match`/`loop` как выражения, диапазоны, `stop`/`next` |
| 05_functions | значения по умолчанию, именованные аргументы, замыкания, variadic, расширения, `op i32.*` |
| 06_generics_operators | классы, `@type`, свойства, цепочка конструкторов `: $(...)`, `$[A]member`, generics, `typeof<T>()` |
| 07_async_errors | `async`/`await`, `result`, `ret`, `panic` |
| 08_multi_module | несколько файлов, `use`, `pub` |
| 09_collections_json | dict, set/queue/stack (нативные, `collection<T>`), json, файлы, env |
| 10_testing | `#[test]`, наборы значений `#[test_case(...)]`, обобщённые тесты, `kernc test` |
| 11_workspace | несколько целей, `build.kern`, задачи, зависимости |
| 12_text_data | regex, csv, yaml, xml, crypto, uuid |
| 13_db_web | SQLite, мини-ORM, HTTP-сервер |
| 15_databases | SQLite, PostgreSQL, MySQL: единый интерфейс, мини-ORM, async-запросы |
| 16_mocks | `mock.create<T>()`, `returns/returns_for/handle/verify`, тесты без ручных заглушек |
| 17_http_clients | `http_client`: `get<T>/post<T>` и прокси по атрибутам `#[get("/x/{id}")]` |
| 18_time | `duration`, `datetime`, `stopwatch`, `time.measure`; время программы — `kernc run --time` |
| 19_gui | окно на Avalonia: `kern.ui` — `label/button/input/checkbox/slider/progress/list`, `column/row`, обработчики; тест проверяет только компиляцию |
| 20_ffi | вызов функций из C/C++ DLL: `kern.ffi` (`native_lib`, `fn("имя", "i32(str)")`, `call`) |
| 14_threads_compress | потоки в изолированных VM, `channel`, `mutex`, `atomic`, `semaphore`, gzip |
| 21_syntax_round15 | префиксы строк, do-while, `match` с `:`-охраной, `use` + `dispose()` |
| 22_events_patterns | `event`/`signal`, `observable`, структурный `match` по именам полей |
| 23_native_inheritance | `collection<T>`, `stream` и иерархия нативных типов |
| 24_reflection | рефлексия: `typeof`, `reflect.*`, `define_type`, `nameof<T>()`, `nameof(variable)` и др. |
| 25_transpile | транспилятор C#/Kotlin: `transpiler`, `map_script`, `.text`/`.file`/`.project` (библиотека `kern.transpile`) |
| 26_di | контейнер DI: `singleton`/`transient`/`scoped`, `scan`, `#[inject]` (библиотека `kern.di`) |
| 27_backend | backend: middleware, контроллеры, JWT, SSE, WebSocket (библиотека `kern.backend`) |
| 28_macros | `#[macro]` над описанием типа, `#[derive(to_text)]`, `m!(...)` |
| 29_async | `tasks.*`, отмена, `pipe<T>`, `parallel.map`, `pool` |
| 30_threads | потоки, `shared<T>`, `conc_*`, `parallel.for_range`, `rw_lock` |
| 31_kbc | библиотека `.kbc` через `use` (`mathx`) |
| 32_data_structures | `deque`, `priority_queue`, `sorted_set/dict`, `bitset`, `ring_buffer`, `lazy`, `frozen_*`, `span` |
| 33_references | параметры `&T` (in) и `*T` (ref): ячейки, поля, статика, алиасы |
| 34_out_parameters | «out» через `*T`: запись по месту вызывающего |
| 35_reflection_catalog | типы, поля, свойства, перегрузки и нативные обобщённые методы |
| 36_std_library_workflows | CSV, числовой разбор, пути, регулярные выражения, JSON, `shared<T>` |
| 37_reflection_dynamic | динамический тип через `reflect.define_type` |

Примечание: примеры написаны по `docs/spec/kern.en.md` **без запуска** (у автора не было `dotnet`): они могут содержать ошибки. Если пример противоречит спецификации — правьте пример (и сообщите lead), спорное выносите в `DECISIONS_NEEDED.md`. Ожидаемый вывод выводите из спецификации, а не из того, что печатает реализация.

## 11_workspace — несколько целей и build.kern
`kernc tasks examples/11_workspace` — список задач; `kernc build examples/11_workspace` — собрать все цели
(повторная сборка пропускается, если исходники не менялись); `kernc run examples/11_workspace app -- Мир`;
`kernc do app:hello release examples/11_workspace`.

## 12_text_data, 13_db_web — библиотеки
12: regex, csv, yaml, xml, crypto, uuid. 13: SQLite + мини-ORM (`orm.table<User>`) и HTTP-сервер (`web_server`, `await s.serve()`).

## 21_syntax_round15 — синтаксис раунда 15
Префиксы строк, do-while `loop { }: cond`, ветки `match` с `Тип x: cond =>`, `use` + `dispose()`.

## 22_events_patterns — события и паттерны
`event<T>`/`signal` с `+=`/`-=`, `observable<T>`, структурный match `Point(x: 0, y: var y)`.

## 23_native_inheritance — наследование нативных типов
`collection<T>` (set/queue/stack/observable) и `stream` (streamwriter/streamreader).

## 24_reflection — рефлексия
`typeof<T>()`, `t.fields`/`methods`/`attributes`, объявление и создание экземпляров пользовательских атрибутов через `instantiate()`, `get`/`set`/`call`/`create`, `reflect.types_with_attribute`, `reflect.define_type` (типы на лету), `nameof<T>()`, `nameof(variable)`/`field_names<T>()` (compile-time).

## 25_transpile — транспилятор
`transpiler("csharp"|"kotlin")`, `.file`/`.text`/`.project`, `.map_script` с пользовательскими `map_type/map_call/map_member` (нужна собранная библиотека `kern.transpile`, см. libs/).

## 26_di — внедрение зависимостей
`container`: фабрики и типы (`singleton`/`transient`/`scoped`, `*_as`), атрибуты `#[singleton]` + `scan()` и `#[inject]`, области и `dispose` (нужна собранная библиотека `kern.di`).

## 27_backend — backend-фреймворк
`app` + middleware (`logger`, `cors`, `jwt_optional`, свой `fun(ctx, chain)`), группы, атрибутный контроллер с DI (`#[controller]`, `#[get]`, `#[auth]`, `#[roles]`), JWT-логин, SSE и WebSocket. Запуск и curl-примеры — в шапке `main.kern`.

## 28_macros — макросы
`#[macro]`-функции над описанием типа: `#[derive(to_text)]`, генерация новой функции (`m.top`), диагностика (`m.error`), макрос-выражение `sq!(3 + 1)`. Файл `macros.kern` содержит макросы, `main.kern` их применяет.

## 29_async — расширенный async
`tasks.all/any/race/settled/select/timeout/retry`, `cancel_token`, `pipe<T>` + `async loop`, `parallel.map`, `pool`.

## 30_threads — потоки с общей памятью
`thread.spawn` с замыканиями, `use var g = m.guard()`, `rw_lock`, `amutex`, `atomic`, `shared<T>`, `conc_list/dict/queue`, `parallel.for_range/reduce`, `thread.run` (async + потоки).

## 31_kbc — библиотека .kbc через `use`
`mathx` собирается `kernc dll`, приложение подключает её в `app/build.kern` (`t.kbc("../mathx/out/mathx.kbc")`) и использует обычным `use mathx.vec[...]`.

## 32_data_structures — структуры данных

`deque`, `priority_queue`, `sorted_set`, `sorted_dict`, `bitset`, `ring_buffer`, `lazy`, `frozen_list/frozen_dict/frozen_set` и `span`. Запуск `kernc run examples/32_data_structures`.

## 33_references — параметры `&T` и `*T`

`&T` — только чтение, `*T` — изменяемая ссылка на переменную, поле или статическое поле; алиасы (`f(*x, *x)`) работают. Запуск `kernc run examples/33_references`.

## 34_out_parameters — «out» через `*T`

Отдельного `out` нет: функция пишет результат по месту вызывающего через `*T`, включая замену самой переменной (`*list<T>`). Запуск `kernc run examples/34_out_parameters`.

## 35_reflection_catalog — типы, члены и перегрузки

Перебор полей и свойств объявленного типа, чтение сигнатур и вызов перегрузки. Закрытие нативного обобщённого метода `make_generic_method`, тип результата `list<i32>.first()` и фактический тип `Ok` или `Err`. Запуск `kernc run examples/35_reflection_catalog`.

## 36_std_library_workflows — CSV, парсинг, пути и JSON

Импорт `kern.csv` из файла `csv.kern`, числовой разбор, обработка строк CSV, пути, регулярные выражения, JSON и `shared<T>.update`. Запуск `kernc run examples/36_std_library_workflows`.

## 37_reflection_dynamic — динамические типы

Построение типа через `reflect.define_type`, метаданные поля, свойство с чтением и записью, добавление и вызов метода. Запуск `kernc run examples/37_reflection_dynamic`.

## 38_attribute_metadata — пользовательские атрибуты и рефлексия

Модульный атрибут, метки типа, поля и метода, позиционные и именованные аргументы. Пример читает метаданные через `typeof` и `reflect`, а также создаёт экземпляр пользовательского атрибута. Запуск `kernc run examples/38_attribute_metadata`.

## 39_builtin_attributes — встроенные атрибуты

`#[derive]` для сравнения, клонирования и вывода, `#[memo]` для рекурсивной функции, `#[inline]`, `#[deprecated]` и `#[test]` с несколькими наборами типов. Запуск `kernc run examples/39_builtin_attributes`, тесты `kernc test examples/39_builtin_attributes`.

## 40_conversions_and_formats — преобразования, YAML, XML и регулярные выражения

Пример преобразует число в пользовательский тип `meters`, заменяет текст по группам совпадения, читает несколько YAML-документов и выбирает XML-элементы по пространству имён. Запуск `kernc run examples/40_conversions_and_formats`.

## 41_parsers_and_fit — разбор значений и метод наименьших квадратов

`kernc run examples/41_parsers_and_fit` читает схему из байткода, разбирает строку `2,3,5` комбинаторами и подбирает прямую по трём точкам. Ожидаемые коэффициенты примерно 1,8333 и 1,5.

## 42_wasm — одна программа для CLI, WASI и браузера

`kernc run examples/42_wasm Мир` выбирает CLI. Команды для WebAssembly и передача аргументов в браузере описаны в [WASM.md](../docs/WASM.md).

## 43_units — единицы измерения

`kernc run examples/43_units` рассчитывает скорость по расстоянию и времени, переводит углы, массу и объёмы данных, вычисляет проценты и размеры в пикселях. [Справочник kern.units](../docs/api/kern-modules.md#kernunits)

## 44_std — прикладные модули

`kernc run examples/44_std` вычисляет факториал, проверяет поля, кеширует запись, рисует прямоугольник, рендерит Markdown, сравнивает объекты и управляет расписанием.

## 45_analysis — анализ данных и рефлексия

`kernc run examples/45_analysis` переводит единицы, выполняет нечёткий поиск, SVD, PCA и JSONPath, затем читает дерево выражения функции. [Описание API](../docs/api/std-guide.md)

## 46_safe_operators — безопасные операторы

`kernc run examples/46_safe_operators` читает порт из словаря через `?[]`, разбирает строку через `:?>` и подставляет значение по умолчанию через `?:=`.

## 47_generators — фильтры, паттерны и словари

`kernc run examples/47_generators` отбирает чётные числа, распаковывает пары и создаёт словарь только из подходящих записей.

## 50_expressions — параметры, коллекции и проценты

`kernc run examples/50_expressions` показывает условные элементы, вывод имён кортежа и типов лямбды, проверки типов, ранний возврат, вычисляемые параметры и проценты.

## 49_ranges — диапазоны и срезы

`kernc run examples/49_ranges` показывает обратный обход, срезы с шагом и открытый диапазон.

## 48_dictionary — словари и короткий фильтр

`kernc run examples/48_dictionary` объединяет настройки, извлекает адрес и порт через `match` и выводит квадраты чётных чисел.

## Примеры обновлённых библиотек

Из корня репозитория запустите нужную папку командой `kernc run`. Например, `kernc run examples/53_svd`.
Для примеров 53–58 ожидаемый вывод лежит в `expected.out`. Пример 59 проверяется HTTP-запросами к двум процессам.

| Проект | Что показывает | Зависимости помимо стандартной библиотеки |
|---|---|---|
| [53_svd](53_svd/src/main.kern) | `least_squares_svd` на зависимых столбцах и проверка прогноза для каждой строки | Нет |
| [54_regex_groups](54_regex_groups/src/main.kern) | Поиск повторяющихся слов через именованную обратную ссылку, чтение `group_names` и замена | Нет |
| [55_peg](55_peg/src/main.kern) | Разбор координат через `parse.peg` и продолжение после ошибки в `(12,)` | Нет |
| [56_mock_predicates](56_mock_predicates/src/main.kern) | Выбор ответа и подсчёт вызовов `mock` по одному предикату | Нет |
| [57_ffi_callbacks](57_ffi_callbacks/src/main.kern) | Копирование `i32[4]` из результата `memcpy` и один колбэк для двух вызовов `qsort` | `kern.ffi`, [системная библиотека C, 64 бита](57_ffi_callbacks/README.md) |
| [58_di_factories](58_di_factories/src/main.kern) | Фабрики без `-> T` и время жизни объектов в `singleton`, `transient` и `scoped` | `kern.di` |
| [59_kestrel_redis](59_kestrel_redis/src/main.kern) | Общий лимит для одного IP на двух серверах Kestrel | `kern.backend`, ASP.NET Core Runtime 11 и Redis. [Запуск и проверка](59_kestrel_redis/README.md) |
