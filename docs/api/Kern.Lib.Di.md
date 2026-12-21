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

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L279)

### `dispose() -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L296)

### `get<T>() -> T`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L259)

### `get<T>(str name) -> T`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L264)

### `has<T>() -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L250)

### `has<T>(str name) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L254)

### `inject<T>(object value) -> T`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L284)

### `instance<T>(object value) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L190)

### `instance<T>(object value, str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L194)

### `scan() -> container`

Метод.

Зарегистрировать все объявленные типы с #[singleton]/#[transient]/#[scoped].

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L208)

### `scope() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L292)

### `scoped<T>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L142)

### `scoped<T>(fun()->T factory) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L150)

### `scoped<T>(fun()->T factory, str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L158)

### `scoped<T>(fun(container)->T factory) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L154)

### `scoped<T>(fun(container)->T factory, str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L162)

### `scoped<T>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L146)

### `scoped_as<TService, TImpl>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L182)

### `scoped_as<TService, TImpl>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L186)

### `singleton<T>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L94)

### `singleton<T>(fun()->T factory) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L102)

### `singleton<T>(fun()->T factory, str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L110)

### `singleton<T>(fun(container)->T factory) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L106)

### `singleton<T>(fun(container)->T factory, str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L114)

### `singleton<T>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L98)

### `singleton_as<TService, TImpl>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L166)

### `singleton_as<TService, TImpl>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L170)

### `transient<T>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L118)

### `transient<T>(fun()->T factory) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L126)

### `transient<T>(fun()->T factory, str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L134)

### `transient<T>(fun(container)->T factory) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L130)

### `transient<T>(fun(container)->T factory, str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L138)

### `transient<T>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L122)

### `transient_as<TService, TImpl>() -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L174)

### `transient_as<TService, TImpl>(str name) -> container`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L178)

### `try_get<T>() -> T?`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L269)

### `try_get<T>(str name) -> T?`

Метод.

[Реализация](../../libs/Kern.Lib.Di/Container.cs#L274)
