# Реактивные потоки

```kern
use kern.reactive[event_stream, computed]

async fun main {
	var events = event_stream<i32>()
	var doubled = computed<i32, i32>(0, events.updates, fun(i32 n) -> i32 n * 2)
	var pending = events.next_value()
	events.emit(21)
	println(await pending)      // 21
	println(doubled.value)  // 42
	doubled.dispose()
	events.dispose()
}
```

- `listen(handler)` возвращает подписку. Вызов `dispose()` отписывает её один раз. Прежняя пара `subscribe` и `unsubscribe` также работает.
- `computed(initial, changes, convert_item)` сразу вычисляет значение и пересчитывает его при каждом событии. Можно передать `prop.value` и `prop.changed` из `kern.observable`. У результата есть `value`, `changed` и `dispose()`.
- `left.combine<U, R>(right, merge)` ждёт первого события от каждого источника. Затем при каждом изменении объединяет последние значения.
- `throttle(ms)` пропускает первое событие и подавляет следующие до конца интервала. `debounce(ms)` публикует последнее событие после паузы. Интервалы в миллисекундах не могут быть отрицательными. Для отложенного вызова нужен работающий планировщик задач.
- `next_value()` возвращает задачу для следующего события или `nil` при закрытии потока. Подписка создаётся в момент вызова.
- `dispose()` у производного потока снимает его подписки на источники. Остальные потребители продолжают работать. Закрывайте каждое промежуточное звено цепочки, когда оно больше не нужно.
