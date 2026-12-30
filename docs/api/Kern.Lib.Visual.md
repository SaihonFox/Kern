# Kern.Lib.Visual

[Справочник Kern](README.md) · [Обозначения сигнатур](README.md#обозначения)

Сигнатуры получены из каталога компилятора. Порядок параметров соответствует порядку аргументов вызова.

## Указатель

- [`kern.visual.graph`](#kernvisualgraph)
- [`flow_graph`](#flow_graph)

## kern.visual.graph

### `kern.visual.graph.version() -> str`

Функция.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L14)


## flow_graph

Тип `flow_graph`.

Каждый узел задаёт функцию от одного i32. Порт тела цикла получает текущее значение.

### `connect(i32 source, i32 target, i32 port) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L81)

### `flow_graph() -> flow_graph`

Конструктор.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L43)

### `generate(i32 output) -> str`

Метод.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L153)

### `input_type(i32 id, i32 port) -> str`

Метод.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L72)

### `load_json(str json) -> str`

Метод.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L134)

### `node_of(str operation) -> i32`

Метод.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L65)

### `number(i32 value) -> i32`

Метод.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L59)

### `output_type(i32 id) -> str`

Метод.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L68)

### `to_json() -> str`

Метод.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L130)

### `truth(bool value) -> i32`

Метод.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L62)

### `validate() -> str`

Метод.

[Реализация](../../libs/Kern.Lib.Visual/FlowGraph.cs#L90)
