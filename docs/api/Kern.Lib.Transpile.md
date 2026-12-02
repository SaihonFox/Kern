# Kern.Lib.Transpile

[Справочник Kern](README.md) · [Обозначения сигнатур](README.md#обозначения)

Сигнатуры получены из каталога компилятора. Порядок параметров соответствует порядку аргументов вызова.

## Указатель

- [`kern.transpile`](#kerntranspile)
- [`transpiler`](#transpiler)

## kern.transpile

Модуль `kern.transpile`: транспилятор Kern → C# / Kotlin. Тип `transpiler` создаётся функцией `transpiler("csharp")` (см. ).

### `kern.transpile.version() -> str`

Функция.

[Реализация](../../libs/Kern.Lib.Transpile/TranspileModule.cs#L13)


## transpiler

Тип `transpiler`.

Транспилятор Kern → C#/Kotlin. В Kern: use kern.transpile.* var t = transpiler("csharp") t.map_script("mappings.kern") var code = t.file("sample/shapes.kern")

### `file(str path) -> result<str, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Transpile/Api/KernTranspiler.cs#L98)

### `map_script(str path) -> transpiler`

Метод.

[Реализация](../../libs/Kern.Lib.Transpile/Api/KernTranspiler.cs#L90)

### `project(str path, str out_dir) -> result<list<str>, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Transpile/Api/KernTranspiler.cs#L103)

### `target -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Transpile/Api/KernTranspiler.cs#L86)

### `text(str source) -> result<str, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Transpile/Api/KernTranspiler.cs#L94)

### `transpiler(str target) -> transpiler`

Конструктор.

`transpiler("csharp")` / `transpiler("kotlin")`.

[Реализация](../../libs/Kern.Lib.Transpile/Api/KernTranspiler.cs#L83)
