# Kern.Lib.Db

[Справочник Kern](README.md) · [Обозначения сигнатур](README.md#обозначения)

Сигнатуры получены из каталога компилятора. Порядок параметров соответствует порядку аргументов вызова.

## Указатель

- [`kern.db`](#kerndb)
- [`kern.db.mysql`](#kerndbmysql)
- [`kern.db.postgres`](#kerndbpostgres)
- [`kern.db.sqlite`](#kerndbsqlite)
- [`database`](#database)
- [`migration`](#migration)
- [`migrator`](#migrator)
- [`mysql`](#mysql)
- [`orm`](#orm)
- [`orm_query`](#orm_query)
- [`postgres`](#postgres)
- [`relation`](#relation)
- [`sqlite`](#sqlite)
- [`table`](#table)

## kern.db

### `kern.db.version() -> str`

Функция.

[Реализация](../../libs/Kern.Lib.Db/Modules.cs#L9)


## kern.db.mysql

### `kern.db.mysql.version() -> str`

Функция.

[Реализация](../../libs/Kern.Lib.Db/Modules.cs#L30)


## kern.db.postgres

### `kern.db.postgres.version() -> str`

Функция.

[Реализация](../../libs/Kern.Lib.Db/Modules.cs#L23)


## kern.db.sqlite

### `kern.db.sqlite.version() -> str`

Функция.

[Реализация](../../libs/Kern.Lib.Db/Modules.cs#L16)


## database

Тип `database`.

Общий тип `db` для действий миграций (`fun (database d) { … }`): те же члены, что у `sqlite`/`postgres`/`mysql`, но без привязки к конкретному драйверу.

### `begin() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L63)

### `close() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L73)

### `commit() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L66)

### `exec(str sql) -> result<i64,str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L17)

### `exec(str sql, object args) -> result<i64,str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L20)

### `exec_async(str sql) -> task<result<i64, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L25)

### `exec_async(str sql, object args) -> task<result<i64, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L30)

### `last_id -> i64 (get)`

Свойство.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L60)

### `query(str sql) -> result<list<dict<str, object>>, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L34)

### `query(str sql, object args) -> result<list<dict<str, object>>, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L38)

### `query_async(str sql) -> task<result<list<dict<str, object>>, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L43)

### `query_async(str sql, object args) -> task<result<list<dict<str, object>>, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L48)

### `rollback() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L69)

### `scalar(str sql) -> result<object, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L52)

### `scalar(str sql, object args) -> result<object, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Common/DbApi.cs#L57)


## migration

Тип `migration`.

Версионная миграция: версия, имя и Kern-действие `fun (db d) { … }`. Экземпляр неизменяемый; действие выполняется в транзакции `migrator.up()`.

Фабрики и члены типа `migration` (модуль `kern.db`).

### `migration(str version, str name, object action) -> migration`

Конструктор.

[Реализация](../../libs/Kern.Lib.Db/Orm/MigrationsApi.cs#L220)


## migrator

Тип `migrator`.

Применение версионных миграций: хранит добавленные миграции и историю в таблице `kern_migrations`. Каждая миграция выполняется в собственной транзакции.

Фабрики и члены типа `migrator` (модуль `kern.db`).

### `add(object migration) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/MigrationsApi.cs#L238)

### `applied() -> list<str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/MigrationsApi.cs#L259)

### `migrator(object database) -> migrator`

Конструктор.

[Реализация](../../libs/Kern.Lib.Db/Orm/MigrationsApi.cs#L230)

### `pending() -> list<str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/MigrationsApi.cs#L249)

### `table -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Db/Orm/MigrationsApi.cs#L267)

### `table = str value -> void (set)`

Свойство.

[Реализация](../../libs/Kern.Lib.Db/Orm/MigrationsApi.cs#L271)

### `up() -> result<list<str>, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/MigrationsApi.cs#L244)


## mysql

Тип `mysql`.
Родители: `database`.

### `begin() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L132)

### `close() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L141)

### `commit() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L135)

### `mysql.connect(str connection) -> result<mysql, str>`

Статический метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L66)

### `mysql.connect(str host, i32 port, str database, str user, str password) -> result<mysql, str>`

Статический метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L88)

### `exec(str sql) -> result<i64,str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L91)

### `exec(str sql, object args) -> result<i64,str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L94)

### `exec_async(str sql) -> task<result<i64, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L98)

### `exec_async(str sql, object args) -> task<result<i64, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L102)

### `last_id -> i64 (get)`

Свойство.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L129)

### `mysql(str connection) -> mysql`

Конструктор.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L48)

### `mysql(str host, i32 port, str database, str user, str password) -> mysql`

Конструктор.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L59)

### `query(str sql) -> result<list<dict<str, object>>, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L106)

### `query(str sql, object args) -> result<list<dict<str, object>>, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L110)

### `query_async(str sql) -> task<result<list<dict<str, object>>, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L114)

### `query_async(str sql, object args) -> task<result<list<dict<str, object>>, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L118)

### `rollback() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L138)

### `scalar(str sql) -> result<object, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L122)

### `scalar(str sql, object args) -> result<object, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Mysql/MysqlApi.cs#L126)


## orm

Тип `orm`.

### `orm.belongs_to<T1, T2>(object source, object target, str field) -> relation`

Статический метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L472)

### `orm.has_many<T1, T2>(object source, object target, str field) -> relation`

Статический метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L479)

### `orm.table<T>(object database) -> table<T>`

Статический метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L458)


## orm_query

Тип `orm_query<T>`.

Каждый шаг возвращает собственный план запроса. В SQL попадают только проверенные имена и операции.

### `all() -> result<list<T>, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmQueryApi.cs#L159)

### `count() -> result<i64, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmQueryApi.cs#L167)

### `first() -> result<T?, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmQueryApi.cs#L163)

### `group_by(str field) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmProjection.cs#L115)

### `join(object table, str left, str right) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmProjection.cs#L100)

### `join(object table, str left, str right, str alias) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmProjection.cs#L104)

### `left_join(object table, str left, str right) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmProjection.cs#L108)

### `left_join(object table, str left, str right, str alias) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmProjection.cs#L112)

### `limit(i32 count) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmQueryApi.cs#L151)

### `offset(i32 count) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmQueryApi.cs#L155)

### `or_where(str field, object value) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmProjection.cs#L125)

### `or_where(str field, str comparison, object value) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmProjection.cs#L129)

### `order_by(str field) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmQueryApi.cs#L143)

### `order_by_desc(str field) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmQueryApi.cs#L147)

### `select(list<str> fields) -> result<list<dict<str, object>>, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmProjection.cs#L118)

### `select(str field) -> result<list<dict<str, object>>, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmProjection.cs#L121)

### `where(fun(T)->bool predicate) -> orm_query<T>`

Метод.

Логическое выражение из сравнений полей с литералами или захваченными значениями. Тело функции не выполняется.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmQueryApi.cs#L28)

### `where(str field, object value) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmQueryApi.cs#L17)

### `where(str field, str comparison, object value) -> orm_query<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmQueryApi.cs#L22)


## postgres

Тип `postgres`.
Родители: `database`.

### `begin() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L132)

### `close() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L141)

### `commit() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L135)

### `postgres.connect(str connection) -> result<postgres, str>`

Статический метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L66)

### `postgres.connect(str host, i32 port, str database, str user, str password) -> result<postgres, str>`

Статический метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L88)

### `exec(str sql) -> result<i64,str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L91)

### `exec(str sql, object args) -> result<i64,str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L94)

### `exec_async(str sql) -> task<result<i64, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L98)

### `exec_async(str sql, object args) -> task<result<i64, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L102)

### `last_id -> i64 (get)`

Свойство.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L129)

### `postgres(str connection) -> postgres`

Конструктор.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L48)

### `postgres(str host, i32 port, str database, str user, str password) -> postgres`

Конструктор.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L59)

### `query(str sql) -> result<list<dict<str, object>>, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L106)

### `query(str sql, object args) -> result<list<dict<str, object>>, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L110)

### `query_async(str sql) -> task<result<list<dict<str, object>>, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L114)

### `query_async(str sql, object args) -> task<result<list<dict<str, object>>, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L118)

### `rollback() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L138)

### `scalar(str sql) -> result<object, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L122)

### `scalar(str sql, object args) -> result<object, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Postgres/PostgresApi.cs#L126)


## relation

Тип `relation`.

Связь двух таблиц: `belongs_to` (родитель хранит внешний ключ) или `has_many` (дочерняя таблица хранит внешний ключ).

### `all<T>(object item) -> list<T>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L388)

### `field -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L377)

### `find<T>(object item) -> T?`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L384)

### `many -> bool (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L380)


## sqlite

Тип `sqlite`.
Родители: `database`.

### `begin() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L89)

### `close() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L98)

### `commit() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L92)

### `exec(str sql) -> result<i64,str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L48)

### `exec(str sql, object args) -> result<i64,str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L51)

### `exec_async(str sql) -> task<result<i64, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L55)

### `exec_async(str sql, object args) -> task<result<i64, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L59)

### `last_id -> i64 (get)`

Свойство.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L86)

### `query(str sql) -> result<list<dict<str, object>>, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L63)

### `query(str sql, object args) -> result<list<dict<str, object>>, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L67)

### `query_async(str sql) -> task<result<list<dict<str, object>>, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L71)

### `query_async(str sql, object args) -> task<result<list<dict<str, object>>, str>>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L75)

### `rollback() -> void`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L95)

### `scalar(str sql) -> result<object, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L79)

### `scalar(str sql, object args) -> result<object, str>`

Метод.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L83)

### `sqlite(str path) -> sqlite`

Конструктор.
Разрешения: `db`.

[Реализация](../../libs/Kern.Lib.Db/Sqlite/SqliteApi.cs#L45)


## table

Тип `table<T>`.

Тип-описание таблицы `table<T>`: колонки соответствуют экземплярным полям T.

### `all() -> result<list<T>, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L428)

### `count() -> result<i64, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L441)

### `create() -> result<i64, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L404)

### `delete(i64 id) -> result<i64, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L424)

### `drop() -> result<i64, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L412)

### `find(i64 id) -> result<T?, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L437)

### `insert(object item) -> result<i64, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L416)

### `migrate() -> result<i64, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L408)

### `name -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L400)

### `query() -> orm_query<T>`

Метод.

Создаёт независимый запрос к таблице без выполнения SQL.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L397)

### `update(object item) -> result<i64, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L420)

### `where(str condition, object args) -> result<list<T>, str>`

Метод.

[Реализация](../../libs/Kern.Lib.Db/Orm/OrmApi.cs#L433)
