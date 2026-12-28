# Запросы к ORM

[К справочнику](README.md) · [Подключение библиотеки kern.db](../LIBRARIES.md)

Подключите `t.lib("kern.db")` в `build.kern`. Метод `table<T>.query()` возвращает `orm_query<T>`. Операции построения создают независимые запросы, поэтому одну заготовку можно использовать для нескольких выборок.

```kern
use kern.db.sqlite[sqlite]
use kern.db[orm, table]

unit person(i64 id, str name, i32 age)

fun main {
    sqlite db(":memory:")
    table<person> people = orm.table<person>(db)
    _ = people.create()
    _ = people.insert(person(0, "Анна", 28))
    _ = people.insert(person(0, "Борис", 34))

    var minimum = 18
    var adults = people.query().where(fun(person u) -> bool u.age >= minimum)
    var page = adults.order_by_desc("age").order_by("id").limit(10).offset(0)

    match page.all() {
        Ok(rows) => {
            loop person row in rows {
                println(row.name) // Борис, затем Анна на следующей строке
            }
        }
        Err(message) => println(message) // Текст ошибки выборки при сбое
    }
}
```

## Построение запроса

Все методы таблицы ниже возвращают `orm_query<T>`. Последовательные `where` объединяются через `AND`. Библиотека проверяет имена полей по модели, экранирует имена в соответствии с SQL-диалектом и передаёт значения и границы страницы как параметры запроса.

| Вызов | Действие |
| --- | --- |
| `where(str field, object value)` | Проверяет равенство |
| `where(str field, str comparison, object value)` | Принимает `=`, `==`, `!=`, `<>`, `<`, `<=`, `>`, `>=`, `like` и `LIKE`. Равенство и неравенство с `nil` превращаются в `IS NULL` и `IS NOT NULL` |
| `where(fun(T)->bool predicate)` | Переводит логическое выражение из сравнений полей в SQL |
| `or_where(str field, [str comparison,] object value)` | Добавляет альтернативу предыдущим условиям |
| `join(table, str left, str right[, str alias])` | Внутреннее соединение |
| `left_join(table, str left, str right[, str alias])` | Левое соединение |
| `group_by(str field)` | Добавляет ключ группировки |
| `order_by(str field)` | Добавляет ключ сортировки по возрастанию |
| `order_by_desc(str field)` | Добавляет ключ сортировки по убыванию |
| `limit(i32 count)` | Задаёт максимальное число строк |
| `offset(i32 count)` | Пропускает указанное число строк |

## Условия и соединения

Лямбда разбирается по байткоду без исполнения тела. Каждое сравнение читает поле параметра слева и литерал или захваченную переменную справа. Комбинируйте их через `&&`, `||`, `!` и скобки. Значение переменной фиксируется при вызове `where`. Вызовы функций, арифметика, неподдерживаемые преобразования, неизвестные поля, произвольные операторы и отрицательные границы страницы вызывают панику при построении. Сравнение и сортировку выполняет СУБД по её правилам сопоставления строк и обработки NULL.

`or_where` присоединяет условие через OR ко всему предыдущему фильтру. Цепочка `where(A).or_where(B).where(C)` означает `(A OR B) AND C`.

```kern
use kern.db.sqlite[sqlite]
use kern.db[orm, table]

unit person(i64 id, str name, i32 age)
unit purchase(i64 id, i64 owner_id, i32 amount)

fun main {
	sqlite db(":memory:")
	table<person> people = orm.table<person>(db)
	table<purchase> orders = orm.table<purchase>(db)
	_ = people.create()
	_ = orders.create()
	_ = people.insert(person(0, "Анна", 28))
	_ = orders.insert(purchase(0, 1, 150))
	var minimum = 18
	var buyers = people.query().where(fun(person u) -> bool u.age >= minimum && (u.name == "Анна" || u.age > 30))
	var totals = buyers.join(orders, "id", "owner_id", "o").group_by("name")
	match totals.select(["name as buyer", "sum(o.amount) as total", "count(*) as n"]) {
		Ok(rows) => {
			loop var row in rows {
				println(f"${row["buyer"]} — ${row["total"]}") // Анна — 150
			}
		}
		Err(message) => println(message) // Текст ошибки запроса при сбое
	}
}
```

Методы `join` и `left_join` соединяют таблицы по равенству полей. Обе таблицы должны использовать одно соединение с БД. Левое поле может принадлежать ранее присоединённой таблице, правое указывается без префикса. Псевдоним по умолчанию совпадает с `table.name`. Для повторного соединения с той же таблицей передайте новый псевдоним. Имена без точки всегда относятся к основной таблице. Для чужих полей укажите префикс, например `"o.amount"` в строковом фильтре, группировке, сортировке или проекции.

`select` выполняет запрос и возвращает словари значений БД. Передайте строку или список строк с именами полей, `count(*)` или агрегатами `count`, `sum`, `min`, `max`, `avg` от одного поля. Через ` as ` задайте уникальный ключ результата. По умолчанию ключом будет имя поля без префикса или название агрегата. Произвольные выражения SQL запрещены.

`group_by` можно вызвать несколько раз. После группировки для обычных полей в проекции и сортировке нужны ключи группировки. Для подсчёта групп используйте `count()`, для получения строк — `select(...)`. При соединениях без группировки `all()` и `first()` по-прежнему возвращают объекты основной таблицы. Соединения могут дать несколько строк для одного объекта.

## Выполнение

| Вызов | Результат |
| --- | --- |
| `select(str field)` или `select(list<str> fields)` | `result<list<dict<str, object>>, str>` с выбранными столбцами |
| `all() -> result<list<T>, str>` | Строки страницы, включая пустой список |
| `first() -> result<T?, str>` | Первая строка страницы или `nil` |
| `count() -> result<i64, str>` | Число строк с учётом фильтров, `limit` и `offset` |

Каждый вызов выполняет отдельный запрос. Ошибки СУБД передаются в `Err`. Для подсчёта всех подходящих записей вызывайте `adults.count()` до разбиения на страницы. Для устойчивой сортировки добавляйте уникальный ключ последним.
