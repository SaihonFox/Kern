# Kern.Lib.Backend

[Справочник Kern](README.md) · [Обозначения сигнатур](README.md#обозначения)

Сигнатуры получены из каталога компилятора. Порядок параметров соответствует порядку аргументов вызова.

## Указатель

- [`kern.backend`](#kernbackend)
- [`kern.backend.server`](#kernbackendserver)
- [`app`](#app)
- [`chain`](#chain)
- [`claims`](#claims)
- [`ctx`](#ctx)
- [`jwt`](#jwt)
- [`middleware`](#middleware)
- [`res`](#res)
- [`res_writer`](#res_writer)
- [`route_group`](#route_group)
- [`session`](#session)
- [`socket`](#socket)
- [`sse`](#sse)
- [`work`](#work)

## kern.backend

Модуль `kern.backend`: типы и функции backend-сервера.

### `kern.backend.version() -> str`

Функция.

[Реализация](../../libs/Kern.Lib.Backend/Modules.cs#L13)


## kern.backend.server

Модуль `kern.backend.server` (spec round 21): цикл сервера. Основная форма — `await a.serve()`; свободная функция `serve(a)` оставлена для кода, который импортирует модуль целиком.

### `kern.backend.server.serve(app app) -> task<void>`

Функция.
Разрешения: `net`.

[Реализация](../../libs/Kern.Lib.Backend/Modules.cs#L31)

### `kern.backend.server.version() -> str`

Функция.
Разрешения: `net`.

[Реализация](../../libs/Kern.Lib.Backend/Modules.cs#L26)


## app

Тип `app`.
Родители: `route_group`.

Контроллеры: `#[controller("/users")] type users(...) { #[get("/{id}")] fun show(...) }`. Параметры берутся из пути/query (примитивы) или JSON-тела (остальные типы).

HTTP-сервер: маршруты, middleware, контроллеры, WebSocket и SSE. Цикл запросов выполняется в потоке VM через `await a.serve()`.

OpenAPI: документ по маршрутам, HTTP-маршрут документа и HTML-страница.

Члены типа `app` (маршруты наследуются от `route_group`).

Члены типа `app` для OpenAPI.

### `accept() -> task<work?>`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L603)

### `app() -> app`

Конструктор.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L480)

### `app(i32 port) -> app`

Конструктор.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L484)

### `app(i32 port, str host) -> app`

Конструктор.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L488)

### `connections -> i32 (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L503)

### `controller<T>() -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L573)

### `delete(str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L531)

### `get(str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L515)

### `group(str prefix) -> route_group`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L539)

### `handle(work work) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L607)

### `host -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L494)

### `openapi(str path) -> void`

Метод.

`a.openapi(path)`: отдаёт OpenAPI 3.1 JSON по HTTP-маршрутам.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.OpenApi.cs#L41)

### `openapi(str path, str title, str version) -> void`

Метод.

`a.openapi(path, title, version)`: то же с заголовком и версией.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.OpenApi.cs#L47)

### `openapi_document() -> str`

Метод.

`a.openapi_document()`: документ OpenAPI строкой.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.OpenApi.cs#L61)

### `openapi_document(str title, str version) -> str`

Метод.

`a.openapi_document(title, version)`: документ OpenAPI строкой.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.OpenApi.cs#L67)

### `openapi_ui(str path) -> void`

Метод.

`a.openapi_ui(path)`: самодостаточная HTML-страница документа.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.OpenApi.cs#L72)

### `openapi_ui(str path, str json_path) -> void`

Метод.

`a.openapi_ui(path, json_path)`: HTML-страница, читающая документ по URL.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.OpenApi.cs#L78)

### `patch(str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L527)

### `port -> i32 (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L491)

### `post(str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L519)

### `put(str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L523)

### `quiet -> bool (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L497)

### `quiet = bool value -> void (set)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L500)

### `route(str method, str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L535)

### `scan_controllers() -> i32`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L578)

### `serve() -> task<void>`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L595)

### `services(object container) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L565)

### `sse(str pattern, fun(sse)->void on_open) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L561)

### `sse_broadcast(str route, str event_name, str data) -> i32`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L612)

### `sse_history_redis(str url, str prefix) -> void`

Метод.

До запуска подключает общую историю последних 256 событий SSE каждого маршрута.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L584)

### `static_files(str url_prefix, str directory) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L544)

### `stop() -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L591)

### `swagger_ui(str path) -> void`

Метод.

Страница Swagger UI для /openapi.json. Браузер загружает ресурсы с jsDelivr.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.Swagger.cs#L17)

### `swagger_ui(str path, str json_path) -> void`

Метод.

Страница Swagger UI для указанного документа OpenAPI.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.Swagger.cs#L22)

### `swagger_ui(str path, str json_path, str assets) -> void`

Метод.

Укажите каталог swagger-ui-dist своего сайта для работы без CDN.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.Swagger.cs#L28)

### `use(fun(ctx,chain)->res middleware) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L507)

### `use(middleware middleware) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L511)

### `use_kestrel() -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L588)

### `ws(str pattern, fun(socket)->void on_open, fun(socket,str)->void on_message, fun(socket)->void on_close) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L557)

### `ws(str pattern, fun(socket,str)->void on_message) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L548)

### `ws_broadcast(str route, str text) -> i32`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernApp.cs#L617)


## chain

Тип `chain`.

Цепочка middleware: `n.next()` вызывает следующий слой или обработчик.

### `next() -> res`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernChain.cs#L44)


## claims

Тип `claims`.

Проверенные JWT-claims.

### `exp -> i64 (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernSession.cs#L112)

### `roles -> list<str> (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernSession.cs#L109)

### `sub -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernSession.cs#L105)


## ctx

Тип `ctx`.

Контекст запроса: метод, путь, параметры маршрута, query, заголовки, cookie, тело, пользователь и сессия (spec round 21).

Члены типа `ctx`.

### `body -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L73)

### `cancelled -> bool (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L93)

### `claims -> claims? (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L90)

### `cookie(str name) -> str?`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L105)

### `get<T>(str key) -> T?`

Метод.

Достать значение из контекста; `T?` (nil, если не задано).

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L140)

### `has_role(str role) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L108)

### `header(str name) -> str?`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L102)

### `ip -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L76)

### `json<T>() -> result<T, str>`

Метод.

`ctx.json<T>()`: разобрать JSON тела запроса в `T`.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L114)

### `method -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L67)

### `param(str name) -> str?`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L96)

### `path -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L70)

### `query(str name) -> str?`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L99)

### `roles -> list<str> (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L84)

### `session -> session? (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L87)

### `set(str key, object value) -> void`

Метод.

Положить значение в контекст для последующих middleware/обработчика.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L134)

### `user -> str? (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernCtx.cs#L79)


## jwt

Тип `jwt`.

JWT: `jwt.sign("имя", ["admin"], secret, 3600)`, `jwt.verify(token, secret)`.

### `jwt.sign(str subject, list<str> roles, str secret, i64 ttl_seconds) -> str`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/Jwt.cs#L85)

### `jwt.verify(str token, str secret) -> result<claims, str>`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/Jwt.cs#L90)


## middleware

Тип `middleware`.

Готовый middleware: `a.use(middleware.logger())`. Свой middleware пишется на Kern: `a.use(fun(ctx c, chain n) -> res { n.next() })`.

Встроенные middleware (spec round 21).

### `middleware.basic(str user, str password) -> middleware`

Статический метод.

HTTP Basic; при успехе `ctx.user = имя`.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L83)

### `middleware.bearer(str token) -> middleware`

Статический метод.

`Authorization: Bearer <token>`; при совпадении `ctx.user = "bearer"`.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L73)

### `middleware.cors() -> middleware`

Статический метод.

CORS с origin `*`; preflight (OPTIONS) → 204.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L58)

### `middleware.cors(str origin) -> middleware`

Статический метод.

CORS с указанным origin; preflight (OPTIONS) → 204.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L62)

### `middleware.jwt_auth(str secret) -> middleware`

Статический метод.

Проверяет JWT из Bearer; задаёт `ctx.user`/`ctx.roles`; без токена — 401.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L108)

### `middleware.jwt_optional(str secret) -> middleware`

Статический метод.

Как `jwt_auth`, но без токена пропускает запрос.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L112)

### `middleware.logger() -> middleware`

Статический метод.

Логирует «GET /path 200 3ms».

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L34)

### `middleware.rate_limit(i32 max, i32 seconds) -> middleware`

Статический метод.

Не больше `max` запросов с IP за `seconds` секунд; иначе 429.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L186)

### `middleware.rate_limit_redis(str host, i32 port, str prefix, i32 max, i32 seconds) -> middleware`

Статический метод.

Общий лимит для серверов с одинаковым префиксом. Redis без AUTH и TLS в доверенной сети.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/MiddlewareApi.Redis.cs#L15)

### `middleware.rate_limit_redis(str url, str prefix, i32 max, i32 seconds) -> middleware`

Статический метод.

Общий лимит через Redis по URL `redis://[user:password@]host[:port][/db]` или `rediss://...` с TLS и проверкой сертификата.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/MiddlewareApi.Redis.cs#L31)

### `middleware.recover() -> middleware`

Статический метод.

Ловит panic обработчика и отдаёт 500 JSON-ошибкой.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L44)

### `middleware.require_role(str role) -> middleware`

Статический метод.

Требует роль (после jwt/basic auth): нет пользователя — 401, нет роли — 403.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L130)

### `middleware.sessions() -> middleware`

Статический метод.

Сессии в памяти: cookie `kern_sid`, TTL 30 минут.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L139)

### `middleware.sessions(str path) -> middleware`

Статический метод.

Сессии с сохранением в JSON-файл (`path`); nil — только память.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L144)

### `middleware.sessions_redis(str url, str prefix, i32 ttl_seconds) -> middleware`

Статический метод.

Общие сессии по cookie kern_sid. Срок жизни в секундах продлевается при обращении.

[Реализация](../../libs/Kern.Lib.Backend/Middleware/KernMiddleware.cs#L153)


## res

Тип `res`.

Ответ: `res.json(x)`, `res.text(".")`, `res.send(404, "…")`.

Статические фабрики и члены типа `res`.

### `res.bad_request(str message) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L144)

### `body -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L178)

### `body = str value -> void (set)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L181)

### `content_type -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L172)

### `content_type = str value -> void (set)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L175)

### `cookie(str name, str value) -> res`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L189)

### `cookie(str name, str value, i32 max_age) -> res`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L193)

### `res.error(i32 code, str message) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L140)

### `res.file(str path) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L163)

### `res.forbidden() -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L156)

### `res.forbidden(str message) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L160)

### `header(str name, str value) -> res`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L185)

### `res.html(str body) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L97)

### `res.json(object value) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L114)

### `res.json_status(i32 code, object value) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L119)

### `res.no_content() -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L132)

### `res.not_found() -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L136)

### `res.redirect(str location) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L128)

### `res.send(i32 code, str body) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L124)

### `status -> i32 (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L166)

### `status = i32 value -> void (set)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L169)

### `res.stream(fun(res_writer)->void body) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L110)

### `res.stream(str content_type, fun(res_writer)->void body) -> res`

Статический метод.

Потоковый ответ: `res.stream("text/plain", fun (res_writer w) { w.write("…") })`.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L102)

### `res.text(str body) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L94)

### `res.unauthorized() -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L148)

### `res.unauthorized(str message) -> res`

Статический метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernRes.cs#L152)


## res_writer

Тип `res_writer`.

Потоковая запись HTTP-ответа: `res.stream("text/plain", fun (res_writer w) { w.write("...") })`. Ответ отправляется chunked; клиент может оборвать соединение — тогда .

Члены типа `res_writer`.

### `cancelled -> bool (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernResWriter.cs#L100)

### `close() -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernResWriter.cs#L116)

### `closed -> bool (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernResWriter.cs#L103)

### `flush() -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernResWriter.cs#L113)

### `write(str text) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernResWriter.cs#L106)

### `write_line(str text) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernResWriter.cs#L110)


## route_group

Тип `route_group`.

Группа маршрутов с общим префиксом и middleware. Корень — .

### `delete(str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L301)

### `get(str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L285)

### `group(str prefix) -> route_group`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L309)

### `patch(str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L297)

### `post(str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L289)

### `put(str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L293)

### `route(str method, str pattern, fun(ctx)->res handler) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L305)

### `sse(str pattern, fun(sse)->void on_open) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L331)

### `static_files(str url_prefix, str directory) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L314)

### `use(fun(ctx,chain)->res middleware) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L277)

### `use(middleware middleware) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L281)

### `ws(str pattern, fun(socket)->void on_open, fun(socket,str)->void on_message, fun(socket)->void on_close) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L327)

### `ws(str pattern, fun(socket,str)->void on_message) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Routing/KernGroup.cs#L318)


## session

Тип `session`.

Сессия (идентификатор — cookie `kern_sid`).

### `clear() -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernSession.cs#L82)

### `destroy() -> void`

Метод.

Завершает сессию и сбрасывает cookie при отправке ответа.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernSession.cs#L79)

### `get(str key) -> str?`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernSession.cs#L66)

### `has(str key) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernSession.cs#L75)

### `id -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernSession.cs#L63)

### `remove(str key) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernSession.cs#L72)

### `set(str key, str value) -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Http/KernSession.cs#L69)


## socket

Тип `socket`.

WebSocket-соединение: `s.send("текст")`, `s.query("…")`, `s.close()`.

### `close() -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSocket.cs#L153)

### `header(str name) -> str?`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSocket.cs#L147)

### `id -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSocket.cs#L135)

### `open -> bool (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSocket.cs#L141)

### `path -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSocket.cs#L138)

### `query(str name) -> str?`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSocket.cs#L144)

### `send(str text) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSocket.cs#L150)


## sse

Тип `sse`.

Server-Sent Events: `s.send("tick", "1")`; `s.close()` закрывает поток.

### `close() -> void`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSse.cs#L125)

### `id -> str (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSse.cs#L107)

### `last_event_id -> i64 (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSse.cs#L114)

### `open -> bool (get)`

Свойство.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSse.cs#L110)

### `send(str event_name, str data) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSse.cs#L118)

### `send_data(str data) -> bool`

Метод.

[Реализация](../../libs/Kern.Lib.Backend/Realtime/KernSse.cs#L122)


## work

Тип `work`.

Единица работы сервера: HTTP-запрос или событие WebSocket.
