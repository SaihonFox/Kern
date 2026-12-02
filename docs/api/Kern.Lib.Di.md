# Kern.Lib.Di

[Справочник Kern](README.md) · [Обозначения сигнатур](README.md#обозначения)

Сигнатуры получены из каталога компилятора. Порядок параметров соответствует порядку аргументов вызова.

## Указатель

- [`kern.di`](#kerndi)
- [`container`](#container)

## kern.di

Модуль `kern.di`: контейнер объявлен типом `container`.

### `kern.di.version() -> str`

Функция.

[Реализация](../../libs/Kern.Lib.Di/DiModule.cs#L10)


## container

Тип `container`.

Контейнер внедрения зависимостей (spec round 20): регистрации singleton/transient/scoped, фабрики, сканирование #[singleton]/#[transient]/#[scoped] и внедрение #[inject].

### `container() -> container`

Конструктор.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L58)

### `count -> i32 (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L61)

### `create<T>() -> T`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L255)

### `dispose() -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L272)

### `get<T>() -> T`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L235)

### `get<T>(str name) -> T`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L240)

### `has<T>() -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L226)

### `has<T>(str name) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L230)

### `inject<T>(object value) -> T`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L260)

### `instance<T>(object value) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L166)

### `instance<T>(object value, str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L170)

### `scan() -> container`

Метод.

Зарегистрировать все объявленные типы с #[singleton]/#[transient]/#[scoped].

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L184)

### `scope() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L268)

### `scoped<T>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L126)

### `scoped<T>(object factory) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L134)

### `scoped<T>(object factory, str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L138)

### `scoped<T>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L130)

### `scoped_as<TService, TImpl>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L158)

### `scoped_as<TService, TImpl>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L162)

### `singleton<T>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L94)

### `singleton<T>(object factory) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L102)

### `singleton<T>(object factory, str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L106)

### `singleton<T>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L98)

### `singleton_as<TService, TImpl>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L142)

### `singleton_as<TService, TImpl>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L146)

### `transient<T>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L110)

### `transient<T>(object factory) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L118)

### `transient<T>(object factory, str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L122)

### `transient<T>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L114)

### `transient_as<TService, TImpl>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L150)

### `transient_as<TService, TImpl>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L154)

### `try_get<T>() -> T?`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L245)

### `try_get<T>(str name) -> T?`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L250)
