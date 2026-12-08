# Kern.Lib.Ffi

[Справочник Kern](README.md) · [Обозначения сигнатур](README.md#обозначения)

Сигнатуры получены из каталога компилятора. Порядок параметров соответствует порядку аргументов вызова.

## Указатель

- [`kern.ffi`](#kernffi)
- [`native_fn`](#native_fn)
- [`native_lib`](#native_lib)

## kern.ffi

Модуль `kern.ffi`: вызов функций из C/C++ библиотек.

### `kern.ffi.version() -> str`

Функция.

[Реализация](../../libs/Kern.Lib.Ffi/FfiModule.cs#L10)


## native_fn

Тип `native_fn`.

Найденная функция библиотеки: `f.call(["abc"])`. Типы задаются сигнатурой `"i64(str)"`; вызов идёт через `calli` с соглашением `cdecl`.

Члены типа `native_fn`.

### `call(object arguments) -> object`

Метод.

`f.call([args])`: аргументы передаются списком. Для примитивного параметра `*T` используется `shared<T>`, в который записывается результат.

[Реализация](../../libs/Kern.Lib.Ffi/Native/NativeFunction.cs#L201)

### `name -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Ffi/Native/NativeFunction.cs#L190)

### `signature -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Ffi/Native/NativeFunction.cs#L193)


## native_lib

Тип `native_lib`.

Загруженная C/C++ библиотека (`native_lib lib("sqlite3")`).

Члены типа `native_lib`.

### `close() -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Ffi/Native/NativeLibraryHandle.cs#L117)

### `fn(str symbol, str signature) -> native_fn`

Метод.

`lib.fn("strlen", "i64(str)")`: найти символ и разобрать сигнатуру.

[Реализация](../../libs/Kern.Lib.Ffi/Native/NativeLibraryHandle.cs#L106)

### `has(str symbol) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Ffi/Native/NativeLibraryHandle.cs#L114)

### `name -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Ffi/Native/NativeLibraryHandle.cs#L101)

### `native_lib(str name) -> native_lib`

Конструктор.

[Реализация](../../libs/Kern.Lib.Ffi/Native/NativeLibraryHandle.cs#L98)
