# Kern.Lib.Tui

[Справочник Kern](README.md) · [Обозначения сигнатур](README.md#обозначения)

Сигнатуры получены из каталога компилятора. Порядок параметров соответствует порядку аргументов вызова.

## Указатель

- [`kern.tui.widgets`](#kerntuiwidgets)
- [`tui_window`](#tui_window)

## kern.tui.widgets

### `kern.tui.widgets.read_key() -> str`

Функция.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L15)


## tui_window

Тип `tui_window`.

Окно с вертикальной компоновкой и общим фокусом для списков и полей.

### `choices(list<str> labels) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L86)

### `click(i32 x, i32 y) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L129)

### `field(str name, str initial) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L94)

### `key(str key) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L152)

### `mouse(str report, i32 left, i32 top) -> bool`

Метод.

Левая кнопка в режиме SGR. Координаты начала окна отсчитываются от единицы.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L140)

### `panel(str title, i32 indent) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L76)

### `render() -> str`

Метод.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L179)

### `selected() -> i32`

Метод.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L122)

### `table(i32 columns, list<str> cells) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L107)

### `theme(i32 color) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L68)

### `tui_window(str title) -> tui_window`

Конструктор.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L60)

### `value(str name) -> str`

Метод.

[Реализация](../../libs/Kern.Lib.Tui/Window.cs#L103)
