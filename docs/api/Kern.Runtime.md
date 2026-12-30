# Kern.Runtime

[Справочник Kern](README.md) · [Обозначения сигнатур](README.md#обозначения)

Сигнатуры получены из каталога компилятора. Порядок параметров соответствует порядку аргументов вызова.

## Указатель

- [`kern.ansi`](#kernansi)
- [`kern.auth`](#kernauth)
- [`kern.cli`](#kerncli)
- [`kern.color`](#kerncolor)
- [`kern.config`](#kernconfig)
- [`kern.core`](#kerncore)
- [`kern.crypto`](#kerncrypto)
- [`kern.diff`](#kerndiff)
- [`kern.env`](#kernenv)
- [`kern.image`](#kernimage)
- [`kern.ini`](#kernini)
- [`kern.io`](#kernio)
- [`kern.json`](#kernjson)
- [`kern.log`](#kernlog)
- [`kern.markdown`](#kernmarkdown)
- [`kern.math`](#kernmath)
- [`kern.net`](#kernnet)
- [`kern.num`](#kernnum)
- [`kern.numerics`](#kernnumerics)
- [`kern.path`](#kernpath)
- [`kern.process`](#kernprocess)
- [`kern.random`](#kernrandom)
- [`kern.regex`](#kernregex)
- [`kern.schedule`](#kernschedule)
- [`kern.security`](#kernsecurity)
- [`kern.test`](#kerntest)
- [`kern.text`](#kerntext)
- [`kern.time`](#kerntime)
- [`kern.toml`](#kerntoml)
- [`kern.uuid`](#kernuuid)
- [`kern.validation`](#kernvalidation)
- [`kern.xml`](#kernxml)
- [`kern.yaml`](#kernyaml)
- [`amutex`](#amutex)
- [`array`](#array)
- [`atomic`](#atomic)
- [`attribute_info`](#attribute_info)
- [`benchmark_result`](#benchmark_result)
- [`bigint`](#bigint)
- [`bitmap`](#bitmap)
- [`bitset`](#bitset)
- [`cache`](#cache)
- [`cancel_token`](#cancel_token)
- [`channel`](#channel)
- [`char`](#char)
- [`cli_parser`](#cli_parser)
- [`cli_values`](#cli_values)
- [`collection`](#collection)
- [`complex`](#complex)
- [`compress`](#compress)
- [`conc_dict`](#conc_dict)
- [`conc_list`](#conc_list)
- [`conc_queue`](#conc_queue)
- [`config`](#config)
- [`datetime`](#datetime)
- [`debounce_gate`](#debounce_gate)
- [`decimal`](#decimal)
- [`deque`](#deque)
- [`dict`](#dict)
- [`duration`](#duration)
- [`eigen_result`](#eigen_result)
- [`event`](#event)
- [`expression_node`](#expression_node)
- [`field_change`](#field_change)
- [`field_info`](#field_info)
- [`file`](#file)
- [`frozen_dict`](#frozen_dict)
- [`frozen_list`](#frozen_list)
- [`frozen_set`](#frozen_set)
- [`http`](#http)
- [`http_client`](#http_client)
- [`http_reply`](#http_reply)
- [`lazy`](#lazy)
- [`line_diff`](#line_diff)
- [`list`](#list)
- [`local_date`](#local_date)
- [`local_time`](#local_time)
- [`lock_guard`](#lock_guard)
- [`macro_attr_info`](#macro_attr_info)
- [`macro_ctx`](#macro_ctx)
- [`macro_decl_info`](#macro_decl_info)
- [`macro_field_info`](#macro_field_info)
- [`macro_method_info`](#macro_method_info)
- [`macro_param_info`](#macro_param_info)
- [`markdown_document`](#markdown_document)
- [`method_info`](#method_info)
- [`mock`](#mock)
- [`mutex`](#mutex)
- [`object`](#object)
- [`observable`](#observable)
- [`parallel`](#parallel)
- [`param_info`](#param_info)
- [`pca_result`](#pca_result)
- [`peg_grammar`](#peg_grammar)
- [`pipe`](#pipe)
- [`pipe_stream`](#pipe_stream)
- [`pool`](#pool)
- [`priority_queue`](#priority_queue)
- [`process_handle`](#process_handle)
- [`process_output`](#process_output)
- [`property_info`](#property_info)
- [`queue`](#queue)
- [`rate_limiter`](#rate_limiter)
- [`rational`](#rational)
- [`reflect`](#reflect)
- [`regex`](#regex)
- [`regex_match`](#regex_match)
- [`rgba_color`](#rgba_color)
- [`ring_buffer`](#ring_buffer)
- [`rng`](#rng)
- [`rw_lock`](#rw_lock)
- [`scheduled_job`](#scheduled_job)
- [`secret`](#secret)
- [`semaphore`](#semaphore)
- [`seq`](#seq)
- [`set`](#set)
- [`shared`](#shared)
- [`signal`](#signal)
- [`sorted_dict`](#sorted_dict)
- [`sorted_set`](#sorted_set)
- [`span`](#span)
- [`sparse_matrix`](#sparse_matrix)
- [`stack`](#stack)
- [`stopwatch`](#stopwatch)
- [`str`](#str)
- [`stream`](#stream)
- [`streamreader`](#streamreader)
- [`streamwriter`](#streamwriter)
- [`string_builder`](#string_builder)
- [`svd_result`](#svd_result)
- [`task`](#task)
- [`task_group`](#task_group)
- [`task_queue`](#task_queue)
- [`tasks`](#tasks)
- [`test_generator`](#test_generator)
- [`thread`](#thread)
- [`time_zone`](#time_zone)
- [`type`](#type)
- [`type_builder`](#type_builder)
- [`validation_error`](#validation_error)
- [`validation_result`](#validation_result)
- [`vec2`](#vec2)
- [`vec3`](#vec3)
- [`vec4`](#vec4)
- [`worker`](#worker)
- [`xml_node`](#xml_node)

## kern.ansi

`kern.ansi` (spec §16): ANSI-цвета и стили. Функции возвращают строку с escape-последовательностями; `ansi.strip` убирает их. В перенаправленный вывод цвета не включаются, если не установлен `NO_COLOR`? Наоборот: `supports` сообщает, стоит ли включать цвета (не перенаправленный stdout и нет `NO_COLOR`).

### `kern.ansi.blue(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L28)

### `kern.ansi.bold(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L43)

### `kern.ansi.color256(i32 color, str text) -> str`

Функция.

`color256(n, text)`: 256-цветный передний план.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L65)

### `kern.ansi.cyan(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L34)

### `kern.ansi.dim(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L46)

### `kern.ansi.gray(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L40)

### `kern.ansi.green(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L22)

### `kern.ansi.italic(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L49)

### `kern.ansi.magenta(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L31)

### `kern.ansi.red(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L19)

### `kern.ansi.reset(str text) -> str`

Функция.

`reset(text)`: явно добавить сброс после текста.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L56)

### `kern.ansi.rgb(i32 red, i32 green, i32 blue, str text) -> str`

Функция.

`rgb(r, g, b, text)`: truecolor передний план.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L70)

### `kern.ansi.strip(str text) -> str`

Функция.

`strip(text)`: убрать ANSI-последовательности.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L60)

### `kern.ansi.supports -> bool (get)`

Свойство.

`ansi.supports`: включать ли цвета в текущем процессе.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L75)

### `kern.ansi.underline(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L52)

### `kern.ansi.white(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L37)

### `kern.ansi.yellow(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Ansi/AnsiApi.cs#L25)


## kern.auth

`kern.auth` (spec §16, backend-пакет): секреты, одноразовые коды TOTP/HOTP (RFC 6238/4226, HMAC-SHA1) и случайные токены. Неверный Base32/короткий секрет — по-русски; неверный код — `false`.

### `kern.auth.constant_time_eq(str a, str b) -> bool`

Функция.

`auth.constant_time_eq(a, b)`: сравнение строк постоянного времени.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L146)

### `kern.auth.hotp(str secret, i64 counter) -> str`

Функция.

`auth.hotp(secret, counter)`: 6-значный код RFC 4226.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L94)

### `kern.auth.hotp_verify(str secret, str code, i64 counter) -> bool`

Функция.

`auth.hotp_verify(secret, code, counter)`: проверка без окна.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L104)

### `kern.auth.hotp_verify(str secret, str code, i64 counter, i32 window) -> bool`

Функция.

`auth.hotp_verify(secret, code, counter, window)`: проверка с окном.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L110)

### `kern.auth.secret() -> str`

Функция.

`auth.secret()`: 32 случайных байта в Base32 без паддинга.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L23)

### `kern.auth.secret(i32 nbytes) -> str`

Функция.

`auth.secret(nbytes)`: случайный секрет в Base32 без паддинга.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L28)

### `kern.auth.token() -> str`

Функция.

`auth.token()`: 32 случайных байта в Base64URL без паддинга.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L121)

### `kern.auth.token(i32 nbytes) -> str`

Функция.

`auth.token(nbytes)`: случайный токен в Base64URL без паддинга.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L127)

### `kern.auth.token_hex() -> str`

Функция.

`auth.token_hex()`: 16 случайных байтов в hex нижнего регистра.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L135)

### `kern.auth.token_hex(i32 nbytes) -> str`

Функция.

`auth.token_hex(nbytes)`: случайные байты в hex нижнего регистра.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L140)

### `kern.auth.totp(str secret) -> str`

Функция.

`auth.totp(secret)`: 6-значный код для текущего времени (период 30 с).

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L34)

### `kern.auth.totp(str secret, i64 unix_time) -> str`

Функция.

`auth.totp(secret, unix_time)`: 6-значный код на момент времени.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L40)

### `kern.auth.totp_url(str issuer, str account, str secret) -> str`

Функция.

`auth.totp_url(issuer, account, secret)`: otpauth-ссылка (6 цифр, 30 с).

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L70)

### `kern.auth.totp_url(str issuer, str account, str secret, i32 digits, i32 period) -> str`

Функция.

`auth.totp_url(issuer, account, secret, digits, period)`: otpauth-ссылка.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L76)

### `kern.auth.totp_verify(str secret, str code) -> bool`

Функция.

`auth.totp_verify(secret, code)`: проверка с окном 1 (предыдущий/следующий период). Сравнение постоянного времени.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L53)

### `kern.auth.totp_verify(str secret, str code, i32 window) -> bool`

Функция.

`auth.totp_verify(secret, code, window)`: проверка с окном счётчиков.

[Реализация](../../src/Kern.Runtime/Auth/AuthApi.cs#L59)


## kern.cli

Модуль `kern.cli`: аргументы процесса и фабрика парсера.

### `kern.cli.args() -> list<str>`

Функция.

`cli.args() -> list<str>`: аргументы без имени программы.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L423)

### `kern.cli.parser(str name, str description) -> cli_parser`

Функция.

`cli.parser(name, description)`: новый парсер.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L428)


## kern.color

### `kern.color.hex(str text) -> rgba_color`

Функция.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L20)

### `kern.color.hsl(f64 hue, f64 saturation, f64 lightness) -> rgba_color`

Функция.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L60)

### `kern.color.hsv(f64 hue, f64 saturation, f64 value) -> rgba_color`

Функция.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L67)

### `kern.color.oklch(f64 lightness, f64 chroma, f64 hue) -> rgba_color`

Функция.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L74)

### `kern.color.rgb(i32 red, i32 green, i32 blue) -> rgba_color`

Функция.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L31)

### `kern.color.rgba(i32 red, i32 green, i32 blue, i32 alpha) -> rgba_color`

Функция.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L35)


## kern.config

Модуль `kern.config`: загрузка и разбор (spec §16).

### `kern.config.empty() -> config`

Функция.

`config.empty()`: пустой конфиг.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L169)

### `kern.config.from_str(str text, str format) -> result<config,str>`

Функция.

`config.from_str(text, format) -> result<config, str>`.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L198)

### `kern.config.load<T>(str path) -> result<T, str>`

Функция.
Разрешения: `fs.read`.

Загружает файл и привязывает поля к объявленному типу.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.Typed.cs#L20)

### `kern.config.load(str path) -> result<config,str>`

Функция.
Разрешения: `fs.read`.

`config.load(path) -> result<config, str>`: формат по расширению.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L175)

### `kern.config.load<T>(str path, T defaults) -> result<T, str>`

Функция.
Разрешения: `fs.read`.

Загружает файл поверх значений по умолчанию.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.Typed.cs#L35)

### `kern.config.load<T>(str path, T defaults, str env_prefix) -> result<T, str>`

Функция.
Разрешения: `fs.read`.

Применяет значения по умолчанию, затем файл, затем окружение.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.Typed.cs#L43)

### `kern.config.load<T>(str path, str env_prefix) -> result<T, str>`

Функция.
Разрешения: `fs.read`.

Загружает файл с переопределениями из окружения.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.Typed.cs#L27)

### `kern.config.reload_if_changed(str path, config current) -> result<bool,str>`

Функция.
Разрешения: `fs.read`.

`config.reload_if_changed(path, current)` перечитывает файл и обновляет текущий объект только при изменении ключей, их порядка или значений. При ошибке оставляет прежние настройки. Вызывайте периодически для отслеживания изменений.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.Reload.cs#L18)


## kern.core

Модуль `kern.core`: базовый ввод-вывод, panic, пауза и выход (spec §19, ROADMAP M6). Консоль всегда UTF-8, настройка — в CLI.

### `kern.core.delay(i32 milliseconds) -> task<void>`

Функция.

[Реализация](../../src/Kern.Runtime/Core/CoreModule.cs#L35)

### `kern.core.eprintln(object value) -> void`

Функция.

[Реализация](../../src/Kern.Runtime/Core/CoreModule.cs#L26)

### `kern.core.exit(i32 code) -> never`

Функция.

[Реализация](../../src/Kern.Runtime/Core/CoreModule.cs#L41)

### `kern.core.format(object value) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Core/CoreModule.cs#L52)

### `kern.core.format(object value, str spec) -> str`

Функция.

`format(value, spec)` для интерполяции `f"${value:spec}"` (spec §3).

[Реализация](../../src/Kern.Runtime/Core/CoreModule.cs#L65)

### `kern.core.panic(str message) -> never`

Функция.

[Реализация](../../src/Kern.Runtime/Core/CoreModule.cs#L31)

### `kern.core.print(object value) -> void`

Функция.

[Реализация](../../src/Kern.Runtime/Core/CoreModule.cs#L17)

### `kern.core.println() -> void`

Функция.

[Реализация](../../src/Kern.Runtime/Core/CoreModule.cs#L23)

### `kern.core.println(object value) -> void`

Функция.

[Реализация](../../src/Kern.Runtime/Core/CoreModule.cs#L20)

### `kern.core.to_debug(object value) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Core/CoreModule.cs#L60)

### `kern.core.to_str(object value) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Core/CoreModule.cs#L56)


## kern.crypto

`kern.crypto` (spec §16, раунд 5): хеши, HMAC, Base64, случайный hex и пароли (PBKDF2). Хеши возвращаются строчным hex; ошибки декодирования — `Err`.

### `kern.crypto.base64_decode(str text) -> result<str,str>`

Функция.

`crypto.base64_decode(text)`: обратное преобразование.

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L60)

### `kern.crypto.base64_encode(str text) -> str`

Функция.

`crypto.base64_encode(text)`: Base64 UTF-8.

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L55)

### `kern.crypto.hash_password(collection<u8> password) -> str`

Функция.

`crypto.hash_password(password: collection<u8>)`: пароль уже в байтах.

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L101)

### `kern.crypto.hash_password(str password) -> str`

Функция.

`crypto.hash_password(password)`: PBKDF2-SHA256, формат `pbkdf2$итерации$соль$хеш` (соль и хеш — Base64).

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L86)

### `kern.crypto.hmac_sha256(str key, str text) -> str`

Функция.

`crypto.hmac_sha256(key, text)`: hex HMAC-SHA-256.

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L41)

### `kern.crypto.md5(str text) -> str`

Функция.

`crypto.md5(text)`: hex MD5 (совместимость; для паролей не использовать).

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L24)

### `kern.crypto.random_hex(i32 bytes) -> str`

Функция.

`crypto.random_hex(bytes)`: hex из криптостойких случайных байтов.

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L74)

### `kern.crypto.sha1(str text) -> str`

Функция.

`crypto.sha1(text)`: hex SHA-1.

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L28)

### `kern.crypto.sha256(str text) -> str`

Функция.

`crypto.sha256(text)`: hex SHA-256.

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L32)

### `kern.crypto.sha512(str text) -> str`

Функция.

`crypto.sha512(text)`: hex SHA-512.

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L36)

### `kern.crypto.verify_password(collection<u8> password, str hash) -> bool`

Функция.

`crypto.verify_password(password: collection<u8>, hash)`.

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L146)

### `kern.crypto.verify_password(str password, str hash) -> bool`

Функция.

`crypto.verify_password(password, hash)`: проверка формата `hash_password`.

[Реализация](../../src/Kern.Runtime/Crypto/CryptoApi.cs#L131)


## kern.diff

### `kern.diff.lines(str before, str after) -> line_diff`

Функция.

[Реализация](../../src/Kern.Runtime/Diff/DiffApi.cs#L52)

### `kern.diff.objects(object before, object after) -> list<field_change>`

Функция.

Сравнивает поля сериализуемых значений. Значения представлены JSON, отсутствующее поле — пустой строкой.

[Реализация](../../src/Kern.Runtime/Diff/DiffApi.cs#L57)


## kern.env

Модуль `kern.env` (spec §16, раунд 4): переменные окружения, имя ОС и текущий каталог. `env.os`/`env.cwd` — свойства (короткие имена, spec §16), а не функции; `env.get` возвращает `str?`, чтобы отсутствие переменной было видно явно.

### `kern.env.cwd -> str (get)`

Свойство.

`env.cwd`: текущий рабочий каталог процесса.

[Реализация](../../src/Kern.Runtime/Env/EnvApi.cs#L44)

### `kern.env.get(str name) -> str?`

Функция.

`env.get(name) -> str?`: значение переменной или `nil`.

[Реализация](../../src/Kern.Runtime/Env/EnvApi.cs#L16)

### `kern.env.get_or(str name, str fallback) -> str`

Функция.

`env.get_or(name, fallback) -> str`: значение или запасная строка.

[Реализация](../../src/Kern.Runtime/Env/EnvApi.cs#L22)

### `kern.env.home -> str (get)`

Свойство.

`env.home`: домашний каталог пользователя.

[Реализация](../../src/Kern.Runtime/Env/EnvApi.cs#L49)

### `kern.env.os -> str (get)`

Свойство.

`env.os`: `windows`, `linux`, `macos` или `freebsd`.

[Реализация](../../src/Kern.Runtime/Env/EnvApi.cs#L34)

### `kern.env.set(str name, str value) -> void`

Функция.

`env.set(name, value)`: записать переменную; `nil` удаляет её (`str?` в параметре, spec §3).

[Реализация](../../src/Kern.Runtime/Env/EnvApi.cs#L30)


## kern.image

### `kern.image.create(i32 width, i32 height, rgba_color background) -> bitmap`

Функция.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L28)

### `kern.image.exif(str path) -> result<list<str>,str>`

Функция.
Разрешения: `fs.read`.

Теги EXIF из файла в виде строк с именем секции и тега.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L38)

### `kern.image.open(str path) -> result<bitmap,str>`

Функция.
Разрешения: `fs.read`.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L55)


## kern.ini

`kern.ini` (spec §16): INI-файлы с секциями `[name]`, парами `key = value` и комментариями `;`/`#`. Значения хранятся строками.

### `kern.ini.parse(str text) -> result<dict<str, dict<str, str>>, str>`

Функция.

`ini.parse(text)`: секции → словарь; глобальные ключи — секция `""`.

[Реализация](../../src/Kern.Runtime/Ini/IniApi.cs#L22)

### `kern.ini.to_str(object data) -> str`

Функция.

`ini.to_str(data)`: обратная запись секций.

[Реализация](../../src/Kern.Runtime/Ini/IniApi.cs#L71)


## kern.io

Модуль `kern.io`: консольный ввод (spec §19, ROADMAP M6).

Фабрики потоков в модуле `kern.io` (spec §18c).

### `kern.io.eof() -> bool`

Функция.

[Реализация](../../src/Kern.Runtime/IO/ConsoleModule.cs#L19)

### `kern.io.flush() -> void`

Функция.

[Реализация](../../src/Kern.Runtime/IO/ConsoleModule.cs#L24)

### `kern.io.read() -> str`

Функция.

[Реализация](../../src/Kern.Runtime/IO/ConsoleModule.cs#L15)

### `kern.io.readln() -> str`

Функция.

[Реализация](../../src/Kern.Runtime/IO/ConsoleModule.cs#L11)

### `kern.io.streamreader(str path) -> streamreader`

Функция.

`streamreader(path)`: открыть файл на чтение, UTF-8.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L227)

### `kern.io.streamwriter(str path) -> streamwriter`

Функция.

`streamwriter(path)`: открыть файл на запись (перезапись), UTF-8 без BOM.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L212)


## kern.json

`kern.json` (spec §16, раунд 4): сериализация значений Kern в JSON и разбор обратно. Имена полей берутся из `TypeDef.Fields`; `from_str<T>` получает reified-тип через `[KernTypeArgs]` и строит объект нужного Kern-типа. Ошибки разбора — `Err` с русским текстом, а не паника.

### `kern.json.from_str<T>(str text) -> result<T, str>`

Функция.

`json.from_str<T>(text)`: разобрать JSON в значение типа `T`. Тип приходит reified-аргументом (generic-параметр C# не используется телом).

[Реализация](../../src/Kern.Runtime/Json/JsonApi.cs#L75)

### `kern.json.parse(str text) -> result<object,str>`

Функция.

`json.parse(text)`: разобрать JSON в значение Kern. Объекты становятся `dict<str, object>`, массивы — `list<object>`, числа — `i64`/`f64`.

[Реализация](../../src/Kern.Runtime/Json/JsonApi.cs#L52)

### `kern.json.patch(str document, str operations) -> result<str,str>`

Функция.

Применить RFC 6902 к копии документа.

[Реализация](../../src/Kern.Runtime/Json/JsonApi.Tools.cs#L23)

### `kern.json.query(str document, str path) -> result<str,str>`

Функция.

JSONPath по тексту документа. Результат — текст массива всех совпадений.

[Реализация](../../src/Kern.Runtime/Json/JsonApi.Tools.cs#L15)

### `kern.json.to_str(object value) -> str`

Функция.

`json.to_str(value)`: компактный JSON (кириллица без \u-экранирования).

[Реализация](../../src/Kern.Runtime/Json/JsonApi.cs#L39)

### `kern.json.to_str_pretty(object value) -> str`

Функция.

`json.to_str_pretty(value)`: JSON с отступами.

[Реализация](../../src/Kern.Runtime/Json/JsonApi.cs#L44)

### `kern.json.validate_schema(str document, str schema) -> result<bool,str>`

Функция.

Проверить документ по JSON Schema. Несоответствие даёт Ok(false), ошибки чтения — Err.

[Реализация](../../src/Kern.Runtime/Json/JsonApi.Tools.cs#L33)


## kern.log

`kern.log` (spec §16, раунд 27): глобальный логгер процесса. Уровень по умолчанию — `info`, вывод — в `stderr`. Строка имеет вид `2026-11-02T12:34:56.789Z INFO текст`, сообщения ниже уровня отбрасываются. Запись защищена одним замком: логгер общий для всех потоков процесса.

### `kern.log.close() -> void`

Функция.

`log.close()`: закрыть файл; вывод возвращается в `stderr`.

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L132)

### `kern.log.debug(str message) -> void`

Функция.

`log.debug(msg)`.

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L159)

### `kern.log.error(str message) -> void`

Функция.

`log.error(msg)`.

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L183)

### `kern.log.info(str message) -> void`

Функция.

`log.info(msg)`.

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L167)

### `kern.log.level -> str (get)`

Свойство.

`log.level`: текущий уровень (`trace|debug|info|warn|error|off`).

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L48)

### `kern.log.level = str value -> void (set)`

Свойство.

Сеттер свойства `log.level` (spec §16).

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L57)

### `kern.log.log(str level, str message) -> void`

Функция.

`log.log(level, msg)`: записать сообщение с явным уровнем.

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L143)

### `kern.log.set_level(str value) -> void`

Функция.

`log.set_level(s)`: сменить уровень; неизвестный — паника.

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L66)

### `kern.log.to_file(str path) -> result<bool, str>`

Функция.
Разрешения: `fs.write`.

`log.to_file(path) -> result<bool, str>`: дозапись в файл (создаётся при отсутствии). `Ok(true)` — файл открыт; ошибка открытия — `Err`.

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L104)

### `kern.log.to_stderr() -> void`

Функция.

`log.to_stderr()`: писать в поток ошибок (поведение по умолчанию).

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L75)

### `kern.log.to_stdout() -> void`

Функция.

`log.to_stdout()`: писать в стандартный вывод.

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L87)

### `kern.log.trace(str message) -> void`

Функция.

`log.trace(msg)`.

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L151)

### `kern.log.warn(str message) -> void`

Функция.

`log.warn(msg)`.

[Реализация](../../src/Kern.Runtime/Logging/LogApi.cs#L175)


## kern.markdown

### `kern.markdown.parse(str text) -> markdown_document`

Функция.

[Реализация](../../src/Kern.Runtime/Markdown/MarkdownApi.cs#L19)

### `kern.markdown.to_html(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Markdown/MarkdownApi.cs#L22)

### `kern.markdown.to_text(str text) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Markdown/MarkdownApi.cs#L25)


## kern.math

Модуль `kern.math` (spec §19). Внутри пространства имён `Kern.Runtime.Math` системная математика вызывается только как `System.Math.X`.

### `kern.math.abs(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L20)

### `kern.math.abs(i32 value) -> i32`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L14)

### `kern.math.abs(i64 value) -> i64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L17)

### `kern.math.acos(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L88)

### `kern.math.asin(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L85)

### `kern.math.atan(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L91)

### `kern.math.atan2(f64 y, f64 x) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L94)

### `kern.math.cbrt(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L58)

### `kern.math.ceil(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L100)

### `kern.math.clamp(f64 value, f64 minimum, f64 maximum) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L46)

### `kern.math.clamp(i32 value, i32 minimum, i32 maximum) -> i32`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L42)

### `kern.math.cos(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L79)

### `kern.math.e() -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L119)

### `kern.math.exp(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L64)

### `kern.math.floor(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L97)

### `kern.math.hypot(f64 left, f64 right) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L113)

### `kern.math.is_inf(f64 value) -> bool`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L127)

### `kern.math.is_nan(f64 value) -> bool`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L123)

### `kern.math.log(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L67)

### `kern.math.log10(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L73)

### `kern.math.log2(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L70)

### `kern.math.max(f64 left, f64 right) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L38)

### `kern.math.max(i32 left, i32 right) -> i32`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L32)

### `kern.math.max(i64 left, i64 right) -> i64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L35)

### `kern.math.min(f64 left, f64 right) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L29)

### `kern.math.min(i32 left, i32 right) -> i32`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L23)

### `kern.math.min(i64 left, i64 right) -> i64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L26)

### `kern.math.pi() -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L116)

### `kern.math.pow(f64 value, f64 exponent) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L61)

### `kern.math.round(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L103)

### `kern.math.round(f64 value, i32 digits) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L107)

### `kern.math.sign(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L52)

### `kern.math.sign(i32 value) -> i32`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L49)

### `kern.math.sin(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L76)

### `kern.math.sqrt(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L55)

### `kern.math.tan(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L82)

### `kern.math.to_f64(i32 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L135)

### `kern.math.to_i32(f64 value) -> i32`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L131)

### `kern.math.truncate(f64 value) -> f64`

Функция.

[Реализация](../../src/Kern.Runtime/Math/MathModule.cs#L110)


## kern.net

`kern.net` (spec §16): имя хоста, разрешение имён и проверка TCP-доступности. Полноценный сокет-клиент не входит в этот модуль; HTTP — в `kern.http`.

### `kern.net.hostname() -> str`

Функция.
Разрешения: `net`.

`net.hostname()`: имя текущего хоста.

[Реализация](../../src/Kern.Runtime/Net/NetApi.cs#L19)

### `kern.net.ip_of(str host) -> str?`

Функция.
Разрешения: `net`.

`net.ip_of(host)`: первый адрес или `nil`.

[Реализация](../../src/Kern.Runtime/Net/NetApi.cs#L41)

### `kern.net.is_reachable(str host, i32 port, i32 timeout_ms) -> bool`

Функция.
Разрешения: `net`.

`net.is_reachable(host, port, timeout_ms)`: TCP-соединение за указанное время.

[Реализация](../../src/Kern.Runtime/Net/NetApi.cs#L62)

### `kern.net.local_addresses() -> list<str>`

Функция.
Разрешения: `net`.

`net.local_addresses()`: адреса текущей машины.

[Реализация](../../src/Kern.Runtime/Net/NetApi.cs#L56)

### `kern.net.resolve(str host) -> list<str>`

Функция.
Разрешения: `net`.

`net.resolve(host)`: IP-адреса хоста (IPv4 и IPv6).

[Реализация](../../src/Kern.Runtime/Net/NetApi.cs#L25)


## kern.num

Общие собственные значения `kern.num` (продолжение ).

`kern.num`: числа, векторы, матрицы, статистика, интерполяция, интегрирование, поиск корней и FFT. Комплексное число — нативный тип `complex` (re/im, операторы, `abs`, `conjugate`); матрица — `list<list<f64>>`, вектор — `list<f64>`. FFT возвращает перемежающиеся re/im пары.

Разреженные матрицы `kern.num` (продолжение ).

### `kern.num.correlation(object xs, object ys) -> f64`

Функция.

`correlation(xs, ys)`: коэффициент корреляции Пирсона.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L62)

### `kern.num.det(object matrix) -> f64`

Функция.

`det(a)`: определитель квадратной матрицы (Гаусс с выбором ведущего элемента).

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L203)

### `kern.num.dot_product(object a, object b) -> f64`

Функция.

`dot_product(a, b)`: скалярное произведение.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L103)

### `kern.num.eigen(object matrix) -> eigen_result`

Функция.

`eigen(a[, iterations])`: собственные значения и векторы действительной матрицы (не обязательно симметричной). Результат `eigen_result` с полями `values` и `vectors`; для симметричных матриц по-прежнему есть `eigen_symmetric`.

[Реализация](../../src/Kern.Runtime/Num/GeneralEigen.cs#L51)

### `kern.num.eigen(object matrix, i32 iterations) -> eigen_result`

Функция.

`eigen(a, iterations)`: QR-алгоритм с ограничением числа шагов.

[Реализация](../../src/Kern.Runtime/Num/GeneralEigen.cs#L56)

### `kern.num.eigen_symmetric(object matrix) -> list<list<f64>>`

Функция.

`eigen_symmetric(a[, iterations])`: собственные значения и векторы симметричной матрицы (метод Якоби). Результат `[values, vectors]`: значения по возрастанию, строки `vectors` — соответствующие единичные векторы.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L351)

### `kern.num.eigen_symmetric(object matrix, i32 iterations) -> list<list<f64>>`

Функция.

`eigen_symmetric(a, iterations)`: метод Якоби с числом проходов.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L357)

### `kern.num.fft(object values) -> list<f64>`

Функция.

`fft(xs)`: дискретное преобразование Фурье; результат — re, im, re, im…

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L499)

### `kern.num.identity(i32 size) -> list<list<f64>>`

Функция.

`identity(n)`: единичная матрица n×n.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L154)

### `kern.num.integrate(object function, f64 a, f64 b) -> f64`

Функция.

`integrate(f, a, b)`: интеграл методом Симпсона (1000 шагов).

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L451)

### `kern.num.integrate(object function, f64 a, f64 b, i32 steps) -> f64`

Функция.

`integrate(f, a, b, steps)`: интеграл методом Симпсона.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L456)

### `kern.num.interpolate(object xs, object ys, f64 x) -> f64`

Функция.

`interpolate(xs, ys, x)`: линейная интерполяция (с зажимом краёв).

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L435)

### `kern.num.inverse(object matrix) -> list<list<f64>>`

Функция.

`inverse(a)`: обратная матрица (Гаусс—Жордан); вырождённая — паника.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L237)

### `kern.num.least_squares(object matrix, object vector) -> list<f64>`

Функция.

Минимизирует норму A·x − b для матрицы m×n полного столбцового ранга, m ≥ n. Возвращает n коэффициентов. Некорректные размеры или вырожденная система вызывают панику.

[Реализация](../../src/Kern.Runtime/Num/NumApi.LeastSquares.cs#L17)

### `kern.num.least_squares_svd(object matrix, object vector) -> list<f64>`

Функция.

Решение наименьших квадратов минимальной нормы для прямоугольной матрицы любого ранга.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Decomposition.cs#L90)

### `kern.num.matmul(object a, object b) -> list<list<f64>>`

Функция.

`matmul(a, b)`: произведение матриц.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L134)

### `kern.num.matrix_rank(object matrix) -> i32`

Функция.

`matrix_rank(a[, eps])`: ранг матрицы (ступенчатый вид, порог 1e-12).

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L275)

### `kern.num.matrix_rank(object matrix, f64 epsilon) -> i32`

Функция.

`matrix_rank(a, eps)`: ранг с явным порогом.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L280)

### `kern.num.mean(object values) -> f64`

Функция.

`mean(xs)`: среднее арифметическое.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L20)

### `kern.num.median(object values) -> f64`

Функция.

`median(xs)`: медиана (среднее двух центральных для чётной длины).

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L30)

### `kern.num.minimize(fun(f64)->f64 function, f64 left, f64 right) -> f64`

Функция.

Аргумент минимума унимодальной функции на отрезке. Метод золотого сечения.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Decomposition.cs#L50)

### `kern.num.pca(object matrix, i32 count) -> pca_result`

Функция.

Метод главных компонент. Строки — наблюдения, столбцы — признаки. Центрирование без масштабирования.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Decomposition.cs#L130)

### `kern.num.qr(object matrix) -> list<list<list<f64>>>`

Функция.

QR-разложение отражениями Хаусхолдера. Для матрицы m×n и k = min(m, n) возвращает [Q, R] размеров m×k и k×n. Столбцы Q ортонормированы, R верхнетрапециевидная. Допускаются линейно зависимые столбцы.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L316)

### `kern.num.regression(object xs, object ys) -> list<f64>`

Функция.

`regression(xs, ys)`: `[наклон, сдвиг]` линейной регрессии.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L82)

### `kern.num.root(object function, f64 a, f64 b) -> f64`

Функция.

`root(f, a, b)`: корень на отрезке методом бисекции (100 итераций).

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L470)

### `kern.num.root(object function, f64 a, f64 b, i32 iterations) -> f64`

Функция.

`root(f, a, b, iterations)`: корень методом бисекции.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L475)

### `kern.num.solve(object matrix, object vector) -> list<f64>`

Функция.

`solve(a, b)`: решение системы A·x = b методом Гаусса.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L170)

### `kern.num.sparse(i32 rows, i32 columns, object entries) -> sparse_matrix`

Функция.

`sparse(rows, cols, entries)`: разреженная матрица `rows×cols` из COO-троек `[строка, столбец, значение]`. Повторяющиеся координаты складываются, нули не хранятся; координаты и размеры проверяются.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Sparse.cs#L16)

### `kern.num.stdev(object values) -> f64`

Функция.

`stdev(xs)`: выборочное стандартное отклонение.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L57)

### `kern.num.svd(object matrix) -> svd_result`

Функция.

Экономичное SVD. Столбцы U и строки Vt соответствуют сингулярным числам по убыванию.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Decomposition.cs#L85)

### `kern.num.transpose(object matrix) -> list<list<f64>>`

Функция.

`transpose(a)`: транспонирование матрицы.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L117)

### `kern.num.variance(object values) -> f64`

Функция.

`variance(xs)`: выборочная дисперсия.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L41)

### `kern.num.variance(object values, bool sample) -> f64`

Функция.

`variance(xs, sample)`: дисперсия (sample=false — генеральная).

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L46)


## kern.numerics

Модуль `kern.numerics`: фабрики `decimal(...)` и `bigint(...)`.

### `kern.numerics.bigint(i64 value) -> bigint`

Функция.

`bigint(n)`: из целого.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L230)

### `kern.numerics.bigint(str text) -> bigint`

Функция.

`bigint(text)`: разбор целого произвольной точности.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L221)

### `kern.numerics.decimal(f64 value) -> decimal`

Функция.

`decimal(x)`: из дробного.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L215)

### `kern.numerics.decimal(i64 value) -> decimal`

Функция.

`decimal(n)`: из целого.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L210)

### `kern.numerics.decimal(str text) -> decimal`

Функция.

`decimal(text)`: разбор точного числа; ошибка — русская паника.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L201)


## kern.path

`kern.path` (spec §16, раунд 27): чисто лексические операции над путями. Файловую систему не трогают, поэтому возвращают обычные значения и не паникуют.

### `kern.path.absolute(str path) -> str`

Функция.

`path.absolute(p)`: абсолютная форма относительно текущего каталога.

[Реализация](../../src/Kern.Runtime/IO/PathApi.cs#L39)

### `kern.path.dir_name(str path) -> str`

Функция.

`path.dir_name(p)`: каталог пути; у корня/пустого — пустая строка.

[Реализация](../../src/Kern.Runtime/IO/PathApi.cs#L23)

### `kern.path.ext(str path) -> str`

Функция.

`path.ext(p)`: расширение вместе с точкой (`.txt`), иначе пусто.

[Реализация](../../src/Kern.Runtime/IO/PathApi.cs#L31)

### `kern.path.file_name(str path) -> str`

Функция.

`path.file_name(p)`: имя файла с расширением.

[Реализация](../../src/Kern.Runtime/IO/PathApi.cs#L27)

### `kern.path.is_absolute(str path) -> bool`

Функция.

`path.is_absolute(p)`: абсолютный ли путь.

[Реализация](../../src/Kern.Runtime/IO/PathApi.cs#L35)

### `kern.path.join(str first, str second) -> str`

Функция.

`path.join(a, b)`: склеить два сегмента с разделителем платформы.

[Реализация](../../src/Kern.Runtime/IO/PathApi.cs#L14)

### `kern.path.join3(str first, str second, str third) -> str`

Функция.

`path.join(a, b, c)`: склеить три сегмента.

[Реализация](../../src/Kern.Runtime/IO/PathApi.cs#L19)

### `kern.path.normalize(str path) -> str`

Функция.

`path.normalize(p)`: убрать `.`/`..` и лишние разделители, не делая путь абсолютным (для абсолютного входа результат тоже лексически канонический).

[Реализация](../../src/Kern.Runtime/IO/PathApi.cs#L47)

### `kern.path.relative(str base, str target) -> str`

Функция.

Путь от каталога base к target. Для разных корней возвращает абсолютный target.

[Реализация](../../src/Kern.Runtime/IO/PathApi.cs#L53)

### `kern.path.with_extension(str path, str extension) -> str`

Функция.

Меняет расширение имени файла; пустое расширение удаляет его.

[Реализация](../../src/Kern.Runtime/IO/PathApi.cs#L58)


## kern.process

`kern.process` (spec §16, раунд 27): запуск процессов. Ненулевой код возврата — не ошибка; `Err` только если процесс не удалось запустить.

### `kern.process.run(str command, list<str> arguments) -> result<process_output,str>`

Функция.
Разрешения: `process`.

`process.run(cmd, args) -> result<process_output, str>`.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L202)

### `kern.process.run_in(str directory, str command, list<str> arguments) -> result<process_output,str>`

Функция.
Разрешения: `process`.

`process.run_in(dir, cmd, args)`: запуск в указанном каталоге.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L211)

### `kern.process.shell(str line) -> result<process_output,str>`

Функция.
Разрешения: `process`.

`process.shell(line)`: строка для командной оболочки платформы.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L216)

### `kern.process.spawn(str command, list<str> arguments) -> process_handle`

Функция.
Разрешения: `process`.

`process.spawn(cmd, args) -> process_handle`.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L225)

### `kern.process.which(str name) -> str?`

Функция.
Разрешения: `process`.

`process.which(name) -> str?`: полный путь к исполняемому файлу.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L245)


## kern.random

`kern.random` (spec §16): криптостойкие значения по умолчанию и явный детерминированный генератор `rng`. Один seed даёт одну и ту же последовательность (xorshift64), поэтому им можно пользоваться в тестах.

### `kern.random.bool() -> bool`

Функция.

`random.bool()`: равновероятные `true`/`false`.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L66)

### `kern.random.bytes(i32 count) -> list<u8>`

Функция.

`random.bytes(n)`: n криптостойких байт.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L73)

### `kern.random.choice<T>(list<T> items) -> T`

Функция.

`random.choice(items)`: случайный элемент; пустой список — panic.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L90)

### `kern.random.f64() -> f64`

Функция.

`random.f64()`: `[0, 1)`.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L61)

### `kern.random.hex(i32 count) -> str`

Функция.

`random.hex(n)`: 2n hex-символов (нижний регистр).

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L83)

### `kern.random.i32() -> i32`

Функция.

`random.i32()`: любой `i32`.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L23)

### `kern.random.i32(i32 max) -> i32`

Функция.

`random.i32(max)`: `[0, max)`.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L29)

### `kern.random.i32(i32 min, i32 max) -> i32`

Функция.

`random.i32(min, max)`: `[min, max)`.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L38)

### `kern.random.i64() -> i64`

Функция.

`random.i64()`: любой `i64`.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L46)

### `kern.random.i64(i64 max) -> i64`

Функция.

`random.i64(max)`: `[0, max)`.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L51)

### `kern.random.i64(i64 min, i64 max) -> i64`

Функция.

`random.i64(min, max)`: `[min, max)`.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L56)

### `kern.random.rng(i64 seed) -> rng`

Функция.

`random.rng(seed)`: детерминированный генератор.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L110)

### `kern.random.sample<T>(list<T> items, i32 count) -> list<T>`

Функция.

`random.sample(items, n)`: n разных элементов в случайном порядке.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L104)

### `kern.random.shuffle<T>(list<T> items) -> list<T>`

Функция.

`random.shuffle(items)`: копия в случайном порядке.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L97)


## kern.regex

Модуль `kern.regex` (spec §18c): фабрики `regex(шаблон[, флаги])` и `try_new(шаблон[, флаги])`. Неверный шаблон в `regex` — по-русски; `try_new` возвращает `nil`.

### `kern.regex.escape(str text) -> str`

Функция.

`escape(text)`: экранировать спецсимволы регулярного выражения.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L240)

### `kern.regex.regex(str pattern) -> regex`

Функция.

`regex(pattern)`: скомпилировать шаблон без флагов.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L221)

### `kern.regex.regex(str pattern, str flags) -> regex`

Функция.

`regex(pattern, flags)`: скомпилировать шаблон с флагами `imsx`.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L226)

### `kern.regex.try_new(str pattern) -> regex?`

Функция.

`try_new(pattern)`: `nil` вместо паники при неверном шаблоне.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L231)

### `kern.regex.try_new(str pattern, str flags) -> regex?`

Функция.

`try_new(pattern, flags)`: `nil` при неверном шаблоне или флаге.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L236)


## kern.schedule

Периодические вызовы в цикле событий VM. Календарное время задаётся в UTC.

### `kern.schedule.cron(str expression, fun()->void callback) -> scheduled_job`

Функция.

Повторяет вызов по пяти полям Cronos (минута, час, день, месяц, день недели) в UTC.

[Реализация](../../src/Kern.Runtime/Schedule/ScheduleApi.cs#L37)

### `kern.schedule.daily(str time, fun()->void callback) -> scheduled_job`

Функция.

Вызывает функцию ежедневно по времени UTC в формате ЧЧ:ММ.

[Реализация](../../src/Kern.Runtime/Schedule/ScheduleApi.cs#L27)

### `kern.schedule.every(duration interval, fun()->void callback) -> scheduled_job`

Функция.

Повторяет вызов через заданный интервал после завершения предыдущего. Первый запуск после интервала.

[Реализация](../../src/Kern.Runtime/Schedule/ScheduleApi.cs#L18)

### `kern.schedule.next_cron(str expression, datetime after) -> datetime`

Функция.

Ближайшее совпадение UTC строго после указанного момента. Не запускает задание.

[Реализация](../../src/Kern.Runtime/Schedule/ScheduleApi.cs#L42)


## kern.security

Перегрузки `kern.security` с байтовыми ключами и seed: `list<u8>`/`array<u8>` вместо UTF-8 строки. Байты копируются во временный буфер, который затирается после вызова; исходную коллекцию вызывающий код может очистить сам.

`kern.security`: хеши SHA-2/SHA-3/BLAKE2b/BLAKE3, HMAC, AES-GCM и ChaCha20-Poly1305, подписи RSA и Ed25519, JWT HS256, TOTP, PBKDF2, Argon2id и bcrypt, сравнение за постоянное время и криптостойкие случайные байты. Ключи и данные — UTF-8 строки; бинарные значения упаковываются в Base64 (хеши — в hex).

### `kern.security.aes_gcm_decrypt(collection<u8> key, str blob) -> result<str,str>`

Функция.

`aes_gcm_decrypt(key: collection<u8>, blob)`: расшифровать результат шифрования.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L96)

### `kern.security.aes_gcm_decrypt(str key, str blob) -> result<str,str>`

Функция.

`aes_gcm_decrypt(key, blob)`: расшифровать результат `aes_gcm_encrypt`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L272)

### `kern.security.aes_gcm_encrypt(collection<u8> key, str text) -> result<str,str>`

Функция.

`aes_gcm_encrypt(key: collection<u8>, text)`: ключ 16/24/32 байта.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L79)

### `kern.security.aes_gcm_encrypt(str key, str text) -> result<str,str>`

Функция.

`aes_gcm_encrypt(key, text)`: AES-GCM с 12-байтовым nonce и 16-байтовым тегом; результат — Base64(nonce || tag || ciphertext). Ключ — 16/24/32 байта UTF-8.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L238)

### `kern.security.argon2id_hash(collection<u8> password) -> str`

Функция.

`argon2id_hash(password: collection<u8>)`: пароль уже в байтах.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L57)

### `kern.security.argon2id_hash(collection<u8> password, i32 memory_kib, i32 iterations, i32 parallelism) -> str`

Функция.

`argon2id_hash(password: collection<u8>, memory, iterations, parallelism)`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L77)

### `kern.security.argon2id_hash(str password) -> str`

Функция.

Хеш Argon2id в формате PHC. По умолчанию 65536 КиБ, 3 прохода и 1 линия.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L25)

### `kern.security.argon2id_hash(str password, i32 memory_kib, i32 iterations, i32 parallelism) -> str`

Функция.

Хеш Argon2id с заданной памятью в КиБ, числом проходов и линий.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L41)

### `kern.security.argon2id_verify(collection<u8> password, str encoded) -> bool`

Функция.

`argon2id_verify(password: collection<u8>, encoded)`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L133)

### `kern.security.argon2id_verify(str password, str encoded) -> bool`

Функция.

Проверяет пароль по записи PHC Argon2id v=19. Некорректная запись даёт false.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L115)

### `kern.security.bcrypt_hash(collection<u8> password) -> str`

Функция.

`bcrypt_hash(password: collection<u8>)`: пароль уже в байтах.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L202)

### `kern.security.bcrypt_hash(collection<u8> password, i32 cost) -> str`

Функция.

`bcrypt_hash(password: collection<u8>, cost)`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L207)

### `kern.security.bcrypt_hash(str password) -> str`

Функция.

Хеш bcrypt со случайной солью и стоимостью 12.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L179)

### `kern.security.bcrypt_hash(str password, i32 cost) -> str`

Функция.

Хеш bcrypt в формате $2b$ с заданной стоимостью 4..16.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L184)

### `kern.security.bcrypt_verify(collection<u8> password, str encoded) -> bool`

Функция.

`bcrypt_verify(password: collection<u8>, encoded)`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L262)

### `kern.security.bcrypt_verify(str password, str encoded) -> bool`

Функция.

Проверяет пароль по записи bcrypt 2a, 2b или 2y со стоимостью 4..16.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Passwords.cs#L242)

### `kern.security.blake2b(str text) -> str`

Функция.

`blake2b(text)`: hex BLAKE2b-512.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L37)

### `kern.security.blake2b(str text, i32 size) -> str`

Функция.

`blake2b(text, size)`: hex BLAKE2b с дайджестом 1..64 байта.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L42)

### `kern.security.blake2b_keyed(collection<u8> key, str text) -> str`

Функция.

`blake2b_keyed(key: collection<u8>, text)`: keyed BLAKE2b-512.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L35)

### `kern.security.blake2b_keyed(collection<u8> key, str text, i32 size) -> str`

Функция.

`blake2b_keyed(key: collection<u8>, text, size)`: keyed BLAKE2b с размером дайджеста.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L40)

### `kern.security.blake2b_keyed(str key, str text) -> str`

Функция.

`blake2b_keyed(key, text)`: hex BLAKE2b-512 с ключом до 64 байт UTF-8.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L46)

### `kern.security.blake2b_keyed(str key, str text, i32 size) -> str`

Функция.

`blake2b_keyed(key, text, size)`: keyed BLAKE2b с явным размером дайджеста.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L51)

### `kern.security.blake3(str text) -> str`

Функция.

`blake3(text)`: hex BLAKE3-256 (32 байта).

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L55)

### `kern.security.blake3(str text, i32 size) -> str`

Функция.

`blake3(text, size)`: hex BLAKE3 с выходом 1..1024 байт (XOF).

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L59)

### `kern.security.blake3_keyed(collection<u8> key, str text) -> str`

Функция.

`blake3_keyed(key: collection<u8>, text)`: keyed BLAKE3-256.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L55)

### `kern.security.blake3_keyed(collection<u8> key, str text, i32 size) -> str`

Функция.

`blake3_keyed(key: collection<u8>, text, size)`: keyed BLAKE3 с размером выхода.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L60)

### `kern.security.blake3_keyed(str key, str text) -> str`

Функция.

`blake3_keyed(key, text)`: keyed BLAKE3-256, ключ — ровно 32 байта UTF-8.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L63)

### `kern.security.blake3_keyed(str key, str text, i32 size) -> str`

Функция.

`blake3_keyed(key, text, size)`: keyed BLAKE3 с явным размером выхода.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L68)

### `kern.security.chacha20_decrypt(collection<u8> key, str blob) -> result<str,str>`

Функция.

`chacha20_decrypt(key: collection<u8>, blob)`: расшифровать результат шифрования.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L130)

### `kern.security.chacha20_decrypt(str key, str blob) -> result<str,str>`

Функция.

`chacha20_decrypt(key, blob)`: расшифровать результат `chacha20_encrypt`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L349)

### `kern.security.chacha20_encrypt(collection<u8> key, str text) -> result<str,str>`

Функция.

`chacha20_encrypt(key: collection<u8>, text)`: ключ ровно 32 байта.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L113)

### `kern.security.chacha20_encrypt(str key, str text) -> result<str,str>`

Функция.

`chacha20_encrypt(key, text)`: ChaCha20-Poly1305, ключ 32 байта UTF-8.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L316)

### `kern.security.ed25519_generate() -> str`

Функция.

`ed25519_generate()`: Base64 32-байтового seed (private key).

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L92)

### `kern.security.ed25519_public(collection<u8> private_key) -> str`

Функция.

`ed25519_public(seed: collection<u8>)`: открытый ключ в Base64.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L145)

### `kern.security.ed25519_public(str private_key) -> str`

Функция.

`ed25519_public(private)`: Base64 32-байтового публичного ключа.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L107)

### `kern.security.ed25519_sign(collection<u8> private_key, str text) -> result<str,str>`

Функция.

`ed25519_sign(seed: collection<u8>, text)`: подпись в Base64.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L164)

### `kern.security.ed25519_sign(str private_key, str text) -> result<str,str>`

Функция.

`ed25519_sign(private, text)`: Base64 64-байтовой подписи.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L122)

### `kern.security.ed25519_verify(str public_key, str text, str signature) -> bool`

Функция.

`ed25519_verify(public, text, signature)`: проверить Base64-подпись.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L139)

### `kern.security.hex_decode(str text) -> result<str,str>`

Функция.

`hex_decode(hex)`: hex в UTF-8 текст или `Err`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L221)

### `kern.security.hex_encode(str text) -> str`

Функция.

`hex_encode(text)`: UTF-8 текст в hex.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L216)

### `kern.security.hmac_sha512(collection<u8> key, str text) -> str`

Функция.

`hmac_sha512(key: collection<u8>, text)`: hex HMAC-SHA-512.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L20)

### `kern.security.hmac_sha512(str key, str text) -> str`

Функция.

`hmac_sha512(key, text)`: hex HMAC-SHA-512.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L191)

### `kern.security.jwt_sign(str payload_json, collection<u8> secret) -> str`

Функция.

`jwt_sign(payload_json, secret: collection<u8>)`: ключ HS256 в байтах.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L183)

### `kern.security.jwt_sign(str payload_json, str secret) -> str`

Функция.

`jwt_sign(payload_json, secret)`: JWT HS256 (header/base64url/payload/подпись).

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L454)

### `kern.security.jwt_verify(str token, collection<u8> secret) -> result<str,str>`

Функция.

`jwt_verify(token, secret: collection<u8>)`: ключ HS256 в байтах.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L200)

### `kern.security.jwt_verify(str token, str secret) -> result<str,str>`

Функция.

`jwt_verify(token, secret)`: payload JSON или `Err`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L479)

### `kern.security.jwt_verify_claims(str token, collection<u8> secret) -> result<str,str>`

Функция.

`jwt_verify_claims(token, secret: collection<u8>)`: подпись и `exp`/`nbf`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L217)

### `kern.security.jwt_verify_claims(str token, collection<u8> secret, i64 leeway_seconds) -> result<str,str>`

Функция.

`jwt_verify_claims(token, secret: collection<u8>, leeway)`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L225)

### `kern.security.jwt_verify_claims(str token, collection<u8> secret, i64 leeway_seconds, str expected_issuer, str expected_audience) -> result<str,str>`

Функция.

`jwt_verify_claims(token, secret: collection<u8>, leeway, issuer, audience)`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.Bytes.cs#L235)

### `kern.security.jwt_verify_claims(str token, str secret) -> result<str,str>`

Функция.

`jwt_verify_claims(token, secret)`: подпись и `exp`/`nbf` без допуска.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L494)

### `kern.security.jwt_verify_claims(str token, str secret, i64 leeway_seconds) -> result<str,str>`

Функция.

`jwt_verify_claims(token, secret, leeway)`: подпись и `exp`/`nbf` с допуском в секундах.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L499)

### `kern.security.jwt_verify_claims(str token, str secret, i64 leeway_seconds, str expected_issuer, str expected_audience) -> result<str,str>`

Функция.

`jwt_verify_claims(token, secret, leeway, issuer, audience)`: подпись, `exp`/`nbf` и ожидаемые `iss`/`aud`. Пустая строка отключает соответствующую проверку.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L512)

### `kern.security.random_bytes(i32 count) -> list<u8>`

Функция.

`random_bytes(n)`: `list<u8>` из криптостойкого генератора.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L207)

### `kern.security.rsa_generate(i32 bits) -> str`

Функция.

`rsa_generate(bits)`: PKCS#8 private PEM (2048..4096 бит, кратно 8).

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L393)

### `kern.security.rsa_public(str private_pem) -> str`

Функция.

`rsa_public(private_pem)`: SubjectPublicKeyInfo PEM из private PEM.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L403)

### `kern.security.rsa_sign(str private_pem, str text) -> result<str,str>`

Функция.

`rsa_sign(private_pem, text)`: Base64-подпись SHA-256/PKCS#1.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L419)

### `kern.security.rsa_verify(str public_pem, str text, str signature) -> bool`

Функция.

`rsa_verify(public_pem, text, signature)`: проверить Base64-подпись.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L436)

### `kern.security.sha3_256(str text) -> str`

Функция.

`sha3_256(text)`: hex SHA3-256.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L28)

### `kern.security.sha3_512(str text) -> str`

Функция.

`sha3_512(text)`: hex SHA3-512.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L33)


## kern.test

Модуль `kern.test` (spec §15/§18c): утверждения для `#[test]`-функций. Неудача — с русским сообщением; значения печатаются через . Равенство — по правилам оператора `==` (: числа сравниваются между видами, unit — структурно, прочие ссылки — по идентичности).

### `kern.test.assert(bool condition) -> void`

Функция.

`assert(condition)`: паника, если условие ложно.

[Реализация](../../src/Kern.Runtime/Test/TestModule.cs#L24)

### `kern.test.assert(bool condition, str message) -> void`

Функция.

`assert(condition, message)`: паника с текстом `message`.

[Реализация](../../src/Kern.Runtime/Test/TestModule.cs#L30)

### `kern.test.assert_eq(object expected, object actual) -> void`

Функция.

`assert_eq(expected, actual)`: значения должны быть равны по `==`.

[Реализация](../../src/Kern.Runtime/Test/TestModule.cs#L39)

### `kern.test.assert_ne(object expected, object actual) -> void`

Функция.

`assert_ne(expected, actual)`: значения не должны быть равны по `==`.

[Реализация](../../src/Kern.Runtime/Test/TestModule.cs#L51)

### `kern.test.assert_near(f64 expected, f64 actual) -> void`

Функция.

`assert_near(expected, actual)` с допуском `1e-9`.

[Реализация](../../src/Kern.Runtime/Test/TestModule.cs#L60)

### `kern.test.assert_near(f64 expected, f64 actual, f64 epsilon) -> void`

Функция.

`assert_near(expected, actual, epsilon)`: |expected − actual| ≤ epsilon.

[Реализация](../../src/Kern.Runtime/Test/TestModule.cs#L66)

### `kern.test.assert_nil(object value) -> void`

Функция.

`assert_nil(value)`: значение должно быть `nil` (или `none`).

[Реализация](../../src/Kern.Runtime/Test/TestModule.cs#L82)

### `kern.test.assert_nil(object? value) -> void`

Функция.

`assert_nil(nil)`: отдельная перегрузка для литерала/значения `nil` (`object?`).

[Реализация](../../src/Kern.Runtime/Test/TestModule.cs#L91)

### `kern.test.assert_not_nil(object value) -> void`

Функция.

`assert_not_nil(value)`: значение не должно быть `nil`.

[Реализация](../../src/Kern.Runtime/Test/TestModule.cs#L100)

### `kern.test.assert_not_nil(object? value) -> void`

Функция.

`assert_not_nil(nil)`: та же проверка для `object?` (литерал `nil`).

[Реализация](../../src/Kern.Runtime/Test/TestModule.cs#L109)

### `kern.test.assert_snapshot(str path, object value) -> void`

Функция.
Разрешения: `fs.read`.

Сравнить с сохранённым эталоном и вывести различия. Файл остаётся неизменным.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Extras.cs#L60)

### `kern.test.benchmark(i32 iterations, fun()->void action) -> benchmark_result`

Функция.

Измерить заданное число вызовов синхронной функции без разогрева.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Extras.cs#L188)

### `kern.test.benchmark(i32 iterations, i32 warmup, fun()->void action) -> benchmark_result`

Функция.

Перед измерением выполнить warmup вызовов, не включая их в статистику.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Extras.cs#L194)

### `kern.test.fail(str message) -> never`

Функция.

`fail(message)`: безусловная паника (по смыслу — `never`).

[Реализация](../../src/Kern.Runtime/Test/TestModule.cs#L118)

### `kern.test.for_all<T>(test_generator<T> generator, fun(T)->bool property) -> void`

Функция.

Проверяет свойство на 100 входах со случайным seed.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Properties.cs#L42)

### `kern.test.for_all<T>(test_generator<T> generator, fun(T)->bool property, i32 cases) -> void`

Функция.

Проверяет свойство на заданном числе входов со случайным seed.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Properties.cs#L48)

### `kern.test.for_all<T>(test_generator<T> generator, fun(T)->bool property, i32 cases, i32 seed) -> void`

Функция.

Проверяет свойство с явным seed и уменьшает первый контрпример.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Properties.cs#L54)

### `kern.test.for_cases<T>(str path, fun(T)->void check) -> void`

Функция.
Разрешения: `fs.read`.

Проверить все элементы JSON-массива до первой ошибки. В сообщении указывается номер с единицы.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Extras.cs#L118)

### `kern.test.gen_bool() -> test_generator<bool>`

Функция.

Генератор значений true и false.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Properties.cs#L24)

### `kern.test.gen_i32(i32 min, i32 max) -> test_generator<i32>`

Функция.

Генератор целых чисел из включительного диапазона.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Properties.cs#L19)

### `kern.test.gen_list<T>(test_generator<T> element, i32 max_length) -> test_generator<list<T>>`

Функция.

Генератор списков с элементами из переданного генератора.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Properties.cs#L36)

### `kern.test.gen_str(i32 max_length) -> test_generator<str>`

Функция.

Генератор строк из печатных ASCII-символов длиной до max_length.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Properties.cs#L29)

### `kern.test.save_snapshot(str path, object value) -> void`

Функция.
Разрешения: `fs.write`.

Явно создать или заменить эталон в существующем каталоге. Строки пишутся как текст, прочие значения как JSON.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Extras.cs#L45)

### `kern.test.test_cases<T>(str path) -> list<T>`

Функция.
Разрешения: `fs.read`.

Прочитать непустой JSON-массив, разбирая каждый элемент как T.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Extras.cs#L112)


## kern.text

Расширения `kern.text`: расстояние Левенштейна, нечёткий поиск, транслитерация и slug, нормализация Unicode и сегментация по графемам, простой Markdown → HTML, подстановка `{{key}}` в шаблоне и экранирование HTML. Циклы/условия и частичные шаблоны — следующий срез (см. docs/LIBRARIES.md).

`kern.text` (M6, spec §12): функциональные формы работы со строками для кода, которому удобнее модуль, чем члены `str`. Все функции чистые, без паник: неверный разбор возвращает `nil`.

Шаблонизатор `kern.text`: `{{key}}`, `{{#if key}}…{{else}}…{{/if}}`, `{{#each items}}…{{/each}}` (с `{{this}}` и `{{@index}}`) и `{{> partial}}`. Значения по умолчанию экранируются как HTML; `{{& key}}` вставляет строку без экранирования.

### `kern.text.chars(str text) -> list<char>`

Функция.

`text.chars(s)`: символы строки.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L95)

### `kern.text.contains(str text, str part) -> bool`

Функция.

`text.contains(s, part)`: есть ли подстрока.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L49)

### `kern.text.ends_with(str text, str suffix) -> bool`

Функция.

`text.ends_with(s, suffix)`: заканчивается суффиксом.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L61)

### `kern.text.escape_html(str text) -> str`

Функция.

`text.escape_html(text)`: экранировать `& < > " '`.

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L129)

### `kern.text.from_chars(list<char> chars) -> str`

Функция.

`text.from_chars(chars)`: строка из символов.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L101)

### `kern.text.from_code(i32 code) -> char`

Функция.

`text.from_code(code)`: символ UTF-16 по коду (лишние старшие биты отбрасываются).

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L106)

### `kern.text.from_utf8(object bytes) -> result<str, str>`

Функция.

`text.from_utf8(bytes)`: строка из UTF-8 или `Err`.

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L157)

### `kern.text.fuzzy_contains(str text, str part, i32 max_distance) -> bool`

Функция.

`text.fuzzy_contains(text, part, max_distance)`: нечёткое вхождение.

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L43)

### `kern.text.fuzzy_distance(str text, str part) -> i32`

Функция.

Минимальное расстояние Левенштейна от образца до подстроки любой длины.

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L52)

### `kern.text.graphemes(str text) -> list<str>`

Функция.

`text.graphemes(text)`: кластеры графем (пользовательские символы).

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L117)

### `kern.text.is_empty(str text) -> bool`

Функция.

`text.is_empty(s)`: пустая строка.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L22)

### `kern.text.join(list<str> parts, str separator) -> str`

Функция.

`text.join(parts, sep)`: склеить части.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L90)

### `kern.text.len(str text) -> i32`

Функция.

`text.len(s)`: длина строки в UTF-16 единицах.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L17)

### `kern.text.levenshtein(str a, str b) -> i32`

Функция.

`text.levenshtein(a, b)`: расстояние редактирования (UTF-16 единицы).

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L20)

### `kern.text.lines(str text) -> list<str>`

Функция.

`text.lines(s)`: строки текста (без завершающего перевода).

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L85)

### `kern.text.lower(str text) -> str`

Функция.

`text.lower(s)`: нижний регистр.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L30)

### `kern.text.markdown_to_html(str text) -> str`

Функция.

`text.markdown_to_html(text)`: заголовки, списки, цитаты, блоки кода, `**жирный**`, `*курсив*`, ``код`` и ссылки `[текст](url)`.

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L182)

### `kern.text.normalize(str text, str form) -> str`

Функция.

`text.normalize(text, form)`: Unicode NFC/NFD/NFKC/NFKD.

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L105)

### `kern.text.pad_left(str text, i32 width, char fill) -> str`

Функция.

`text.pad_left(s, width, fill)`: дополнить слева.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L129)

### `kern.text.pad_right(str text, i32 width, char fill) -> str`

Функция.

`text.pad_right(s, width, fill)`: дополнить справа.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L134)

### `kern.text.parse_f64(str text) -> f64?`

Функция.

`text.parse_f64(s)`: дробное или `nil`.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L124)

### `kern.text.parse_i32(str text) -> i32?`

Функция.

`text.parse_i32(s)`: целое или `nil` (инвариантная культура).

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L112)

### `kern.text.parse_i64(str text) -> i64?`

Функция.

`text.parse_i64(s)`: длинное целое или `nil`.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L118)

### `kern.text.repeat(str text, i32 count) -> str`

Функция.

`text.repeat(s, count)`: повторить строку.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L71)

### `kern.text.replace(str text, str old_value, str new_value) -> str`

Функция.

`text.replace(s, old, new)`: заменить все вхождения.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L66)

### `kern.text.slug(str text) -> str`

Функция.

`text.slug(text)`: URL-безопасный slug в нижнем регистре.

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L84)

### `kern.text.split(str text, str separator) -> list<str>`

Функция.

`text.split(s, sep)`: части строки.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L80)

### `kern.text.starts_with(str text, str prefix) -> bool`

Функция.

`text.starts_with(s, prefix)`: начинается с префикса.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L55)

### `kern.text.template_render(str template, object values) -> str`

Функция.

`text.template_render(template, values)`: заменить `{{key}}` значениями словаря (значения экранируются как HTML). Отсутствующий ключ остаётся как есть.

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L139)

### `kern.text.template_render_with(str template, object values, object partials) -> str`

Функция.

[Реализация](../../src/Kern.Runtime/Text/TextTemplate.cs#L19)

### `kern.text.to_utf8(str text) -> list<u8>`

Функция.

`text.to_utf8(text)`: UTF-8 байты строки.

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L146)

### `kern.text.transliterate(str text) -> str`

Функция.

`text.transliterate(text)`: кириллица → латиница (остальное без изменений).

[Реализация](../../src/Kern.Runtime/Text/TextExtras.cs#L74)

### `kern.text.trim(str text) -> str`

Функция.

`text.trim(s)`: обрезать пробелы с обеих сторон.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L34)

### `kern.text.trim_end(str text) -> str`

Функция.

`text.trim_end(s)`: обрезать пробелы справа.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L44)

### `kern.text.trim_start(str text) -> str`

Функция.

`text.trim_start(s)`: обрезать пробелы слева.

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L39)

### `kern.text.upper(str text) -> str`

Функция.

`text.upper(s)`: верхний регистр (инвариантная культура).

[Реализация](../../src/Kern.Runtime/Text/TextModule.cs#L26)


## kern.time

Модуль `kern.time` (spec §18c).

### `kern.time.measure(object function) -> duration`

Функция.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L384)

### `kern.time.sleep(i32 milliseconds) -> void`

Функция.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L374)

### `kern.time.unix_ms() -> i64`

Функция.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L393)

### `kern.time.unix_s() -> i64`

Функция.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L397)

### `kern.time.zone(str name) -> time_zone?`

Функция.

`time.zone(name)`: часовой пояс по IANA/Windows-имени или `nil`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L403)

### `kern.time.zones() -> list<str>`

Функция.

`time.zones()`: известные имена часовых поясов.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L418)


## kern.toml

`kern.toml` (spec §16): подмножество TOML для конфигов — таблицы `[a.b]`, массивы таблиц `[[a]]`, inline-таблицы `{ … }`, скаляры, массивы (в том числе многострочные), строки в кавычках и комментарии `#`. Даты и время TOML типизированы: offset/local date-time → `datetime`, local date → `local_date`, local time → `local_time`.

### `kern.toml.parse(str text) -> result<dict<str, object>, str>`

Функция.

`toml.parse(text)`: словарь верхнего уровня.

[Реализация](../../src/Kern.Runtime/Toml/TomlApi.cs#L28)

### `kern.toml.to_str(object value) -> str`

Функция.

`toml.to_str(value)`: записать словарь как TOML, включая даты и время.

[Реализация](../../src/Kern.Runtime/Toml/TomlApi.cs#L90)


## kern.uuid

`kern.uuid` (spec §16, раунд 5): UUID версии 4.

### `kern.uuid.new() -> str`

Функция.

`uuid.new()`: новый UUID v4 в нижнем регистре с дефисами (36 символов).

[Реализация](../../src/Kern.Runtime/Uuid/UuidApi.cs#L12)


## kern.validation

Проверка экземпляров по атрибутам полей и свойств.

### `kern.validation.validate(object value) -> validation_result`

Функция.

Возвращает все ошибки помеченных членов. Диапазон длины требует строку или коллекцию.

[Реализация](../../src/Kern.Runtime/Validation/ValidationApi.cs#L56)


## kern.xml

Модуль `kern.xml`: `parse/new`.

### `kern.xml.new(str name) -> xml_node`

Функция.

`xml.new(name)`: новый пустой элемент.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L158)

### `kern.xml.new_ns(str uri, str name) -> xml_node`

Функция.

`xml.new_ns(uri, name)`: новый пустой элемент в пространстве имён.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L164)

### `kern.xml.parse(str text) -> result<xml_node,str>`

Функция.

`xml.parse(text)`: корневой элемент или `Err` с русским текстом.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L141)


## kern.yaml

`kern.yaml` (spec §16, S3a): отображения, последовательности, скаляры, анкоры/алиасы (`&name`/`*name`), теги (`!!str`, `!!int`, `!!float`, `!!bool`, `!!null`) и multi-document (`---`). Комментарии `#` и пустые строки игнорируются. Документ представлен `dict<str, object>` и `list<object>`; `to_str` пишет обратно в блочном стиле.

### `kern.yaml.parse(str text) -> result<object,str>`

Функция.

`yaml.parse(text)`: первый документ из потока.

[Реализация](../../src/Kern.Runtime/Yaml/YamlApi.cs#L27)

### `kern.yaml.parse_all(str text) -> result<list<object>, str>`

Функция.

`yaml.parse_all(text)`: все документы потока в порядке текста.

[Реализация](../../src/Kern.Runtime/Yaml/YamlApi.cs#L45)

### `kern.yaml.to_str(object value) -> str`

Функция.

`yaml.to_str(value)`: записать словарь/список/скаляр в YAML.

[Реализация](../../src/Kern.Runtime/Yaml/YamlApi.cs#L67)


## amutex

Тип `amutex`.

Асинхронный замок `amutex` (spec round 24): ждёт, не блокируя цикл событий, и не привязан к потоку — его можно держать через `await`.

Фабрика и члены `amutex`.

### `amutex() -> amutex`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L270)

### `is_locked -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L274)

### `lock() -> task<lock_guard>`

Метод.

`await am.lock()`: асинхронный захват.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L280)

### `try_lock() -> lock_guard?`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L285)


## array

Тип `array<T>`.

Члены встроенного `array<T>`.

### `contains(object item) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L162)

### `get(i32 index) -> T`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L147)

### `is_empty -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L143)

### `len -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L140)

### `set(i32 index, object value) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L154)

### `slice(i32 start, i32 end) -> list<T>`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L167)


## atomic

Тип `atomic`.

Атомарное 64-битное целое (spec round 24).

Фабрика и члены `atomic`.

### `add(i64 delta) -> i64`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L398)

### `atomic() -> atomic`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L382)

### `atomic(i64 initial) -> atomic`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L387)

### `compare_exchange(i64 expected, i64 desired) -> i64`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L412)

### `decrement() -> i64`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L404)

### `exchange(i64 value) -> i64`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L407)

### `increment() -> i64`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L401)

### `value -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L391)

### `value = i64 value -> void (set)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L395)


## attribute_info

Тип `attribute_info`.

Описание атрибута (`#[entity("users")]`).

Члены `attribute_info`: имя и аргументы атрибута.

Дополнительные члены `attribute_info` (spec round 18).

### `args -> list<object> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L213)

### `instantiate() -> object`

Метод.

`instantiate()`: создать объект типа атрибута, заполнив поля позиционными или именованными аргументами (`key = value`). Тип ищется в пуле модуля по имени.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionAttributeApi.cs#L22)

### `matches(str name) -> bool`

Метод.

`matches(name)`: совпадает ли имя атрибута.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionAttributeApi.cs#L13)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L208)

### `named(str key) -> str?`

Метод.

`named(key)`: значение именованного аргумента `key = value`.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionAttributeApi.cs#L63)


## benchmark_result

Тип `benchmark_result`.

Результат измерения синхронного кода. Разогрев в результаты не входит.

### `iterations -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Extras.cs#L23)

### `max_ns -> f64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Extras.cs#L35)

### `mean_ns -> f64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Extras.cs#L29)

### `min_ns -> f64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Extras.cs#L32)

### `total_ms -> f64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Test/TestModule.Extras.cs#L26)


## bigint

Тип `bigint`.

Целое произвольной точности Kern-типа `bigint` (M6): обёртка .

Члены `bigint`: преобразования, степень и арифметика.

### `abs() -> bigint`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L127)

### `add(bigint other) -> bigint`

Оператор `+`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L138)

### `compare(bigint other) -> i32`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L184)

### `divide(bigint other) -> bigint`

Оператор `/`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L148)

### `equal(bigint other) -> bool`

Оператор `==`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L166)

### `greater(bigint other) -> bool`

Оператор `>`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L178)

### `greater_or_equal(bigint other) -> bool`

Оператор `>=`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L181)

### `less(bigint other) -> bool`

Оператор `<`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L172)

### `less_or_equal(bigint other) -> bool`

Оператор `<=`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L175)

### `multiply(bigint other) -> bigint`

Оператор `*`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L144)

### `negate() -> bigint`

Оператор `-`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L163)

### `not_equal(bigint other) -> bool`

Оператор `!=`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L169)

### `pow(i32 exponent) -> bigint`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L131)

### `remainder(bigint other) -> bigint`

Оператор `%`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L156)

### `subtract(bigint other) -> bigint`

Оператор `-`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L141)

### `to_f64() -> f64`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L124)

### `to_i64() -> i64`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L120)

### `to_str() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L116)


## bitmap

Тип `bitmap`.

### `blur(i32 radius) -> bitmap`

Метод.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L192)

### `crop(i32 x, i32 y, i32 width, i32 height) -> bitmap`

Метод.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L149)

### `flip(bool horizontal) -> bitmap`

Метод.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L157)

### `grayscale() -> bitmap`

Метод.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L181)

### `height -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L80)

### `pixel(i32 x, i32 y) -> rgba_color`

Метод.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L84)

### `rect(i32 x, i32 y, i32 width, i32 height, rgba_color color) -> bitmap`

Метод.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L205)

### `resize(i32 width, i32 height) -> bitmap`

Метод.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L130)

### `rotate(f64 degrees) -> bitmap`

Метод.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L165)

### `save(str path) -> result<bool,str>`

Метод.
Разрешения: `fs.write`.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L93)

### `text(str text, i32 x, i32 y, i32 size, rgba_color color) -> bitmap`

Метод.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L214)

### `thumbnail(i32 max_width, i32 max_height) -> bitmap`

Метод.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L139)

### `width -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Image/ImageApi.cs#L79)


## bitset

Тип `bitset`.

Набор битов `bitset` (spec §16): фиксированная длина, операции над отдельными битами и побитовые операции над двумя наборами. Внутри — массив слов `u64`; неиспользуемые старшие биты последнего слова всегда нули.

Фабрика и члены `bitset` (spec §16): `set(i)`, `clear(i)`, `flip(i)`, `get(i) -> bool`, свойства `count`/`len`, `clear_all()`, `and/or/xor(other)`, `not()`.

### `and(object other) -> bitset`

Метод.

`and(other) -> bitset`: побитовое «и».

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L185)

### `bitset(i32 size) -> bitset`

Конструктор.

`bitset(size)`: набор из `size` нулевых битов.

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L150)

### `clear(i32 index) -> void`

Метод.

`clear(i)`: сбросить бит.

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L166)

### `clear_all() -> void`

Метод.

`clear_all()`: сбросить все биты.

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L179)

### `count -> i32 (get)`

Свойство.

`count`: число установленных битов.

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L158)

### `flip(i32 index) -> void`

Метод.

`flip(i)`: инвертировать бит.

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L170)

### `get(i32 index) -> bool`

Метод.

`get(i) -> bool`: значение бита.

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L174)

### `len -> i32 (get)`

Свойство.

`len`: длина набора в битах.

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L154)

### `not() -> bitset`

Метод.

`not() -> bitset`: инверсия в пределах длины.

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L202)

### `or(object other) -> bitset`

Метод.

`or(other) -> bitset`: побитовое «или».

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L191)

### `set(i32 index) -> void`

Метод.

`set(i)`: установить бит.

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L162)

### `xor(object other) -> bitset`

Метод.

`xor(other) -> bitset`: побитовое исключающее «или».

[Реализация](../../src/Kern.Runtime/Collections/BitSetApi.cs#L197)


## cache

Тип `cache<T1, T2>`.

Кеш `cache<K,V>`. По умолчанию вытесняется давно не использованная запись (LRU).

Ограниченный кеш с общим для всех записей сроком хранения с момента записи.

### `cache<T1, T2>(i32 capacity) -> cache<T1, T2>`

Конструктор.

Без ограничения срока хранения.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L15)

### `cache<T1, T2>(i32 capacity, duration ttl) -> cache<T1, T2>`

Конструктор.

Срок хранения отсчитывается от записи, чтение не продлевает его.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L23)

### `cache<T1, T2>(i32 capacity, duration ttl, str policy) -> cache<T1, T2>`

Конструктор.

Положительные вместимость и срок хранения, стратегия `lru` или `lfu`.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L27)

### `cache<T1, T2>(i32 capacity, str policy) -> cache<T1, T2>`

Конструктор.

Без ограничения срока хранения, стратегия `lru` или `lfu`.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L19)

### `capacity -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L37)

### `clear() -> void`

Метод.

Очистить кеш с сохранением накопленной статистики.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L83)

### `evictions -> i64 (get)`

Свойство.

Число вытеснений из-за нехватки места.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L52)

### `expired -> i64 (get)`

Свойство.

Число записей, удалённых по истечении срока хранения.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L56)

### `get(T1 key) -> T2?`

Метод.

При отсутствии вернуть nil.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L66)

### `get_or(T1 key, T2 fallback) -> T2`

Метод.

Запасное значение не записывается в кеш.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L71)

### `get_or_add(T1 key, fun(T1)->T2 factory) -> T2`

Метод.

Получить значение или вычислить и записать его. При одновременных запросах фабрика может вызываться несколько раз.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L89)

### `get_or_add_async(T1 key, fun(T1)->task<T2> factory) -> task<T2>`

Метод.

Записать только успешный результат асинхронной фабрики. Срок хранения начинается после завершения.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L109)

### `has(T1 key) -> bool`

Метод.

Проверить наличие без изменения статистики и приоритета.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L75)

### `hits -> i64 (get)`

Свойство.

Успешные обращения через get, get_or, get_or_add и get_or_add_async.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L44)

### `len -> i32 (get)`

Свойство.

Число актуальных записей.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L34)

### `misses -> i64 (get)`

Свойство.

Обращения, для которых не нашлось актуальной записи.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L48)

### `policy -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L40)

### `remove(T1 key) -> bool`

Метод.

Удалить запись. Возвращает true, если запись ещё действовала.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L79)

### `set(T1 key, T2 value) -> void`

Метод.

Записать значение, обновив срок хранения.

[Реализация](../../src/Kern.Runtime/Cache/CacheApi.cs#L61)


## cancel_token

Тип `cancel_token`.

Токен отмены (spec round 23): источник и токен в одном объекте. Отмена кооперативная — `tok.check()` паникует, `tok.delay(ms)` прерывается. Дочерний токен отменяется вместе с родителем.

Фабрика и члены `cancel_token`.

### `cancel() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/CancelTokenApi.cs#L100)

### `cancel_after(i32 milliseconds) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/CancelTokenApi.cs#L104)

### `cancel_token() -> cancel_token`

Конструктор.

[Реализация](../../src/Kern.Runtime/Tasks/CancelTokenApi.cs#L88)

### `cancel_token(object parent) -> cancel_token`

Конструктор.

`child()`: дочерний токен отменяется вместе с этим.

[Реализация](../../src/Kern.Runtime/Tasks/CancelTokenApi.cs#L94)

### `cancelled -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/CancelTokenApi.cs#L97)

### `check() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/CancelTokenApi.cs#L107)

### `child() -> cancel_token`

Метод.

`child()`: отдельный токен, отменяемый вместе с родителем.

[Реализация](../../src/Kern.Runtime/Tasks/CancelTokenApi.cs#L112)

### `delay(i32 milliseconds) -> task<void>`

Метод.

`await tok.delay(ms)`: пауза, прерываемая отменой.

[Реализация](../../src/Kern.Runtime/Tasks/CancelTokenApi.cs#L117)

### `dispose() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/CancelTokenApi.cs#L130)

### `on_cancel(object callback) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/CancelTokenApi.cs#L127)

### `wait() -> task<void>`

Метод.

`await tok.wait()`: ждать отмены.

[Реализация](../../src/Kern.Runtime/Tasks/CancelTokenApi.cs#L122)


## channel

Тип `channel<T>`.

Канал между потоками (spec round 24): значения передаются по ссылке, без копирования. `send` блокирует поток, если ограниченный канал полон; `recv` ждёт значение, после `close()` и опустошения возвращает `nil`.

Фабрика и члены `channel<T>`.

### `channel<T>() -> channel<T>`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L77)

### `channel<T>(i32 capacity) -> channel<T>`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L81)

### `close() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L108)

### `is_closed -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L88)

### `len -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L84)

### `recv() -> T?`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L95)

### `recv_async() -> task<T?>`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L105)

### `send(T value) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L91)

### `try_recv() -> T?`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L100)


## char

Тип `char`.

Члены встроенного `char`.

### `code -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L204)

### `is_digit() -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L207)

### `is_letter() -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L210)

### `is_letter_or_digit() -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L213)

### `is_lower() -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L222)

### `is_upper() -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L219)

### `is_white_space() -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L216)

### `to_lower() -> char`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L228)

### `to_str() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L232)

### `to_upper() -> char`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L225)


## cli_parser

Тип `cli_parser`.

`cli_parser` (spec §16, раунд 27): объявленные флаги и опции.

Члены `cli_parser`; первый параметр — `self`.

### `argument(str name, str kind, str help) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L141)

### `command(str name, str description) -> cli_parser`

Метод.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L128)

### `complete(str prefix) -> list<str>`

Метод.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L159)

### `flag(str long_name, str short_name, str help) -> void`

Метод.

`p.flag(long, short, help)`: объявить флаг без значения.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L169)

### `option(str long_name, str short_name, str default_value, str help) -> void`

Метод.

`p.option(long, short, default, help)`: объявить опцию со значением.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L174)

### `parse(list<str> arguments) -> result<cli_values,str>`

Метод.

`p.parse(args) -> result<cli_values, str>`.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L215)

### `typed_option(str name, str alias, str kind, str fallback, str help) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L155)

### `usage() -> str`

Метод.

`p.usage()`: строка справки в стиле `Usage: name [options] …`.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L178)


## cli_values

Тип `cli_values`.

`cli_values` (spec §16): результат разбора. Хранит явно заданные значения, позиционные аргументы и признак запрошенной справки.

Члены `cli_values`; первый параметр — `self`.

### `boolean(str name) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L369)

### `command() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L352)

### `flag(str name) -> bool`

Метод.

`v.flag(name)`: был ли указан флаг.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L374)

### `has(str name) -> bool`

Метод.

`v.has(name)`: опция или флаг были указаны явно.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L399)

### `help_requested -> bool (get)`

Свойство.

`v.help_requested`: встретились ли `-h`/`--help`.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L404)

### `integer(str name) -> i32`

Метод.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L359)

### `number(str name) -> f64`

Метод.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L364)

### `option(str name) -> str`

Метод.

`v.option(name)`: значение опции или её значение по умолчанию.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L383)

### `positional() -> list<str>`

Метод.

`v.positional()`: позиционные аргументы в порядке появления.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L394)

### `usage() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Cli/CliApi.cs#L355)


## collection

Тип `collection<T>`.

Члены встроенного `collection<T>` (spec §16): `len`, `is_empty`, `contains`, `to_list`. Приёмник — : конкретный вид (list/array/dict/str или нативный контейнер) определяется во время выполнения.

### `contains(T item) -> bool`

Метод.

`contains(item)`: есть ли элемент (его же использует `in`).

[Реализация](../../src/Kern.Runtime/Collections/CollectionApi.cs#L40)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: контейнер пуст.

[Реализация](../../src/Kern.Runtime/Collections/CollectionApi.cs#L36)

### `len -> i32 (get)`

Свойство.

`len`: число элементов (для `str` — длина строки).

[Реализация](../../src/Kern.Runtime/Collections/CollectionApi.cs#L31)

### `to_list() -> list<T>`

Метод.

`to_list()`: снимок элементов как `list<T>`.

[Реализация](../../src/Kern.Runtime/Collections/CollectionApi.cs#L45)


## complex

Тип `complex`.

Комплексное число `complex`.

Конструктор и операторы `complex`.

### `abs() -> f64`

Метод.

`z.abs()`: модуль.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L628)

### `add(complex other) -> complex`

Оператор `+`.

`a + b`.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L637)

### `complex(f64 re, f64 im) -> complex`

Конструктор.

`complex(re, im)`.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L615)

### `conjugate() -> complex`

Метод.

`z.conjugate()`: сопряжённое.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L632)

### `divide(complex other) -> complex`

Оператор `/`.

`a / b`.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L655)

### `im -> f64 (get)`

Свойство.

`z.im`.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L623)

### `multiply(complex other) -> complex`

Оператор `*`.

`a * b`.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L647)

### `re -> f64 (get)`

Свойство.

`z.re`.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L619)

### `subtract(complex other) -> complex`

Оператор `-`.

`a - b`.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L642)

### `to_str() -> str`

Метод.

`z.to_str()`: `re+im i`.

[Реализация](../../src/Kern.Runtime/Num/NumApi.cs#L668)


## compress

Тип `compress`.

`kern.compress` (spec round 6): бинарные данные ходят base64-строками. `compress.gzip/deflate/brotli(text)` возвращают base64 сжатых байт, `gunzip/inflate/unbrotli(b64)` — `result<str, str>`; файловые операции тоже возвращают `result` с путём результата.

### `compress.brotli(str text) -> str`

Статический метод.

`brotli(text)`: сжать brotli и вернуть base64.

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L67)

### `compress.deflate(str text) -> str`

Статический метод.

`deflate(text)`: сжать в deflate и вернуть base64.

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L57)

### `compress.gunzip(str base64) -> result<str,str>`

Статический метод.

`gunzip(base64)`: распаковать gzip-строку.

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L52)

### `compress.gunzip_file(str path, str output) -> result<str,str>`

Статический метод.
Разрешения: `fs.read`, `fs.write`.

`gunzip_file(path, output)`: распаковать gzip-файл.

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L108)

### `compress.gzip(str text) -> str`

Статический метод.

`gzip(text)`: сжать UTF-8 в gzip и вернуть base64.

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L47)

### `compress.gzip_file(str path) -> result<str,str>`

Статический метод.
Разрешения: `fs.read`, `fs.write`.

`gzip_file(path)`: сжать файл в `path.gz`, вернуть путь архива.

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L79)

### `compress.gzip_file(str path, str output) -> result<str,str>`

Статический метод.
Разрешения: `fs.read`, `fs.write`.

`gzip_file(path, output)`: сжать файл в указанный gzip-файл.

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L87)

### `compress.inflate(str base64) -> result<str,str>`

Статический метод.

`inflate(base64)`: распаковать deflate-строку.

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L62)

### `compress.unbrotli(str base64) -> result<str,str>`

Статический метод.

`unbrotli(base64)`: распаковать brotli-строку.

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L72)

### `compress.unzip(str archive, str directory) -> result<str,str>`

Статический метод.
Разрешения: `fs.read`, `fs.write`.

`unzip(archive, dir)`: распаковать zip в папку (перезаписывая файлы).

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L148)

### `compress.zip_dir(str directory, str archive) -> result<str,str>`

Статический метод.
Разрешения: `fs.read`, `fs.write`.

`zip_dir(dir, archive)`: упаковать папку в zip.

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L129)

### `compress.zip_list(str archive) -> result<list<str>,str>`

Статический метод.
Разрешения: `fs.read`.

`zip_list(archive)`: имена записей архива.

[Реализация](../../src/Kern.Runtime/Compression/CompressApi.cs#L165)


## conc_dict

Тип `conc_dict<T1, T2>`.

Потокобезопасный словарь (spec round 24): операции атомарны.

Фабрика и члены `conc_dict<K, V>`.

### `clear() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L253)

### `conc_dict<T1, T2>() -> conc_dict<T1, T2>`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L230)

### `get(object key) -> T2?`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L237)

### `get_or_add(object key, object make) -> T2`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L259)

### `has(object key) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L243)

### `keys() -> list<T1>`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L268)

### `len -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L233)

### `remove(object key) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L250)

### `set(object key, object value) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L240)

### `try_add(object key, object value) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L247)

### `update(object key, object seed, object function) -> T2`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L264)

### `values() -> list<T2>`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L272)


## conc_list

Тип `conc_list<T>`.

Потокобезопасный список (spec round 24): каждая операция атомарна. Составные действия делайте через `update`/`add_if_absent` или под `mutex`.

Фабрика и члены `conc_list<T>`.

### `add(object value) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L103)

### `add_if_absent(object value) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L107)

### `clear() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L132)

### `conc_list<T>() -> conc_list<T>`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L97)

### `contains(object value) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L122)

### `get(i32 index) -> T`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L111)

### `len -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L100)

### `remove(object value) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L129)

### `remove_at(i32 index) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L126)

### `set(i32 index, object value) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L114)

### `snapshot() -> list<T>`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L136)

### `update(i32 index, object function) -> T`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L119)


## conc_queue

Тип `conc_queue<T>`.

Потокобезопасная FIFO-очередь (spec round 24).

Фабрика и члены `conc_queue<T>`.

### `conc_queue<T>() -> conc_queue<T>`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L304)

### `is_empty -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L311)

### `len -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L307)

### `peek() -> T?`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L322)

### `pop() -> T?`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L318)

### `push(object value) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L314)


## config

Тип `config`.

`config` (spec §16, раунд 27): плоский набор ключей. Вложенные объекты JSON/YAML разворачиваются в точечные ключи (`db.host`); массивы скаляров сохраняются списком.

Члены `config`; первый параметр — `self`.

### `get(str key) -> str?`

Метод.

`c.get(key) -> str?`: значение или `nil`.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L57)

### `get_bool(str key) -> bool?`

Метод.

`c.get_bool(key) -> bool?`: true/false, 1/0, yes/no, on/off.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L85)

### `get_f64(str key) -> f64?`

Метод.

`c.get_f64(key) -> f64?`.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L77)

### `get_i64(str key) -> i64?`

Метод.

`c.get_i64(key) -> i64?`: `nil`, если ключа нет или он не число.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L69)

### `get_list(str key) -> list<str>`

Метод.

`c.get_list(key) > list<str>`: список, строка через запятую или один элемент.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L96)

### `get_or(str key, str fallback) -> str`

Метод.

`c.get_or(key, fallback) -> str`.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L63)

### `has(str key) -> bool`

Метод.

`c.has(key)`: есть ли ключ.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L109)

### `keys() -> list<str>`

Метод.

`c.keys() > list<str>`: ключи в порядке добавления.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L113)

### `merge(config other) -> void`

Метод.

`c.merge(other)`: значения второго конфига важнее.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L123)

### `set(str key, str value) -> void`

Метод.

`c.set(key, value)`: записать скалярное значение.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L118)

### `to_str() -> str`

Метод.

`c.to_str()`: строки `key=value` в порядке добавления.

[Реализация](../../src/Kern.Runtime/Config/ConfigApi.cs#L138)


## datetime

Тип `datetime`.

Дата/время: хранится в UTC, отображается в часовом поясе (spec §18c).

Фабрики и члены `datetime`.

### `add(duration other) -> datetime`

Оператор `+`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L314)

### `add_months(i64 months) -> datetime`

Метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L310)

### `day -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L290)

### `equal(datetime other) -> bool`

Оператор `==`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L334)

### `format(str pattern) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L306)

### `greater(datetime other) -> bool`

Оператор `>`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L327)

### `greater_or_equal(datetime other) -> bool`

Оператор `>=`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L331)

### `hour -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L293)

### `in_zone(time_zone zone) -> datetime`

Метод.

`dt.in_zone(tz)`: тот же момент в другом часовом поясе.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L276)

### `less(datetime other) -> bool`

Оператор `<`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L321)

### `less_or_equal(datetime other) -> bool`

Оператор `<=`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L324)

### `minute -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L296)

### `month -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L287)

### `not_equal(datetime other) -> bool`

Оператор `!=`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L337)

### `datetime.now() -> datetime`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L266)

### `datetime.now_in(time_zone zone) -> datetime`

Статический метод.

`datetime.now_in(tz)`: текущий момент в часовом поясе.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L271)

### `datetime.of(i64 year, i64 month, i64 day) -> datetime`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L255)

### `datetime.of(i64 year, i64 month, i64 day, i64 hour) -> datetime`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L259)

### `datetime.of(i64 year, i64 month, i64 day, i64 hour, i64 minute) -> datetime`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L263)

### `datetime.of(i64 year, i64 month, i64 day, i64 hour, i64 minute, i64 second) -> datetime`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L249)

### `second -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L299)

### `subtract(datetime other) -> duration`

Оператор `-`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L318)

### `weekday -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L302)

### `year -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L284)

### `zone_name -> str (get)`

Свойство.

`dt.zone_name`: имя пояса; пустая строка для UTC.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L281)


## debounce_gate

Тип `debounce_gate`.

### `cancel() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Rate.cs#L80)

### `trigger() -> task<bool>`

Метод.

Возвращает true после интервала тишины. Повторный запуск или cancel завершают предыдущее ожидание с false.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Rate.cs#L77)


## decimal

Тип `decimal`.

Точное десятичное число Kern-типа `decimal` (M6): обёртка .

Члены `decimal`: преобразования, округление и арифметика.

### `abs() -> decimal`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L44)

### `add(decimal other) -> decimal`

Оператор `+`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L54)

### `compare(decimal other) -> i32`

Метод.

Сравнение (spec §16): отрицательное/ноль/положительное число.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L101)

### `divide(decimal other) -> decimal`

Оператор `/`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L64)

### `equal(decimal other) -> bool`

Оператор `==`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L82)

### `greater(decimal other) -> bool`

Оператор `>`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L94)

### `greater_or_equal(decimal other) -> bool`

Оператор `>=`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L97)

### `less(decimal other) -> bool`

Оператор `<`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L88)

### `less_or_equal(decimal other) -> bool`

Оператор `<=`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L91)

### `multiply(decimal other) -> decimal`

Оператор `*`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L60)

### `negate() -> decimal`

Оператор `-`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L79)

### `not_equal(decimal other) -> bool`

Оператор `!=`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L85)

### `remainder(decimal other) -> decimal`

Оператор `%`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L72)

### `round(i32 digits) -> decimal`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L48)

### `subtract(decimal other) -> decimal`

Оператор `-`.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L57)

### `to_f64() -> f64`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L37)

### `to_i64() -> i64`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L41)

### `to_str() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L33)

### `truncate() -> decimal`

Метод.

[Реализация](../../src/Kern.Runtime/Numerics/NumericsApi.cs#L51)


## deque

Тип `deque<T>`.

Двусторонняя очередь `deque<T>` (spec §16): добавление и извлечение с обоих концов. Значение живёт в VM внутри ; члены — в . Реализует общий протокол `collection<T>`.

Члены и фабрика Kern-типа `deque<T>` (spec §16): `push_front/push_back`, `pop_front/pop_back`, `peek_front/peek_back`, `clear`, свойства `len`/`is_empty`, `to_list`.

### `clear() -> void`

Метод.

`clear()`: очистить очередь.

[Реализация](../../src/Kern.Runtime/Collections/DequeApi.cs#L126)

### `deque<T>() -> deque<T>`

Конструктор.

`deque<T>()`: пустая двусторонняя очередь.

[Реализация](../../src/Kern.Runtime/Collections/DequeApi.cs#L79)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: очередь пуста.

[Реализация](../../src/Kern.Runtime/Collections/DequeApi.cs#L88)

### `len -> i32 (get)`

Свойство.

`len`: число элементов.

[Реализация](../../src/Kern.Runtime/Collections/DequeApi.cs#L83)

### `peek_back() -> T?`

Метод.

`peek_back() -> T?`: конец без извлечения.

[Реализация](../../src/Kern.Runtime/Collections/DequeApi.cs#L122)

### `peek_front() -> T?`

Метод.

`peek_front() -> T?`: начало без извлечения.

[Реализация](../../src/Kern.Runtime/Collections/DequeApi.cs#L116)

### `pop_back() -> T`

Метод.

`pop_back() -> T`: забрать с конца.

[Реализация](../../src/Kern.Runtime/Collections/DequeApi.cs#L110)

### `pop_front() -> T`

Метод.

`pop_front() -> T`: забрать из начала.

[Реализация](../../src/Kern.Runtime/Collections/DequeApi.cs#L104)

### `push_back(object item) -> void`

Метод.

`push_back(v)`: добавить в конец.

[Реализация](../../src/Kern.Runtime/Collections/DequeApi.cs#L98)

### `push_front(object item) -> void`

Метод.

`push_front(v)`: добавить в начало.

[Реализация](../../src/Kern.Runtime/Collections/DequeApi.cs#L93)

### `to_list() -> list<T>`

Метод.

`to_list() -> list<T>`: элементы от начала к концу.

[Реализация](../../src/Kern.Runtime/Collections/DequeApi.cs#L132)


## dict

Тип `dict<K, V>`.

Члены встроенного `dict<K,V>`.

### `clear() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L208)

### `contains_key(object key) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L189)

### `get(object key) -> V`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L192)

### `get_or(object key, object fallback) -> V`

Метод.

Значение по ключу или запасное значение; отсутствие ключа не пишет в словарь.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L198)

### `is_empty -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L185)

### `keys() -> list<K>`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L217)

### `keys -> list<K> (get)`

Свойство.

`dict.keys` без скобок — свойство (spec §12/пример 09).

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L227)

### `len -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L182)

### `remove(object key) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L204)

### `set(object key, object value) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L201)

### `values() -> list<V>`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L222)

### `values -> list<V> (get)`

Свойство.

`dict.values` без скобок — свойство.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L232)


## duration

Тип `duration`.

Длительность (`duration`, spec §18c): хранится в миллисекундах.

Фабрики и члены `duration`.

### `add(duration other) -> duration`

Оператор `+`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L165)

### `equal(duration other) -> bool`

Оператор `==`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L190)

### `duration.from_hours(i64 hours) -> duration`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L134)

### `duration.from_minutes(i64 minutes) -> duration`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L130)

### `duration.from_ms(i64 milliseconds) -> duration`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L122)

### `duration.from_seconds(i64 seconds) -> duration`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L126)

### `greater(duration other) -> bool`

Оператор `>`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L182)

### `greater_or_equal(duration other) -> bool`

Оператор `>=`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L186)

### `less(duration other) -> bool`

Оператор `<`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L175)

### `less_or_equal(duration other) -> bool`

Оператор `<=`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L179)

### `multiply(i64 factor) -> duration`

Оператор `*`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L172)

### `not_equal(duration other) -> bool`

Оператор `!=`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L194)

### `duration.parse(str text) -> duration`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L138)

### `subtract(duration other) -> duration`

Оператор `-`.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L169)

### `to_str() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L161)

### `total_days -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L157)

### `total_hours -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L154)

### `total_minutes -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L151)

### `total_ms -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L145)

### `total_seconds -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L148)


## eigen_result

Тип `eigen_result`.

Результат `num.eigen`: собственные значения и соответствующие им векторы. Значения — `list<complex>` по возрастанию (сначала действительная часть, затем мнимая), строки `vectors` — единичные комплексные собственные векторы.

Члены нативного типа `eigen_result`.

### `values -> list<complex> (get)`

Свойство.

`result.values`: собственные значения.

[Реализация](../../src/Kern.Runtime/Num/GeneralEigen.cs#L28)

### `vectors -> list<list<complex>> (get)`

Свойство.

`result.vectors`: собственные векторы (по строкам).

[Реализация](../../src/Kern.Runtime/Num/GeneralEigen.cs#L33)


## event

Тип `event<T>`.

Событие `event<T>` (spec round 16): подписки хранятся как функции-значения VM, вызов идёт в интерпретаторе подписчика. Операторы `+`/`-` мутируют событие и возвращают его же, поэтому `obj.changed += handler` работает без новых ключевых слов.

Фабрика и члены `event<T>` (spec round 16).

### `clear() -> void`

Метод.

`clear()`: убрать все подписки.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L106)

### `emit(T argument) -> void`

Метод.

`emit(arg)`: вызвать подписчиков в порядке подписки.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L102)

### `event<T>() -> event<T>`

Конструктор.

`event<T>()`: пустое событие.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L75)

### `len -> i32 (get)`

Свойство.

`len`: число подписчиков.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L79)

### `subscribe(object handler) -> event<T>`

Оператор `+`.

`ev += handler`: подписать; возвращает само событие.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L85)

### `unsubscribe(object handler) -> event<T>`

Оператор `-`.

`ev -= handler`: отписать; возвращает само событие.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L94)


## expression_node

Тип `expression_node`.

### `children -> list<expression_node> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/MethodInfoApi.Expression.cs#L18)

### `kind -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/MethodInfoApi.Expression.cs#L13)

### `line -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/MethodInfoApi.Expression.cs#L15)

### `value -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/MethodInfoApi.Expression.cs#L14)


## field_change

Тип `field_change`.

### `after -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Diff/DiffApi.cs#L23)

### `before -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Diff/DiffApi.cs#L22)

### `kind -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Diff/DiffApi.cs#L21)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Diff/DiffApi.cs#L20)


## field_info

Тип `field_info`.

Описание поля типа для `type.fields` (spec round 18).

Члены `field_info` (Kotlin-стиль: `f.name`, `f.type`, `f.get(obj)`).

### `attributes -> list<attribute_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L113)

### `get(object target) -> object`

Метод.

`get(obj)`: значение поля у объекта.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L108)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L88)

### `type -> type (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L93)


## file

Тип `file`.

`file.*` (spec §16, раунд 4): файловые операции возвращают `result<T, str>` — ошибка ввода-вывода не паника, а `Err` с русским текстом. Паника остаётся только у ошибок программиста (неверный тип аргумента). `exists` — простой предикат: спрашивать «есть ли файл» через result неудобно.

### `file.append_text(str path, str text) -> result<bool,str>`

Статический метод.
Разрешения: `fs.write`.

`file.append_text(path, text)`: дописать строку в конец файла.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L44)

### `file.copy(str from, str to) -> result<bool,str>`

Статический метод.
Разрешения: `fs.read`, `fs.write`.

`file.copy(from, to)`: копия файла; существующий приёмник — `Err`.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L91)

### `file.copy(str from, str to, bool overwrite) -> result<bool,str>`

Статический метод.
Разрешения: `fs.read`, `fs.write`.

`file.copy(from, to, overwrite)`: копия файла с явной перезаписью.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L99)

### `file.create_dir(str path) -> result<bool,str>`

Статический метод.
Разрешения: `fs.write`.

`file.create_dir(path)`: создать папку со всеми родителями.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L123)

### `file.delete(str path) -> result<bool,str>`

Статический метод.
Разрешения: `fs.write`.

`file.delete(path)`: удалить файл; отсутствие файла — не ошибка.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L62)

### `file.delete_dir(str path, bool recursive) -> result<bool,str>`

Статический метод.
Разрешения: `fs.write`.

`file.delete_dir(path, recursive)`: удалить папку.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L135)

### `file.exists(str path) -> bool`

Статический метод.
Разрешения: `fs.read`.

`file.exists(path)`: существует ли файл или папка.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L55)

### `file.list_dir(str path) -> result<list<str>,str>`

Статический метод.
Разрешения: `fs.read`.

`file.list_dir(path)`: имена файлов и папок каталога (сортировка по имени).

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L75)

### `file.move(str from, str to) -> result<bool,str>`

Статический метод.
Разрешения: `fs.write`.

`file.move(from, to)`: перенос/переименование; существующий приёмник — `Err`.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L111)

### `file.read_bytes(str path) -> result<list<u8>,str>`

Статический метод.
Разрешения: `fs.read`.

`file.read_bytes(path)`: двоичное содержимое файла.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L177)

### `file.read_lines(str path) -> result<list<str>,str>`

Статический метод.
Разрешения: `fs.read`.

`file.read_lines(path)`: строки файла (переводы строк не входят).

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L147)

### `file.read_text(str path) -> result<str,str>`

Статический метод.
Разрешения: `fs.read`.

`file.read_text(path)`: весь файл строкой.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L26)

### `file.write_bytes(str path, list<u8> bytes) -> result<bool,str>`

Статический метод.
Разрешения: `fs.write`.

`file.write_bytes(path, bytes)`: записать двоичные данные.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L190)

### `file.write_lines(str path, list<str> lines) -> result<bool,str>`

Статический метод.
Разрешения: `fs.write`.

`file.write_lines(path, lines)`: записать строки через `\n`.

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L155)

### `file.write_text(str path, str text) -> result<bool,str>`

Статический метод.
Разрешения: `fs.write`.

`file.write_text(path, text)`: перезаписать файл (создать при отсутствии).

[Реализация](../../src/Kern.Runtime/IO/FileApi.cs#L33)


## frozen_dict

Тип `frozen_dict<T1, T2>`.

Неизменяемый словарь `frozen_dict<K, V>` (spec §16): копия пар обычного `dict<K, V>` в порядке источника. Изменения источника на копию не влияют.

Фабрика и члены `frozen_dict<K, V>` (spec §16): `frozen_dict(dict)`, свойства `len`/`is_empty`, `get/get_or/contains_key/keys/values/to_list`.

### `contains(object key) -> bool`

Метод.

`contains(k)`: есть ли ключ (для `in`).

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L153)

### `contains_key(object key) -> bool`

Метод.

`contains_key(k)`: есть ли ключ.

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L121)

### `frozen_dict<T1, T2>(dict<T1,T2> items) -> frozen_dict<T1, T2>`

Конструктор.

`frozen_dict(items)`: неизменяемая копия словаря.

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L95)

### `get(object key) -> T2`

Метод.

`get(k) -> V`: значение по ключу.

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L109)

### `get_or(object key, object fallback) -> T2`

Метод.

`get_or(k, fallback) -> V`: значение или запасное.

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L116)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: словарь пуст.

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L104)

### `keys() -> list<T1>`

Метод.

`keys() -> list<K>`: ключи.

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L127)

### `keys -> object (get)`

Свойство.

`keys` без скобок — свойство.

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L132)

### `len -> i32 (get)`

Свойство.

`len`: число пар.

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L99)

### `to_list() -> list<T1>`

Метод.

`to_list() -> list<K>`: ключи (протокол коллекции).

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L149)

### `values() -> list<T2>`

Метод.

`values() -> list<V>`: значения.

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L138)

### `values -> object (get)`

Свойство.

`values` без скобок — свойство.

[Реализация](../../src/Kern.Runtime/Collections/FrozenDictApi.cs#L143)


## frozen_list

Тип `frozen_list<T>`.

Неизменяемый список `frozen_list<T>` (spec §16): копия элементов обычного `list<T>`. Изменения источника на копию не влияют.

Фабрика и члены `frozen_list<T>` (spec §16): `frozen_list(list)`, свойства `len`/`is_empty`, `get/contains/to_list`.

### `contains(object item) -> bool`

Метод.

`contains(v)`: есть ли элемент.

[Реализация](../../src/Kern.Runtime/Collections/FrozenListApi.cs#L76)

### `frozen_list<T>(list<T> items) -> frozen_list<T>`

Конструктор.

`frozen_list(items)`: неизменяемая копия списка.

[Реализация](../../src/Kern.Runtime/Collections/FrozenListApi.cs#L58)

### `get(i32 index) -> T`

Метод.

`get(i) -> T`: элемент по индексу.

[Реализация](../../src/Kern.Runtime/Collections/FrozenListApi.cs#L72)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: список пуст.

[Реализация](../../src/Kern.Runtime/Collections/FrozenListApi.cs#L67)

### `len -> i32 (get)`

Свойство.

`len`: число элементов.

[Реализация](../../src/Kern.Runtime/Collections/FrozenListApi.cs#L62)

### `to_list() -> list<T>`

Метод.

`to_list() -> list<T>`: копия элементов.

[Реализация](../../src/Kern.Runtime/Collections/FrozenListApi.cs#L82)


## frozen_set

Тип `frozen_set<T>`.

Неизменяемое множество `frozen_set<T>` (spec §16): копия элементов обычного `set<T>` в порядке источника. Изменения источника на копию не влияют.

Фабрика и члены `frozen_set<T>` (spec §16): `frozen_set(set)`, свойства `len`/`is_empty`, `get/contains/to_list`.

### `contains(object item) -> bool`

Метод.

`contains(v)`: есть ли элемент.

[Реализация](../../src/Kern.Runtime/Collections/FrozenSetApi.cs#L80)

### `frozen_set<T>(set<T> items) -> frozen_set<T>`

Конструктор.

`frozen_set(items)`: неизменяемая копия множества.

[Реализация](../../src/Kern.Runtime/Collections/FrozenSetApi.cs#L62)

### `get(i32 index) -> T`

Метод.

`get(i) -> T`: элемент по индексу в порядке источника.

[Реализация](../../src/Kern.Runtime/Collections/FrozenSetApi.cs#L76)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: множество пусто.

[Реализация](../../src/Kern.Runtime/Collections/FrozenSetApi.cs#L71)

### `len -> i32 (get)`

Свойство.

`len`: число элементов.

[Реализация](../../src/Kern.Runtime/Collections/FrozenSetApi.cs#L66)

### `to_list() -> list<T>`

Метод.

`to_list() -> list<T>`: копия элементов.

[Реализация](../../src/Kern.Runtime/Collections/FrozenSetApi.cs#L86)


## http

Тип `http`.

`kern.http` (spec round 5): асинхронный HTTP-клиент. Ошибки сети и статусы вне 2xx — `Err` с русским текстом, а не паника.

### `http.delete(str url) -> task<result<http_reply, str>>`

Статический метод.
Разрешения: `net`.

`await http.delete(url)`.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L94)

### `http.get(str url) -> task<result<http_reply, str>>`

Статический метод.
Разрешения: `net`.

`await http.get(url)`: `result<http_reply, str>`.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L76)

### `http.post(str url, str body) -> task<result<http_reply, str>>`

Статический метод.
Разрешения: `net`.

`await http.post(url, body)`: текст уходит как есть.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L82)

### `http.post_json(str url, object value) -> task<result<http_reply, str>>`

Статический метод.
Разрешения: `net`.

`await http.post_json(url, value)`: тело — JSON значения.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L101)

### `http.put(str url, str body) -> task<result<http_reply, str>>`

Статический метод.
Разрешения: `net`.

`await http.put(url, body)`.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L88)

### `http.request(str method, str url, str body) -> task<result<http_reply, str>>`

Статический метод.
Разрешения: `net`.

`await http.request(method, url[, body])`: произвольный метод; тело — текст.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L109)


## http_client

Тип `http_client`.

Типизированный HTTP-клиент с базовым адресом (spec round 10, вариант A).

Фабрика и члены `http_client` (вариант A).

### `after_receive(fun(http_reply)->str callback) -> void`

Метод.

Преобразовать тело ответа до разбора. Обработчики вызываются в порядке регистрации.

[Реализация](../../src/Kern.Runtime/Http/HttpClientPolicies.cs#L192)

### `bearer(str token) -> void`

Метод.

`bearer(token)`: заголовок `Authorization: Bearer …`.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L227)

### `before_send(fun(str,str,dict<str,str>)->void callback) -> void`

Метод.

Перед отправкой обработчик получает метод, URL и изменяемый словарь заголовков одного запроса.

[Реализация](../../src/Kern.Runtime/Http/HttpClientPolicies.cs#L187)

### `cache_responses(i32 capacity, duration ttl) -> void`

Метод.

Кеш GET без пользовательских заголовков. Нужен ответ 200 с public и max-age без Vary и Set-Cookie.

[Реализация](../../src/Kern.Runtime/Http/HttpClientPolicies.cs#L197)

### `clear_cache() -> void`

Метод.

Сбросить сохранённые ответы этого клиента.

[Реализация](../../src/Kern.Runtime/Http/HttpClientPolicies.cs#L201)

### `delete<T>(str path) -> task<result<T, str>>`

Метод.

`await api.delete<T>(path)`.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L280)

### `get<T>(str path) -> task<result<T, str>>`

Метод.

`await api.get<T>(path)`.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L274)

### `header(str name, str value) -> void`

Метод.

`header(name, value)`: добавить заголовок запросов.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L223)

### `http_client(str base_url) -> http_client`

Конструктор.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L219)

### `patch<T>(str path, object body) -> task<result<T, str>>`

Метод.

`await api.patch<T>(path, body)`.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L298)

### `post<T>(str path, object body) -> task<result<T, str>>`

Метод.

`await api.post<T>(path, body)`.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L286)

### `http_client.proxy<T>(str base_url) -> T`

Статический метод.

`http_client.proxy<Api>(base)`: типизированный клиент по атрибутам.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L234)

### `http_client.proxy<T>(str base_url, object headers) -> T`

Статический метод.

`http_client.proxy<Api>(base, headers)`: клиент с заголовками.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L245)

### `put<T>(str path, object body) -> task<result<T, str>>`

Метод.

`await api.put<T>(path, body)`.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L292)

### `retry(i32 attempts, duration delay) -> void`

Метод.

Число попыток GET с учётом первой и пауза между ними. Остальные методы не повторяются.

[Реализация](../../src/Kern.Runtime/Http/HttpClientPolicies.cs#L182)


## http_reply

Тип `http_reply`.

Ответ HTTP-запроса (spec round 5).

Члены `http_reply`.

### `body -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L34)

### `header(str name) -> str?`

Метод.

`header(name) -> str?`: значение заголовка без учёта регистра.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L38)

### `headers -> object (get)`

Свойство.

`headers`: все заголовки ответа.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L43)

### `status -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Http/HttpApi.cs#L31)


## lazy

Тип `lazy<T>`.

Лениво вычисляемое значение `lazy<T>` (spec §16): фабричная функция вызывается при первом обращении к `value` ровно один раз. Вычисление идёт под замком, поэтому повторные обращения из разных потоков видят одно и то же значение.

Фабрика и члены `lazy<T>` (spec §16): `lazy(fun() -> T)`, свойство `value -> T` и `is_ready`.

### `is_ready -> bool (get)`

Свойство.

`is_ready`: значение уже вычислено.

[Реализация](../../src/Kern.Runtime/Collections/LazyApi.cs#L80)

### `lazy<T>(fun()->T function) -> lazy<T>`

Конструктор.

`lazy(f)`: значение, вычисляемое при первом обращении.

[Реализация](../../src/Kern.Runtime/Collections/LazyApi.cs#L70)

### `value -> T (get)`

Свойство.

`value`: вычисленное (и закэшированное) значение.

[Реализация](../../src/Kern.Runtime/Collections/LazyApi.cs#L75)


## line_diff

Тип `line_diff`.

### `changed -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Diff/DiffApi.cs#L42)

### `unified() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Diff/DiffApi.cs#L30)

### `unified(str old_name, str new_name) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Diff/DiffApi.cs#L34)


## list

Тип `list<T>`.

Члены встроенных `list`/`array`/`dict`. Приёмник приходит как : для generic-контейнеров это позволяет не терять reified-тип и поддерживать отрицательные индексы (DECISIONS §I).

### `add(object item) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L24)

### `clear() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L60)

### `contains(object item) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L53)

### `filter(fun(T)->bool function) -> list<T>`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L114)

### `first() -> T`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L65)

### `get(i32 index) -> T`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L28)

### `index_of(object item) -> i32`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L57)

### `is_empty -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L20)

### `join(str separator) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L132)

### `last() -> T`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L75)

### `len -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L17)

### `map(fun(T)->U function) -> list<U>`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L104)

### `remove(object item) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L49)

### `remove_at(i32 index) -> T`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L40)

### `reverse() -> list<T>`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L96)

### `set(i32 index, object value) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L32)

### `slice(i32 start, i32 end) -> list<T>`

Метод.

[Реализация](../../src/Kern.Runtime/Collections/CollectionsApi.cs#L85)


## local_date

Тип `local_date`.

`local_date`: календарная дата без времени и часового пояса (тип TOML local date, spec §16).

Фабрики и члены `local_date`.

### `day -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L35)

### `equal(local_date other) -> bool`

Оператор `==`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L46)

### `greater(local_date other) -> bool`

Оператор `>`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L58)

### `greater_or_equal(local_date other) -> bool`

Оператор `>=`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L61)

### `less(local_date other) -> bool`

Оператор `<`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L52)

### `less_or_equal(local_date other) -> bool`

Оператор `<=`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L55)

### `month -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L32)

### `not_equal(local_date other) -> bool`

Оператор `!=`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L49)

### `local_date.of(i64 year, i64 month, i64 day) -> local_date`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L26)

### `to_str() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L43)

### `weekday -> i64 (get)`

Свойство.

`local_date.weekday`: день недели по ISO (1 — понедельник).

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L39)

### `year -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L29)


## local_time

Тип `local_time`.

`local_time`: время суток без даты и часового пояса (тип TOML local time, spec §16).

Фабрики и члены `local_time`.

### `equal(local_time other) -> bool`

Оператор `==`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L127)

### `greater(local_time other) -> bool`

Оператор `>`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L139)

### `greater_or_equal(local_time other) -> bool`

Оператор `>=`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L142)

### `hour -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L111)

### `less(local_time other) -> bool`

Оператор `<`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L133)

### `less_or_equal(local_time other) -> bool`

Оператор `<=`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L136)

### `minute -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L114)

### `nanosecond -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L120)

### `not_equal(local_time other) -> bool`

Оператор `!=`.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L130)

### `local_time.of(i64 hour, i64 minute, i64 second) -> local_time`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L99)

### `local_time.of(i64 hour, i64 minute, i64 second, i64 nanosecond) -> local_time`

Статический метод.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L103)

### `second -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L117)

### `to_str() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Time/LocalDateApi.cs#L124)


## lock_guard

Тип `lock_guard`.

Захваченный замок: освобождается ровно один раз, из `use` — при выходе из блока.

Члены `lock_guard` (значение возвращают `guard()/read()/write()`).

### `dispose() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L143)

### `is_held -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L140)


## macro_attr_info

Тип `macro_attr_info`.

Описание атрибута (`#[entity("users")]`) для макроса.

Члены `macro_attr_info`.

### `arg(i32 index) -> str?`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L361)

### `args -> list<str> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L354)

### `matches(str name) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L390)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L349)

### `named(str key) -> str?`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L380)

### `str(i32 index) -> str?`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L369)


## macro_ctx

Тип `macro_ctx`.

Контекст макроса `macro_ctx` (spec round 22): описание цели и приёмник сгенерированного текста. Макрос — обычная Kern-функция, исполняемая интерпретатором до разбора основного проекта.

Члены `macro_ctx`.

### `args -> list<str> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L133)

### `decl -> macro_decl_info (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L128)

### `error(str message) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L156)

### `expr(str code) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L153)

### `file -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L141)

### `fresh(str prefix) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L175)

### `line -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L144)

### `member(str code) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L147)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L138)

### `quote(str text) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L164)

### `top(str code) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L150)

### `warn(str message) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L160)


## macro_decl_info

Тип `macro_decl_info`.

Описание целевого типа в макросе (`m.decl`).

Члены `macro_decl_info`.

### `attr(str name) -> macro_attr_info?`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L235)

### `attrs -> list<macro_attr_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L216)

### `field(str name) -> macro_field_info?`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L246)

### `fields -> list<macro_field_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L202)

### `generics -> list<str> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L197)

### `has_attr(str name) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L230)

### `has_method(str name) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L241)

### `kind -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L192)

### `methods -> list<macro_method_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L209)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L189)

### `parents -> list<str> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L223)

### `text -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L226)


## macro_field_info

Тип `macro_field_info`.

Описание поля/параметра типа для `macro_ctx.decl.fields`.

Члены `macro_field_info`.

### `default -> str? (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L276)

### `has_default -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L280)

### `is_public -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L284)

### `kind -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L271)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L265)

### `type -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L268)


## macro_method_info

Тип `macro_method_info`.

Описание метода типа.

Члены `macro_method_info`.

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L298)

### `params -> list<macro_param_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L307)

### `return_type -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L302)


## macro_param_info

Тип `macro_param_info`.

Описание параметра метода макроса.

Члены `macro_param_info`.

### `default -> str? (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L331)

### `has_default -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L335)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L323)

### `type -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Macros/MacroApi.cs#L326)


## markdown_document

Тип `markdown_document`.

### `block_count -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Markdown/MarkdownApi.cs#L38)

### `to_html() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Markdown/MarkdownApi.cs#L32)

### `to_text() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Markdown/MarkdownApi.cs#L35)


## method_info

Тип `method_info`.

Члены `method_info` (C#-стиль: `m.call(obj, [args])`).

Свойства и вызовы `method_info` (spec round 18).

Описание метода для `type.get_method`.

### `attributes -> list<attribute_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L65)

### `call(object target, object arguments) -> object`

Метод.

`call(obj, [args])`: вызвать метод в VM.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L142)

### `call_static(object arguments) -> object`

Метод.

`call_static([args])`: вызвать статическую функцию без получателя.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L76)

### `expression -> expression_node? (get)`

Свойство.

Дерево выражений после оптимизации. Для нестандартных переходов сохраняется граф блоков.

[Реализация](../../src/Kern.Runtime/Reflection/MethodInfoApi.Expression.cs#L30)

### `is_static -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L60)

### `make_generic_method(list<type> type_arguments) -> method_info`

Метод.

Подставляет собственные аргументы обобщённого нативного метода.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L168)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L137)

### `params -> list<param_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L15)

### `return_type -> type (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L43)

### `source_file -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/MethodInfoApi.Expression.cs#L24)

### `source_line -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/MethodInfoApi.Expression.cs#L25)


## mock

Тип `mock`.

`kern.test`, моки (spec round 9): `mock.create/returns/returns_for/fail/handle` и проверки вызовов.

### `mock.calls(object target, str method) -> i32`

Статический метод.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L225)

### `mock.calls_where(object target, str method, fun(list<object>)->bool predicate) -> i32`

Статический метод.

Считает вызовы по условию над списком аргументов.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L205)

### `mock.calls_with(object target, str method, object arguments) -> i32`

Статический метод.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L230)

### `mock.create<T>() -> T`

Статический метод.

`mock.create<T>()`: заглушка абстрактного `@type`.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L175)

### `mock.fail(object target, str method, str message) -> void`

Статический метод.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L218)

### `mock.handle(object target, str method, object function) -> void`

Статический метод.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L222)

### `mock.reset_calls(object target) -> void`

Статический метод.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L260)

### `mock.returns(object target, str method, object value) -> void`

Статический метод.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L188)

### `mock.returns_for(object target, str method, object arguments, object value) -> void`

Статический метод.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L193)

### `mock.returns_when(object target, str method, fun(list<object>)->bool predicate, object value) -> void`

Статический метод.

Задаёт ответ для вызовов, аргументы которых удовлетворяют условию.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L199)

### `mock.verify(object target, str method, i32 count) -> void`

Статический метод.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L234)

### `mock.verify_never(object target, str method) -> void`

Статический метод.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L252)

### `mock.verify_where(object target, str method, fun(list<object>)->bool predicate, i32 count) -> void`

Статический метод.

Проверяет число вызовов, удовлетворяющих условию.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L211)

### `mock.verify_with(object target, str method, object arguments, i32 count) -> void`

Статический метод.

[Реализация](../../src/Kern.Runtime/Test/MockApi.cs#L243)


## mutex

Тип `mutex`.

Реентерабельный `mutex` (spec round 24): основной путь — `use var g = m.guard()`.

Фабрика и члены `mutex`.

### `enter() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L189)

### `exit() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L196)

### `guard() -> lock_guard`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L200)

### `mutex() -> mutex`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L186)

### `run<T>(fun()->T function) -> T`

Метод.

`run(f)`: выполнить функцию под замком и вернуть результат.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L214)

### `try_enter() -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L193)

### `try_guard(i32 milliseconds) -> lock_guard?`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L206)


## object

Тип `object`.

Потоки `kern.io` (spec §18c): `streamwriter` и `streamreader`. `close()`/`dispose()` идемпотентны, файл всегда закрывается.

Компилятор пока не умеет нативные имена типов (`NativeCatalog.Types` не попадает в символы), поэтому члены зарегистрированы на нативном типе `object`, а фабрики возвращают `object`; настоящий вид объекта проверяется при вызове. Когда появятся символы нативных типов, этот bridge заменится на `[KernType("streamwriter")]` и `[KernType("streamreader")]` без изменения поведения.

### `at_end -> bool (get)`

Свойство.

`at_end`: в `streamreader` не осталось данных.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L69)

### `close() -> void`

Метод.

`close()`: закрыть поток; повторный вызов ничего не делает.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L55)

### `dispose() -> void`

Метод.

`dispose()`: закрыть поток; повторный вызов безопасен.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L59)

### `flush() -> void`

Метод.

`flush()`: сбросить буфер записи на диск.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L41)

### `is_open -> bool (get)`

Свойство.

`is_open`: поток ещё не закрыт.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L64)

### `read_line() -> str?`

Метод.

`read_line()`: следующая строка без перевода строки; в конце файла — `nil`.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L46)

### `read_text() -> str`

Метод.

`read_text()`: остаток файла одной строкой.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L51)

### `write(str text) -> void`

Метод.

`write(text)`: записать строку без перевода строки.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L27)

### `write_line() -> void`

Метод.

`write_line()`: записать пустую строку.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L32)

### `write_line(str text) -> void`

Метод.

`write_line(text)`: записать строку с переводом строки.

[Реализация](../../src/Kern.Runtime/IO/StreamApi.cs#L37)


## observable

Тип `observable<T>`.

Наблюдаемый список `observable<T>` (spec §16, пример 22): хранит элементы и подписчиков `on_change(kind, item)`. Каждое изменение (`add`, `remove`, `clear`) вызывает подписчиков синхронно в порядке регистрации.

Члены и фабрика `observable<T>`.

### `add(T item) -> void`

Метод.

`add(item)`: добавить и уведомить подписчиков.

[Реализация](../../src/Kern.Runtime/Collections/ObservableApi.cs#L81)

### `clear() -> void`

Метод.

`clear()`: очистить и уведомить подписчиков.

[Реализация](../../src/Kern.Runtime/Collections/ObservableApi.cs#L90)

### `contains(T item) -> bool`

Метод.

`contains(item)`: есть ли элемент.

[Реализация](../../src/Kern.Runtime/Collections/ObservableApi.cs#L94)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: список пуст.

[Реализация](../../src/Kern.Runtime/Collections/ObservableApi.cs#L76)

### `len -> i32 (get)`

Свойство.

`len`: число элементов.

[Реализация](../../src/Kern.Runtime/Collections/ObservableApi.cs#L71)

### `observable<T>() -> observable<T>`

Конструктор.

`observable<T>()`: пустой наблюдаемый список.

[Реализация](../../src/Kern.Runtime/Collections/ObservableApi.cs#L67)

### `on_change(object callback) -> void`

Метод.

`on_change(fun(str kind, T item))`: подписаться на изменения.

[Реализация](../../src/Kern.Runtime/Collections/ObservableApi.cs#L99)

### `remove(T item) -> bool`

Метод.

`remove(item)`: удалить; `true`, если элемент был.

[Реализация](../../src/Kern.Runtime/Collections/ObservableApi.cs#L86)

### `to_list() -> list<T>`

Метод.

`to_list()`: снимок элементов.

[Реализация](../../src/Kern.Runtime/Collections/ObservableApi.cs#L105)


## parallel

Тип `parallel`.

Параллельные циклы на ядрах (spec round 24): `map`, `each`, `for_range`, `reduce`. Замыкание видит общую память (как в C#), каждый рабочий поток получает форк интерпретатора.

### `parallel.each<T>(list<T> items, fun(T)->void action) -> task<void>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L51)

### `parallel.for_range(i32 from, i32 to, fun(i32)->void action) -> task<void>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L64)

### `parallel.map<T, R>(list<T> items, fun(T)->R function) -> task<list<R>>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L27)

### `parallel.map<T, R>(list<T> items, fun(T)->R function, i32 workers) -> task<list<R>>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L37)

### `parallel.reduce<T>(list<T> items, T seed, fun(T,T)->T function) -> task<T>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L81)


## param_info

Тип `param_info`.

Описание параметра функции (`param_info`).

Члены `param_info`.

### `index -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L228)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L225)

### `type -> type (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L233)


## pca_result

Тип `pca_result`.

### `components -> list<list<f64>> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Decomposition.cs#L35)

### `explained_ratio -> list<f64> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Decomposition.cs#L41)

### `mean -> list<f64> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Decomposition.cs#L38)

### `scores -> list<list<f64>> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Decomposition.cs#L32)


## peg_grammar

Тип `peg_grammar`.

### `peg_grammar.compile(str grammar) -> result<peg_grammar,str>`

Статический метод.

Проверяет и компилирует текст правил PEG один раз.

[Реализация](../../src/Kern.Runtime/Parse/PegApi.cs#L16)

### `read(str text, i32 pos) -> result<i32,str>`

Метод.

Возвращает позицию после совпавшего фрагмента.

[Реализация](../../src/Kern.Runtime/Parse/PegApi.cs#L24)


## pipe

Тип `pipe<T>`.

Асинхронный канал `pipe<T>` (spec round 23): `send` ждёт свободного места (обратное давление), `recv` — значения. Живёт в одной VM.

Фабрика и члены `pipe<T>`.

### `close() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/PipeApi.cs#L164)

### `is_closed -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/PipeApi.cs#L148)

### `len -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/PipeApi.cs#L144)

### `pipe<T>(i32 capacity) -> pipe<T>`

Конструктор.

[Реализация](../../src/Kern.Runtime/Tasks/PipeApi.cs#L141)

### `recv() -> task<T?>`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/PipeApi.cs#L156)

### `send(T value) -> task<bool>`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/PipeApi.cs#L152)

### `try_recv() -> T?`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/PipeApi.cs#L161)


## pipe_stream

Тип `pipe_stream<T>`.
Родители: `async_iter<T>`.

Итератор по `pipe<T>` для `async loop` (spec round 23): `pipe_stream(p)` возвращает `async_iter<T>`.

Члены `pipe_stream<T>`.

### `next() -> task<T?>`

Метод.

`next() -> task<T?>` — протокол `async_iter<T>`.

[Реализация](../../src/Kern.Runtime/Tasks/PipeApi.cs#L198)

### `pipe_stream<T>(pipe<T> pipe) -> pipe_stream<T>`

Конструктор.

`pipe_stream(p)`: результат — `async_iter<T>`.

[Реализация](../../src/Kern.Runtime/Tasks/PipeApi.cs#L192)


## pool

Тип `pool`.

Пул рабочих потоков с общей памятью (spec round 24): задачи отправляются `submit`, результат приходит в потоке VM вызывающего.

Фабрика и члены `pool`.

### `close() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L292)

### `dispose() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L295)

### `is_closed -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L286)

### `pending -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L289)

### `pool() -> pool`

Конструктор.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L273)

### `pool(i32 workers) -> pool`

Конструктор.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L279)

### `submit<R>(fun()->R function) -> task<R>`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L300)

### `submit<A, R>(fun(A)->R function, A argument) -> task<R>`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L309)

### `submit<A, B, R>(fun(A,B)->R function, A first, B second) -> task<R>`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L320)

### `workers -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/ParallelApi.cs#L282)


## priority_queue

Тип `priority_queue<T>`.

Очередь с приоритетом `priority_queue<T>` (spec §16): максимум на вершине. Внутри — двоичная куча в массиве; порядок задаёт .

Члены и фабрика `priority_queue<T>` (spec §16): `push`, `pop`, `peek`, `clear`, свойства `len`/`is_empty`, `to_list` (в порядке приоритета).

### `clear() -> void`

Метод.

`clear()`: очистить очередь.

[Реализация](../../src/Kern.Runtime/Collections/PriorityQueueApi.cs#L135)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: очередь пуста.

[Реализация](../../src/Kern.Runtime/Collections/PriorityQueueApi.cs#L116)

### `len -> i32 (get)`

Свойство.

`len`: число элементов.

[Реализация](../../src/Kern.Runtime/Collections/PriorityQueueApi.cs#L111)

### `peek() -> T?`

Метод.

`peek() -> T?`: максимум без извлечения.

[Реализация](../../src/Kern.Runtime/Collections/PriorityQueueApi.cs#L131)

### `pop() -> T`

Метод.

`pop() -> T`: забрать максимум.

[Реализация](../../src/Kern.Runtime/Collections/PriorityQueueApi.cs#L126)

### `priority_queue<T>() -> priority_queue<T>`

Конструктор.

`priority_queue<T>()`: пустая очередь (максимум сверху).

[Реализация](../../src/Kern.Runtime/Collections/PriorityQueueApi.cs#L107)

### `push(object item) -> void`

Метод.

`push(v)`: добавить значение.

[Реализация](../../src/Kern.Runtime/Collections/PriorityQueueApi.cs#L121)

### `to_list() -> list<T>`

Метод.

`to_list() -> list<T>`: элементы в порядке приоритета.

[Реализация](../../src/Kern.Runtime/Collections/PriorityQueueApi.cs#L142)


## process_handle

Тип `process_handle`.

`process_handle` (spec §16): запущенный процесс с перенаправленными потоками. Строки читаются из очередей, которые наполняют асинхронные обработчики, поэтому `wait()` не блокируется на переполнении буферов.

Члены `process_handle`; первый параметр — `self`.

### `close_stdin() -> void`

Метод.

`h.close_stdin()`: закрыть стандартный ввод.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L180)

### `kill() -> void`

Метод.

`h.kill()`: завершить процесс; уже завершённый — не ошибка.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L155)

### `pid -> i32 (get)`

Свойство.

`h.pid`: идентификатор процесса.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L147)

### `stderr_read_line() -> str?`

Метод.

`h.stderr_read_line() -> str?`: строка ошибок или `nil` в конце.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L170)

### `stdout_read_line() -> str?`

Метод.

`h.stdout_read_line() -> str?`: строка вывода или `nil` в конце.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L165)

### `try_wait() -> i32?`

Метод.

`h.try_wait() -> i32?`: код, если процесс уже завершился.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L160)

### `wait() -> i32`

Метод.

`h.wait() -> i32`: дождаться завершения и вернуть код.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L151)

### `write_stdin(str text) -> void`

Метод.

`h.write_stdin(text)`: записать в стандартный ввод.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L175)


## process_output

Тип `process_output`.

`process_output` (spec §16, раунд 27): код возврата и захваченные потоки.

Члены `process_output`; первый параметр — `self`.

### `code -> i32 (get)`

Свойство.

`o.code`: код возврата; ненулевой код — не ошибка.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L24)

### `stderr -> str (get)`

Свойство.

`o.stderr`: весь поток ошибок.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L32)

### `stdout -> str (get)`

Свойство.

`o.stdout`: весь стандартный вывод.

[Реализация](../../src/Kern.Runtime/Processes/ProcessApi.cs#L28)


## property_info

Тип `property_info`.

Описание свойства (`property_info`).

Члены `property_info`.

### `attributes -> list<attribute_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L128)

### `get(object target) -> object`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L137)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L104)

### `set(object target, object value) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L160)

### `type -> type (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionInfoApi.cs#L109)


## queue

Тип `queue<T>`.

Очередь Kern-типа `queue<T>` (spec §16): FIFO, добавление в конец, извлечение из начала. Значение живёт в VM внутри ; члены — в .

Члены и фабрика Kern-типа `queue<T>` (spec §16): `enqueue`, `dequeue`, `peek`, `clear`, свойства `len`/`is_empty`, `to_list`. Элемент приходит как , типом `T` его делает binder (generic-аргумент получателя).

### `clear() -> void`

Метод.

`clear()`: очистить очередь.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L194)

### `dequeue() -> T`

Метод.

`dequeue()`: забрать из начала.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L186)

### `enqueue(T item) -> void`

Метод.

`enqueue(item)`: поставить в конец.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L182)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: очередь пуста.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L178)

### `len -> i32 (get)`

Свойство.

`len`: число элементов.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L173)

### `peek() -> T`

Метод.

`peek()`: начало без извлечения.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L190)

### `queue<T>() -> queue<T>`

Конструктор.

`queue<T>()`: пустая очередь.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L169)

### `to_list() -> list<T>`

Метод.

`to_list()`: элементы от начала к концу как `list<T>`.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L199)


## rate_limiter

Тип `rate_limiter`.

### `try_acquire() -> bool`

Метод.

Немедленно резервирует место, если оно доступно.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Rate.cs#L154)

### `wait() -> task<void>`

Метод.

Ожидает места без блокировки потока VM.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Rate.cs#L159)


## rational

Тип `rational`.

Рациональное число `rational` с компонентами `i64`. Значение всегда нормализовано: знаменатель положителен, общие делители сокращены.

Конструктор, члены и операторы `rational`.

### `add(rational other) -> rational`

Оператор `+`.

`a + b`.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L99)

### `add_scalar(i64 scalar) -> rational`

Оператор `+`.

`a + k`: прибавить целое.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L137)

### `den -> i64 (get)`

Свойство.

`r.den`: знаменатель.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L80)

### `divide(rational other) -> rational`

Оператор `/`.

`a / b`: деление (паника при нуле).

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L127)

### `divide_scalar(i64 scalar) -> rational`

Оператор `/`.

`a / k`: разделить на целое (паника при нуле).

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L161)

### `equal(rational other) -> bool`

Оператор `==`.

`a == b`.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L191)

### `greater(rational other) -> bool`

Оператор `>`.

`a > b`.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L181)

### `greater_or_equal(rational other) -> bool`

Оператор `>=`.

`a >= b`.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L186)

### `less(rational other) -> bool`

Оператор `<`.

`a < b`.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L171)

### `less_or_equal(rational other) -> bool`

Оператор `<=`.

`a <= b`.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L176)

### `multiply(rational other) -> rational`

Оператор `*`.

`a * b`.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L119)

### `multiply_scalar(i64 scalar) -> rational`

Оператор `*`.

`a * k`: умножить на целое.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L153)

### `not_equal(rational other) -> bool`

Оператор `!=`.

`a != b`.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L195)

### `num -> i64 (get)`

Свойство.

`r.num`: числитель.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L76)

### `rational(i64 num, i64 den) -> rational`

Конструктор.

`rational(num, den)`; значение сокращается.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L72)

### `subtract(rational other) -> rational`

Оператор `-`.

`a - b`.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L109)

### `subtract_scalar(i64 scalar) -> rational`

Оператор `-`.

`a - k`: вычесть целое.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L145)

### `to_f64() -> f64`

Метод.

`r.to_f64()`: приближение числом `f64`.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L86)

### `to_str() -> str`

Метод.

`r.to_str()`: `3/4` или `2` для целого.

[Реализация](../../src/Kern.Runtime/Num/RationalApi.cs#L94)


## reflect

Тип `reflect`.

`kern.reflection` (spec round 18): `reflect.define_type` и поиск типов по атрибуту. Рефлексия времени выполнения для существующих типов — члены значения `type` ().

### `reflect.define_type(str name) -> type_builder`

Статический метод.

`reflect.define_type("Name")`: начать построение типа.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L339)

### `reflect.find_function(str name) -> method_info?`

Статический метод.

`reflect.find_function(name)`: функция модуля с именем. Нативная функция находится, только если её имя однозначно; перегрузки — через `functions()`.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L424)

### `reflect.find_type(str name) -> type?`

Статический метод.

`reflect.find_type(name)`: тип по полному или короткому имени.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L398)

### `reflect.functions() -> list<method_info>`

Статический метод.

`reflect.functions()`: функции уровня модуля, затем нативные функции, использованные модулем.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L410)

### `reflect.functions_with_attribute(str name) -> list<method_info>`

Статический метод.

`reflect.functions_with_attribute(name)`.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L441)

### `reflect.module_attributes() -> list<attribute_info>`

Статический метод.

`reflect.module_attributes()`.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L453)

### `reflect.type_of(object value) -> type`

Статический метод.

`reflect.type_of(value)`: значение `type` для объекта.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L363)

### `reflect.types() -> list<type>`

Статический метод.

`reflect.types()`: объявленные типы модуля.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L388)

### `reflect.types_with_attribute(str name) -> list<type>`

Статический метод.

`reflect.types_with_attribute("entity")`: типы модуля с атрибутом.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L347)


## regex

Тип `regex`.

Скомпилированное регулярное выражение — значение Kern-типа `regex` (spec §12, §18c). Создаётся фабриками `regex(шаблон[, флаги])` и `try_new(шаблон[, флаги])` модуля `kern.regex`. В VM значение живёт в , методы и свойства — в . Флаги: `i` — без регистра, `m` — многострочный, `s` — точка включает перевод строки, `x` — пробелы в шаблоне игнорируются.

Члены Kern-типа `regex` (spec §18c): `is_match/find/find_all/replace/split`, свойства `pattern`/`options`. Первый параметр — `self` из .

Статические члены типа `regex`: позволяют писать `regex.try_new(…)` наряду с модульной формой `try_new(…)` (spec §18c).

### `regex.escape(str text) -> str`

Статический метод.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L260)

### `find(str text) -> str?`

Метод.

`find(text)`: первое совпадение или `nil`.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L144)

### `find_all(str text) -> list<str>`

Метод.

`find_all(text)`: все совпадения по порядку (пустой список — нет совпадений).

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L153)

### `find_match(str text) -> regex_match?`

Метод.

`find_match(text)`: совпадение с позициями и группами или `nil` (spec §18c). Имя `match` из спеки не парсится после точки — это ключевое слово (Q32).

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L186)

### `is_match(str text) -> bool`

Метод.

`is_match(text)`: есть ли хотя бы одно совпадение.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L139)

### `match(str text) -> regex_match?`

Метод.

`match(text)`: то же, что `find_match` (Q32, имя типа `regex_match`).

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L195)

### `options -> str (get)`

Свойство.

`options`: флаги в каноническом виде (`imsx`).

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L135)

### `pattern -> str (get)`

Свойство.

`pattern`: исходный шаблон.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L131)

### `replace(str text, fun(str)->str replacement) -> str`

Метод.

`replace(text, fun(str) -> str)`: заменить каждое совпадение результатом функции, которая получает полный текст совпадения. Паника из функции пробрасывается как паника Kern.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L166)

### `replace(str text, str replacement) -> str`

Метод.

`replace(text, replacement)`: заменить все совпадения (шаблон замены .NET: `$1`).

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L158)

### `replace_with(str text, fun(regex_match)->str transform) -> str`

Метод.

Заменяет каждое совпадение с доступом к позициям и группам.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L172)

### `split(str text) -> list<str>`

Метод.

`split(text)`: части между совпадениями.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L177)

### `regex.try_new(str pattern) -> regex?`

Статический метод.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L252)

### `regex.try_new(str pattern, str flags) -> regex?`

Статический метод.

[Реализация](../../src/Kern.Runtime/Regex/RegexApi.cs#L256)


## regex_match

Тип `regex_match`.

Результат `regex.match(text)` (spec §18c, Q32: имя `regex_match`, потому что `match` — ключевое слово). Хранит текст, позиции, полный набор групп и именованные группы; члены доступны через .

Члены `regex_match`: `text/start/end/len/groups` и `group(name|index)`.

### `end -> i32 (get)`

Свойство.

`end`: конец совпадения (не включая).

[Реализация](../../src/Kern.Runtime/Regex/RegexMatchApi.cs#L72)

### `group(i32 index) -> str?`

Метод.

`group(index)`: значение группы по номеру или `nil`.

[Реализация](../../src/Kern.Runtime/Regex/RegexMatchApi.cs#L101)

### `group(str name) -> str?`

Метод.

`group(name)`: значение именованной группы или `nil`.

[Реализация](../../src/Kern.Runtime/Regex/RegexMatchApi.cs#L96)

### `group_names -> list<str> (get)`

Свойство.

Имена групп в порядке нумерации, без числовых индексов.

[Реализация](../../src/Kern.Runtime/Regex/RegexMatchApi.cs#L91)

### `groups -> list<str> (get)`

Свойство.

`groups`: значения групп 1..N (без полного совпадения).

[Реализация](../../src/Kern.Runtime/Regex/RegexMatchApi.cs#L81)

### `len -> i32 (get)`

Свойство.

`len`: длина совпадения.

[Реализация](../../src/Kern.Runtime/Regex/RegexMatchApi.cs#L76)

### `start -> i32 (get)`

Свойство.

`start`: начало совпадения.

[Реализация](../../src/Kern.Runtime/Regex/RegexMatchApi.cs#L68)

### `text -> str (get)`

Свойство.

`text`: совпавший текст.

[Реализация](../../src/Kern.Runtime/Regex/RegexMatchApi.cs#L64)


## rgba_color

Тип `rgba_color`.

### `a -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L100)

### `alpha(f64 opacity) -> rgba_color`

Метод.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L146)

### `b -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L99)

### `contrast(rgba_color other) -> f64`

Метод.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L139)

### `darken(f64 amount) -> rgba_color`

Метод.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L158)

### `g -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L98)

### `gradient(rgba_color other, i32 steps) -> list<rgba_color>`

Метод.

Линейный градиент в sRGB, включая оба конца.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L125)

### `hex -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L96)

### `hsl -> list<f64> (get)`

Свойство.

Тон в градусах, насыщенность и светлота от 0 до 1.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L105)

### `hsv -> list<f64> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L108)

### `lighten(f64 amount) -> rgba_color`

Метод.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L157)

### `luminance -> f64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L101)

### `mix(rgba_color other, f64 amount) -> rgba_color`

Метод.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L150)

### `r -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Color/ColorApi.cs#L97)


## ring_buffer

Тип `ring_buffer<T>`.

Кольцевой буфер `ring_buffer<T>` (spec §16): очередь фиксированной ёмкости; `push` в заполненный буфер затирает самый старый элемент. Внутри — массив, голова и число элементов; порядок обхода — от старейшего к новейшему.

Фабрика и члены `ring_buffer<T>` (spec §16): `push(v)` (перезаписывает старейший), `pop() -> T?`, `peek() -> T?`, свойства `len`/`capacity`/ `is_empty`, `clear()`, `to_list()`.

### `capacity -> i32 (get)`

Свойство.

`capacity`: ёмкость буфера.

[Реализация](../../src/Kern.Runtime/Collections/RingBufferApi.cs#L108)

### `clear() -> void`

Метод.

`clear()`: очистить буфер.

[Реализация](../../src/Kern.Runtime/Collections/RingBufferApi.cs#L131)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: буфер пуст.

[Реализация](../../src/Kern.Runtime/Collections/RingBufferApi.cs#L113)

### `len -> i32 (get)`

Свойство.

`len`: число элементов.

[Реализация](../../src/Kern.Runtime/Collections/RingBufferApi.cs#L104)

### `peek() -> T?`

Метод.

`peek() -> T?`: старейший без извлечения.

[Реализация](../../src/Kern.Runtime/Collections/RingBufferApi.cs#L127)

### `pop() -> T?`

Метод.

`pop() -> T?`: забрать старейший.

[Реализация](../../src/Kern.Runtime/Collections/RingBufferApi.cs#L122)

### `push(object item) -> void`

Метод.

`push(v)`: добавить; заполненный буфер затирает старейший.

[Реализация](../../src/Kern.Runtime/Collections/RingBufferApi.cs#L117)

### `ring_buffer<T>(i32 capacity) -> ring_buffer<T>`

Конструктор.

`ring_buffer(capacity)`: пустой буфер заданной ёмкости.

[Реализация](../../src/Kern.Runtime/Collections/RingBufferApi.cs#L100)

### `to_list() -> list<T>`

Метод.

`to_list() -> list<T>`: от старейшего к новейшему.

[Реализация](../../src/Kern.Runtime/Collections/RingBufferApi.cs#L137)


## rng

Тип `rng`.

Детерминированный генератор `rng` (xorshift64).

Члены `rng`: те же операции, что у модуля, но детерминированные.

### `choice<T>(list<T> items) -> T`

Метод.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L274)

### `next_bool() -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L268)

### `next_f64() -> f64`

Метод.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L264)

### `next_i32() -> i32`

Метод.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L248)

### `next_i32(i32 max) -> i32`

Метод.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L252)

### `next_i32(i32 min, i32 max) -> i32`

Метод.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L256)

### `next_i64() -> i64`

Метод.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L260)

### `sample<T>(list<T> items, i32 count) -> list<T>`

Метод.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L289)

### `shuffle<T>(list<T> items) -> list<T>`

Метод.

[Реализация](../../src/Kern.Runtime/Random/RandomApi.cs#L280)


## rw_lock

Тип `rw_lock`.

Замок «читатели — писатель» (spec round 24).

Фабрика и члены `rw_lock`.

### `read() -> lock_guard`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L326)

### `rw_lock() -> rw_lock`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L322)

### `write() -> lock_guard`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L330)


## scheduled_job

Тип `scheduled_job`.

### `cancel() -> void`

Метод.

Отменяет все последующие запуски. Повторный вызов безопасен.

[Реализация](../../src/Kern.Runtime/Schedule/ScheduledJob.cs#L170)

### `cancelled -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Schedule/ScheduledJob.cs#L155)

### `pause() -> void`

Метод.

Останавливает таймер, пропуская запуски на время паузы.

[Реализация](../../src/Kern.Runtime/Schedule/ScheduledJob.cs#L162)

### `paused -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Schedule/ScheduledJob.cs#L152)

### `resume() -> void`

Метод.

Возобновляет отсчёт с полного интервала либо следующего календарного события.

[Реализация](../../src/Kern.Runtime/Schedule/ScheduledJob.cs#L166)

### `runs -> i64 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Schedule/ScheduledJob.cs#L158)

### `wait() -> task<void>`

Метод.

Завершается при отмене задания или передаёт панику обработчика.

[Реализация](../../src/Kern.Runtime/Schedule/ScheduledJob.cs#L175)


## secret

Тип `secret<T>`.

Значение `secret<str>`: не печатается и не сериализуется открыто.

Фабрика и члены `secret<str>` (spec §16): `reveal()` и маскирующий `to_str()`.

### `len -> i32 (get)`

Свойство.

`s.len`: длина секрета (без раскрытия содержимого).

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L721)

### `reveal() -> str`

Метод.

`s.reveal()`: настоящее значение (осознанное раскрытие).

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L712)

### `secret<T>(str value) -> secret<T>`

Конструктор.

`secret(text)`: обернуть секрет; в логах и `to_str` он виден как `secret(***)`.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L708)

### `to_str() -> str`

Метод.

`s.to_str()`: маска, не раскрывающая секрет.

[Реализация](../../src/Kern.Runtime/Security/SecurityApi.cs#L717)


## semaphore

Тип `semaphore`.

Семафор (spec round 24).

Фабрика и члены `semaphore`.

### `available -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L456)

### `release() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L471)

### `release(i32 count) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L475)

### `semaphore(i32 initial) -> semaphore`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L453)

### `try_wait() -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L463)

### `wait() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L459)

### `wait_async() -> task<void>`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/SyncApi.cs#L468)


## seq

Тип `seq<T>`.
Родители: `iter<T>`.

Ленивая последовательность `seq<T>` (spec §6, раунд 27). Генератор создаёт её вызовом функции с `yield`; обход — `loop` (через `iter<T>`) или `next()`. Цепочки `map/filter/take/skip` ленивые и не материализуют источник.

### `filter(fun(T)->bool function) -> seq<T>`

Метод.

`filter(fun(T) -> bool) -> seq<T>`: ленивый отбор.

[Реализация](../../src/Kern.Runtime/Std/SeqApi.cs#L69)

### `iter() -> seq<T>`

Метод.

`iter() -> seq<T>`: независимый курсор для повторного обхода.

[Реализация](../../src/Kern.Runtime/Std/SeqApi.cs#L27)

### `len -> i32 (get)`

Свойство.

`len`: число элементов; дочитывает последовательность до конца.

[Реализация](../../src/Kern.Runtime/Std/SeqApi.cs#L31)

### `map<U>(fun(T)->U function) -> seq<U>`

Метод.

`map<U>(fun(T) -> U) -> seq<U>`: ленивое преобразование.

[Реализация](../../src/Kern.Runtime/Std/SeqApi.cs#L59)

### `next() -> T?`

Метод.

`next() -> T?`: следующий элемент или `nil` в конце.

[Реализация](../../src/Kern.Runtime/Std/SeqApi.cs#L20)

### `skip(i32 count) -> seq<T>`

Метод.

`skip(n) -> seq<T>`: пропустить первые `n` элементов.

[Реализация](../../src/Kern.Runtime/Std/SeqApi.cs#L81)

### `take(i32 count) -> seq<T>`

Метод.

`take(n) -> seq<T>`: первые `n` элементов.

[Реализация](../../src/Kern.Runtime/Std/SeqApi.cs#L75)

### `to_list() -> list<T>`

Метод.

`to_list() -> list<T>`: материализовать последовательность с начала.

[Реализация](../../src/Kern.Runtime/Std/SeqApi.cs#L38)


## set

Тип `set<T>`.

Множество Kern-типа `set<T>` (spec §16): уникальные значения в порядке добавления, равенство — по (как у `list`). Значение живёт в VM внутри ; члены — в .

Члены и фабрика Kern-типа `set<T>` (spec §16): `add`, `remove`, `contains`, `clear`, свойства `len`/`is_empty`, `to_list`. Первый параметр членов — `self` из ; элемент приходит как , а типом `T` его делает binder (generic-аргумент получателя).

### `add(T item) -> void`

Метод.

`add(item)`: добавить, повтор игнорируется.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L72)

### `clear() -> void`

Метод.

`clear()`: очистить множество.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L84)

### `contains(T item) -> bool`

Метод.

`contains(item)`: есть ли элемент (его же использует `in`).

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L80)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: множество пусто.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L68)

### `len -> i32 (get)`

Свойство.

`len`: число элементов.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L63)

### `remove(T item) -> bool`

Метод.

`remove(item)`: удалить; `true`, если элемент был.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L76)

### `set<T>() -> set<T>`

Конструктор.

`set<T>()`: пустое множество.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L59)

### `to_list() -> list<T>`

Метод.

`to_list()`: элементы в порядке добавления как `list<T>`.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L89)


## shared

Тип `shared<T>`.

Общая ячейка `shared<T>` (spec round 24): одно значение, безопасное для чтения и записи из разных потоков.

Фабрика и члены `shared<T>`.

### `get() -> T`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L394)

### `set(T value) -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L397)

### `shared<T>(object value) -> shared<T>`

Конструктор.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L379)

### `swap(T value) -> T`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L401)

### `update(fun(T)->T function) -> T`

Метод.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L406)

### `value -> T (get)`

Свойство.

`value`: чтение общей ячейки.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L385)

### `value = object value -> void (set)`

Свойство.

`value = x`: запись общей ячейки.

[Реализация](../../src/Kern.Runtime/Threading/ConcurrentApi.cs#L390)


## signal

Тип `signal`.

Событие без аргументов: `signal` (spec round 16).

Фабрика и члены `signal` (spec round 16).

### `clear() -> void`

Метод.

`clear()`: убрать все подписки.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L153)

### `emit() -> void`

Метод.

`emit()`: вызвать всех подписчиков.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L149)

### `len -> i32 (get)`

Свойство.

`len`: число подписчиков.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L127)

### `signal() -> signal`

Конструктор.

`signal()`: пустой сигнал.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L123)

### `subscribe(object handler) -> signal`

Оператор `+`.

`sig += handler`: подписать `fun()`.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L133)

### `unsubscribe(object handler) -> signal`

Оператор `-`.

`sig -= handler`: отписать.

[Реализация](../../src/Kern.Runtime/Events/EventApi.cs#L142)


## sorted_dict

Тип `sorted_dict<T1, T2>`.

Словарь с упорядоченными ключами `sorted_dict<K, V>` (spec §16): пары хранятся по возрастанию общего порядка ключей, поэтому `keys`/`values` и обход детерминированы. Внутри — отсортированный список пар.

Члены и фабрика `sorted_dict<K, V>` (spec §16): `set/get/get_or`, `contains_key/remove/clear`, свойства `len`/`is_empty`, `keys/values/to_list`. Ключи упорядочены.

### `clear() -> void`

Метод.

`clear()`: очистить словарь.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L172)

### `contains(object key) -> bool`

Метод.

`contains(k)`: есть ли ключ (для `in`).

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L205)

### `contains_key(object key) -> bool`

Метод.

`contains_key(k)`: есть ли ключ.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L163)

### `get(object key) -> T2`

Метод.

`get(k) -> V`: значение по ключу.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L150)

### `get_or(object key, object fallback) -> T2`

Метод.

`get_or(k, fallback) -> V`: значение или запасное.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L157)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: словарь пуст.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L139)

### `keys() -> list<T1>`

Метод.

`keys() -> list<K>`: ключи по возрастанию.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L178)

### `keys -> object (get)`

Свойство.

`keys` без скобок — свойство (как у `dict`).

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L183)

### `len -> i32 (get)`

Свойство.

`len`: число пар.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L134)

### `remove(object key) -> bool`

Метод.

`remove(k)`: удалить ключ; `true`, если он был.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L168)

### `set(object key, object value) -> void`

Метод.

`set(k, v)`: записать значение.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L144)

### `sorted_dict<T1, T2>() -> sorted_dict<T1, T2>`

Конструктор.

`sorted_dict<K, V>()`: пустой словарь с упорядоченными ключами.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L130)

### `to_list() -> list<T1>`

Метод.

`to_list() -> list<K>`: ключи (протокол коллекции).

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L200)

### `values() -> list<T2>`

Метод.

`values() -> list<V>`: значения в порядке ключей.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L189)

### `values -> object (get)`

Свойство.

`values` без скобок — свойство.

[Реализация](../../src/Kern.Runtime/Collections/SortedDictApi.cs#L194)


## sorted_set

Тип `sorted_set<T>`.

Упорядоченное множество `sorted_set<T>` (spec §16): уникальные значения, всегда в возрастающем порядке общего сравнения. Внутри — отсортированный список.

Члены и фабрика `sorted_set<T>` (spec §16): `add`, `remove`, `contains`, `clear`, свойства `len`/`is_empty`, `to_list`. Элементы упорядочены по общему порядку значений.

### `add(object item) -> void`

Метод.

`add(v)`: добавить, повтор игнорируется.

[Реализация](../../src/Kern.Runtime/Collections/SortedSetApi.cs#L104)

### `clear() -> void`

Метод.

`clear()`: очистить множество.

[Реализация](../../src/Kern.Runtime/Collections/SortedSetApi.cs#L117)

### `contains(object item) -> bool`

Метод.

`contains(v)`: есть ли элемент (его же использует `in`).

[Реализация](../../src/Kern.Runtime/Collections/SortedSetApi.cs#L113)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: множество пусто.

[Реализация](../../src/Kern.Runtime/Collections/SortedSetApi.cs#L99)

### `len -> i32 (get)`

Свойство.

`len`: число элементов.

[Реализация](../../src/Kern.Runtime/Collections/SortedSetApi.cs#L94)

### `remove(object item) -> bool`

Метод.

`remove(v)`: удалить; `true`, если элемент был.

[Реализация](../../src/Kern.Runtime/Collections/SortedSetApi.cs#L109)

### `sorted_set<T>() -> sorted_set<T>`

Конструктор.

`sorted_set<T>()`: пустое упорядоченное множество.

[Реализация](../../src/Kern.Runtime/Collections/SortedSetApi.cs#L90)

### `to_list() -> list<T>`

Метод.

`to_list() -> list<T>`: элементы по возрастанию.

[Реализация](../../src/Kern.Runtime/Collections/SortedSetApi.cs#L123)


## span

Тип `span<T>`.

Изменяемый срез списка `span<T>` (spec §16): ссылается на элементы исходного `list<T>`, ничего не копируя. `set` меняет исходный список; проверка stack-only намеренно не делается (spec §16).

Фабрики и члены `span<T>` (spec §16): `span(list)` и `span(list, start, len)`, свойства `len`/`is_empty`, `get/set/to_list`.

### `get(i32 index) -> T`

Метод.

`get(i) -> T`: элемент среза.

[Реализация](../../src/Kern.Runtime/Collections/SpanApi.cs#L95)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: срез пуст.

[Реализация](../../src/Kern.Runtime/Collections/SpanApi.cs#L90)

### `len -> i32 (get)`

Свойство.

`len`: длина среза.

[Реализация](../../src/Kern.Runtime/Collections/SpanApi.cs#L85)

### `set(i32 index, object value) -> void`

Метод.

`set(i, v)`: записать элемент среза (виден в источнике).

[Реализация](../../src/Kern.Runtime/Collections/SpanApi.cs#L99)

### `span<T>(list<T> list) -> span<T>`

Конструктор.

`span(list)`: весь список как изменяемый срез.

[Реализация](../../src/Kern.Runtime/Collections/SpanApi.cs#L71)

### `span<T>(list<T> list, i32 start, i32 length) -> span<T>`

Конструктор.

`span(list, start, len)`: участок списка как изменяемый срез.

[Реализация](../../src/Kern.Runtime/Collections/SpanApi.cs#L81)

### `to_list() -> list<T>`

Метод.

`to_list() -> list<T>`: копия видимых элементов.

[Реализация](../../src/Kern.Runtime/Collections/SpanApi.cs#L105)


## sparse_matrix

Тип `sparse_matrix`.

Разреженная матрица `sparse_matrix`: COO-хранилище «(строка, столбец) → значение»; нулевые элементы не хранятся, повторяющиеся координаты складываются.

Члены нативного типа `sparse_matrix`.

### `add(sparse_matrix other) -> sparse_matrix`

Метод.

`a.add(b)`: сумма разреженных матриц одинакового размера.

[Реализация](../../src/Kern.Runtime/Num/SparseMatrix.cs#L61)

### `cols -> i32 (get)`

Свойство.

`a.cols`: число столбцов.

[Реализация](../../src/Kern.Runtime/Num/SparseMatrix.cs#L34)

### `get(i32 row, i32 column) -> f64`

Метод.

`a.get(row, col)`: элемент матрицы; вне матрицы — паника.

[Реализация](../../src/Kern.Runtime/Num/SparseMatrix.cs#L43)

### `matmul(sparse_matrix other) -> sparse_matrix`

Метод.

`a.matmul(b)`: произведение разреженных матриц.

[Реализация](../../src/Kern.Runtime/Num/SparseMatrix.cs#L67)

### `matvec(object vector) -> list<f64>`

Метод.

`a.matvec(x)`: произведение разреженной матрицы на плотный вектор.

[Реализация](../../src/Kern.Runtime/Num/SparseMatrix.cs#L73)

### `nonzeros -> i32 (get)`

Свойство.

`a.nonzeros`: число сохранённых ненулевых элементов.

[Реализация](../../src/Kern.Runtime/Num/SparseMatrix.cs#L38)

### `rows -> i32 (get)`

Свойство.

`a.rows`: число строк.

[Реализация](../../src/Kern.Runtime/Num/SparseMatrix.cs#L29)

### `to_dense() -> list<list<f64>>`

Метод.

`a.to_dense()`: обычная матрица `list<list<f64>>`.

[Реализация](../../src/Kern.Runtime/Num/SparseMatrix.cs#L52)

### `transpose() -> sparse_matrix`

Метод.

`a.transpose()`: транспонированная разреженная матрица.

[Реализация](../../src/Kern.Runtime/Num/SparseMatrix.cs#L56)


## stack

Тип `stack<T>`.

Стек Kern-типа `stack<T>` (spec §16): LIFO, добавление и извлечение с конца. Значение живёт в VM внутри ; члены — в .

Члены и фабрика Kern-типа `stack<T>` (spec §16): `push`, `pop`, `peek`, `clear`, свойства `len`/`is_empty`, `to_list`. Элемент приходит как , типом `T` его делает binder (generic-аргумент получателя).

### `clear() -> void`

Метод.

`clear()`: очистить стек.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L294)

### `is_empty -> bool (get)`

Свойство.

`is_empty`: стек пуст.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L278)

### `len -> i32 (get)`

Свойство.

`len`: число элементов.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L273)

### `peek() -> T`

Метод.

`peek()`: вершина без снятия.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L290)

### `pop() -> T`

Метод.

`pop()`: снять с вершины.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L286)

### `push(T item) -> void`

Метод.

`push(item)`: положить на вершину.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L282)

### `stack<T>() -> stack<T>`

Конструктор.

`stack<T>()`: пустой стек.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L269)

### `to_list() -> list<T>`

Метод.

`to_list()`: элементы от дна к вершине как `list<T>`.

[Реализация](../../src/Kern.Runtime/Collections/ContainersApi.cs#L299)


## stopwatch

Тип `stopwatch`.

Секундомер (`stopwatch`, spec §18c).

Члены `stopwatch`.

### `elapsed -> duration (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L353)

### `reset() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L362)

### `start() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L356)

### `stop() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L359)

### `stopwatch() -> object`

Конструктор.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L349)


## str

Тип `str`.

Члены встроенного `str` (spec §7, §12). Первый параметр — `self`, все методы — статические расширения; `len`/`is_empty` — настоящие свойства.

### `chars() -> list<char>`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L83)

### `contains(str value) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L39)

### `ends_with(str value) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L45)

### `grapheme_at(i32 index) -> str`

Метод.

`s.grapheme_at(i)`: графема по индексу (отрицательный — с конца).

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L112)

### `grapheme_len -> i32 (get)`

Свойство.

`s.grapheme_len`: число графемных кластеров.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L100)

### `graphemes() -> list<str>`

Метод.

`s.graphemes()`: пользовательские графемные кластеры (Unicode).

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L88)

### `index_of(str value) -> i32`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L48)

### `is_blank() -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L141)

### `is_empty -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L21)

### `join(str separator) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L193)

### `last_index_of(str value) -> i32`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L51)

### `len -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L18)

### `lines() -> list<str>`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L189)

### `lower() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L27)

### `normalize(str form) -> str`

Метод.

`s.normalize(form)`: Unicode NFC/NFD/NFKC/NFKD.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L125)

### `pad_left(i32 width, char fill) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L181)

### `pad_right(i32 width, char fill) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L184)

### `repeat(i32 count) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L174)

### `replace(str old_value, str new_value) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L71)

### `split(str separator) -> list<str>`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L76)

### `starts_with(str value) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L42)

### `substring(i32 start) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L55)

### `substring(i32 start, i32 length) -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L62)

### `to_bool() -> bool?`

Метод.

Строго `"true"`/`"false"` (ordinal); иначе nil.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L165)

### `to_f64() -> f64?`

Метод.

Дробное по инвариантной культуре (обычные формы с точкой и экспонентой); nil — не разобралось.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L158)

### `to_i32() -> i32?`

Метод.

Целое по инвариантной культуре; nil при ошибке разбора или переполнении.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L147)

### `to_i64() -> i64?`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L152)

### `trim() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L30)

### `trim_end() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L36)

### `trim_start() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L33)

### `upper() -> str`

Метод.

[Реализация](../../src/Kern.Runtime/Text/StringApi.cs#L24)


## stream

Тип `stream`.

Общее состояние потоков: закрытие идемпотентно.


## streamreader

Тип `streamreader`.
Родители: `stream`.

Поток чтения UTF-8.


## streamwriter

Тип `streamwriter`.
Родители: `stream`.

Поток записи UTF-8 без BOM.


## string_builder

Тип `string_builder`.

Эффективная сборка строк: `string_builder` хранит и дописывает за O(1) амортизированно, поэтому цикл не превращается в O(n²) из-за конкатенации `str`. Значение — handle-тип, передаётся по ссылке.

Фабрика и члены `string_builder` (spec §16): `string_builder()`, `append(...)`, `append_line(...)`, `to_str()`, `len`, `clear()`.

### `append(bool value) -> string_builder`

Метод.

`b.append(bool)`: дописать `true`/`false`.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L86)

### `append(char symbol) -> string_builder`

Метод.

`b.append(char)`: дописать символ.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L54)

### `append(f64 value) -> string_builder`

Метод.

`b.append(f64)`: дописать дробное (инвариантная культура).

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L78)

### `append(i32 value) -> string_builder`

Метод.

`b.append(i32)`: дописать целое.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L62)

### `append(i64 value) -> string_builder`

Метод.

`b.append(i64)`: дописать длинное целое.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L70)

### `append(str text) -> string_builder`

Метод.

`b.append(text)`: дописать строку.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L46)

### `append_line() -> string_builder`

Метод.

`b.append_line()`: дописать перевод строки.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L102)

### `append_line(str text) -> string_builder`

Метод.

`b.append_line(text)`: дописать строку и перевод строки.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L94)

### `clear() -> void`

Метод.

`b.clear()`: очистить буфер для повторного использования.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L118)

### `is_empty -> bool (get)`

Свойство.

`b.is_empty`: буфер пуст.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L114)

### `len -> i32 (get)`

Свойство.

`b.len`: число уже добавленных символов.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L109)

### `string_builder() -> string_builder`

Конструктор.

`string_builder()`: пустой буфер.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L31)

### `string_builder(i32 capacity) -> string_builder`

Конструктор.

`string_builder(capacity)`: буфер с начальной ёмкостью.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L37)

### `to_str() -> str`

Метод.

`b.to_str()`: готовый текст.

[Реализация](../../src/Kern.Runtime/Text/StringBuilderApi.cs#L123)


## svd_result

Тип `svd_result`.

### `u -> list<list<f64>> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Decomposition.cs#L16)

### `values -> list<f64> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Decomposition.cs#L19)

### `vt -> list<list<f64>> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Num/NumApi.Decomposition.cs#L22)


## task

Тип `task<T>`.

Члены `task<T>` (spec round 23).

### `cancel() -> void`

Метод.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L385)

### `cancelled -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L377)

### `done -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L371)

### `error -> str? (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L382)

### `failed -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L374)

### `result -> T (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L389)


## task_group

Тип `task_group`.

Группа, владеющая задачами до их завершения.

### `start<T>(fun(cancel_token)->task<T> factory) -> void`

Метод.

Запускает дочернюю задачу с результатом и передаёт ей токен группы.

[Реализация](../../src/Kern.Runtime/Tasks/TaskGroup.cs#L136)

### `start(fun(cancel_token)->task<void> factory) -> void`

Метод.

Запускает дочернюю задачу и передаёт ей токен группы.

[Реализация](../../src/Kern.Runtime/Tasks/TaskGroup.cs#L131)

### `token -> cancel_token (get)`

Свойство.

Токен отмены области, доступный телу группы.

[Реализация](../../src/Kern.Runtime/Tasks/TaskGroup.cs#L126)


## task_queue

Тип `task_queue`.

### `count -> i32 (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Priority.cs#L83)

### `enqueue(i32 priority, fun()->void callback) -> void`

Метод.

Добавляет функцию в очередь. При одинаковом приоритете сохраняется порядок добавления.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Priority.cs#L88)

### `enqueue_async(i32 priority, fun()->task<void> callback) -> void`

Метод.

Добавляет асинхронную функцию, завершения которой очередь дождётся перед следующим вызовом.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Priority.cs#L93)

### `run() -> task<void>`

Метод.

Последовательно опустошает очередь. При панике оставшиеся задания сохраняются до следующего запуска.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Priority.cs#L98)


## tasks

Тип `tasks`.

Комбинаторы задач `tasks.*` (spec round 23): `all/any/race/settled/select/ timeout/delay/run/from_result/from_error/with_cancel/retry/yield_now`. Все задачи живут в одном цикле событий VM — это кооперативная конкурентность; параллелизм на ядрах дают `parallel` и `pool`.

### `tasks.all<T>(list<task<T>> tasks) -> task<list<T>>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L25)

### `tasks.any<T>(list<task<T>> tasks) -> task<T>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L59)

### `tasks.debounce(duration interval) -> debounce_gate`

Статический метод.

Пропускает последнее событие после периода тишины.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Rate.cs#L13)

### `tasks.delay(i32 milliseconds) -> task<void>`

Статический метод.

`tasks.delay(ms)`: пауза, не блокирующая цикл событий.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L215)

### `tasks.from_error<T>(str message) -> task<T>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L236)

### `tasks.from_result<T>(T value) -> task<T>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L231)

### `tasks.priority_queue() -> task_queue`

Статический метод.

Создаёт очередь отложенных вызовов. Больший приоритет выполняется первым.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Priority.cs#L12)

### `tasks.race<T>(list<task<T>> tasks) -> task<T>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L92)

### `tasks.rate_limit(i32 count, duration interval) -> rate_limiter`

Статический метод.

Ограничивает число событий в скользящем окне. Ожидающие обслуживаются в порядке поступления.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Rate.cs#L22)

### `tasks.retry<T>(fun()->task<T> function, i32 attempts, i32 delay_milliseconds) -> task<T>`

Статический метод.

`tasks.retry(f, attempts, delay_ms)`: повторять асинхронную функцию до успеха.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L264)

### `tasks.run<T>(fun()->T function) -> task<T>`

Статический метод.

`tasks.run(f)`: запустить функцию корутиной в этом цикле событий.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L226)

### `tasks.scope(fun(task_group)->task<void> body) -> task<void>`

Статический метод.

Выполняет тело области и дожидается всех её задач.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Scope.cs#L13)

### `tasks.scope(fun(task_group)->task<void> body, cancel_token parent) -> task<void>`

Статический метод.

Выполняет область с кооперативной отменой от родительского токена.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Scope.cs#L20)

### `tasks.select<T>(list<task<T>> tasks) -> task<i32>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L157)

### `tasks.settled<T>(list<task<T>> tasks) -> task<list<result<T, str>>>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L120)

### `tasks.throttle(duration interval) -> rate_limiter`

Статический метод.

Пропускает одно событие за интервал, начиная с первого.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.Rate.cs#L17)

### `tasks.timeout<T>(task<T> pending, i32 milliseconds) -> task<result<T, str>>`

Статический метод.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L186)

### `tasks.with_cancel<T>(task<T> pending, object token) -> task<T>`

Статический метод.

`tasks.with_cancel(task, token)`: отменить задачу вместе с токеном.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L243)

### `tasks.yield_now() -> task<void>`

Статический метод.

`tasks.yield_now()`: отдать управление другим задачам.

[Реализация](../../src/Kern.Runtime/Tasks/TasksApi.cs#L220)


## test_generator

Тип `test_generator<T>`.

Генератор значений и кандидатов для уменьшения контрпримера.


## thread

Тип `thread`.

`thread.*` (spec round 24): запуск потоков с общей памятью, сон, идентификатор, выполнение в общем пуле. Потоки видят те же объекты, статику и замыкания.

### `thread.cpu_count() -> i32`

Статический метод.

`thread.cpu_count()`: число логических ядер.

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L182)

### `thread.current_id() -> i32`

Статический метод.

`thread.current_id()`: идентификатор текущего управляемого потока.

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L187)

### `thread.run<T>(fun()->T function) -> task<T>`

Статический метод.

`thread.run(f)`: выполнить в общем пуле, не блокируя цикл событий.

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L159)

### `thread.run_with<TArgument, T>(fun(TArgument)->T function, TArgument argument) -> task<T>`

Статический метод.

`thread.run_with(f, arg)`.

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L169)

### `thread.sleep(i32 milliseconds) -> void`

Статический метод.

`thread.sleep(ms)`: блокирующая пауза текущего потока.

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L173)

### `thread.spawn<T>(fun()->T function) -> worker<T>`

Статический метод.

`thread.spawn(f)`: запустить функцию без аргументов в новом потоке.

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L132)

### `thread.spawn_with<TArgument, T>(fun(TArgument)->T function, TArgument argument) -> worker<T>`

Статический метод.

`thread.spawn_with(f, arg)`: запустить функцию с одним аргументом.

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L139)

### `thread.spawn_with<TFirst, TSecond, T>(fun(TFirst,TSecond)->T function, TFirst first, TSecond second) -> worker<T>`

Статический метод.

`thread.spawn_with(f, a, b)`: запустить функцию с двумя аргументами.

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L151)

### `thread.yield() -> void`

Статический метод.

`thread.yield()`: уступить процессор другому потоку.

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L177)


## time_zone

Тип `time_zone`.

Часовой пояс `time_zone`.

Члены `time_zone`.

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L81)

### `offset_minutes -> i32 (get)`

Свойство.

`tz.offset_minutes`: смещение от UTC сейчас.

[Реализация](../../src/Kern.Runtime/Time/TimeApi.cs#L86)


## type

Тип `type`.

Члены значения `type` (spec round 18): `name`, `fields`, `has_attribute`, `attribute`, `get_method`, `create`, `get`. Значение приходит как в `KValue.Ref`.

Полная поверхность значения `type` (spec round 18).

### `args -> list<type> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L23)

### `attribute(str name) -> attribute_info?`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L277)

### `attributes_of -> list<attribute_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L87)

### `constructors -> list<method_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L74)

### `create(object arguments) -> object`

Метод.

`create([args])`: создать экземпляр через конструктор (или поля).

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L294)

### `enum_names() -> list<str>`

Метод.

`enum_names()`: имена вариантов union-типа.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L124)

### `fields -> list<field_info> (get)`

Свойство.

`fields`: экземплярные поля в порядке раскладки.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L256)

### `full_name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L14)

### `get(object target, str name) -> object`

Метод.

`get(obj, "field")`: значение поля или геттера свойства.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L324)

### `get_field(str name) -> field_info?`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L147)

### `get_method(str name) -> method_info?`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L285)

### `get_methods(str name) -> list<method_info>`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L173)

### `get_property(str name) -> property_info?`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L161)

### `has_attribute(str name) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L272)

### `is_abstract -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L107)

### `is_assignable_from(object other) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L241)

### `is_declared -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L117)

### `is_enum -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L102)

### `is_instance(object value) -> bool`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L225)

### `is_interface -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L112)

### `is_unit -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L97)

### `methods -> list<method_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L66)

### `name -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/ReflectionApi.cs#L245)

### `parents -> list<type> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L36)

### `properties -> list<property_info> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L58)

### `set(object target, str name, object value) -> void`

Метод.

`set(obj, name, value)`: записать поле или свойство.

[Реализация](../../src/Kern.Runtime/Reflection/TypeMembersApi.cs#L183)


## type_builder

Тип `type_builder`.

Динамический тип, собранный `reflect.define_type` (spec round 18): поля задаются во время выполнения, `build()` возвращает значение `type`.

Члены `type_builder`.

### `as_unit() -> type_builder`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L193)

### `attribute(str name) -> type_builder`

Метод.

`attribute(name[, args])`: атрибут типа.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L273)

### `attribute(str name, object arguments) -> type_builder`

Метод.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L279)

### `build() -> type`

Метод.

`build()`: зафиксировать тип и вернуть значение `type`.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L291)

### `field(str name, object type) -> type_builder`

Метод.

`field(name, type)`: добавить поле; возвращает builder.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L211)

### `field_attribute(str name) -> type_builder`

Метод.

`field_attribute(name)`: атрибут последнего поля.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L218)

### `generic(str name) -> type_builder`

Метод.

`generic(name)`: добавить generic-параметр.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L199)

### `method(str name, object parameters, object return_type, object function) -> type_builder`

Метод.

`method(name, params, return_type, function)`: экземплярный метод.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L229)

### `parent(object type) -> type_builder`

Метод.

`parent(type)`: добавить родителя.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L205)

### `property(str name, object type, object getter) -> type_builder`

Метод.

`property(name, type, getter)`: свойство только для чтения.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L255)

### `property(str name, object type, object getter, object setter) -> type_builder`

Метод.

`property(name, type, getter, setter)`.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L267)

### `static_method(str name, object parameters, object return_type, object function) -> type_builder`

Метод.

`static_method(name, params, return_type, function)`.

[Реализация](../../src/Kern.Runtime/Reflection/TypeBuilderApi.cs#L245)


## validation_error

Тип `validation_error`.

### `field -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Validation/ValidationApi.cs#L20)

### `message -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Validation/ValidationApi.cs#L26)

### `rule -> str (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Validation/ValidationApi.cs#L23)


## validation_result

Тип `validation_result`.

### `errors -> list<validation_error> (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Validation/ValidationApi.cs#L42)

### `is_valid -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Validation/ValidationApi.cs#L37)


## vec2

Тип `vec2`.

Вектор из двух `f64` (`vec2`).

Конструктор, члены и операторы `vec2`.

### `add(vec2 other) -> vec2`

Оператор `+`.

`a + b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L50)

### `divide(f64 scalar) -> vec2`

Оператор `/`.

`v / k`: деление на скаляр (паника при нуле).

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L65)

### `dot(vec2 other) -> f64`

Метод.

`a.dot(b)`: скалярное произведение.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L40)

### `equal(vec2 other) -> bool`

Оператор `==`.

`a == b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L70)

### `length -> f64 (get)`

Свойство.

`v.length`: евклидова норма.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L35)

### `multiply(f64 scalar) -> vec2`

Оператор `*`.

`v * k`: умножение на скаляр.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L60)

### `normalized() -> vec2`

Метод.

`v.normalized()`: единичный вектор (паника для нулевого).

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L45)

### `not_equal(vec2 other) -> bool`

Оператор `!=`.

`a != b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L74)

### `subtract(vec2 other) -> vec2`

Оператор `-`.

`a - b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L55)

### `to_str() -> str`

Метод.

`v.to_str()`: `vec2(1.5, -2)`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L80)

### `vec2(f64 x, f64 y) -> vec2`

Конструктор.

`vec2(x, y)`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L23)

### `x -> f64 (get)`

Свойство.

`v.x`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L27)

### `y -> f64 (get)`

Свойство.

`v.y`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L31)


## vec3

Тип `vec3`.

Вектор из трёх `f64` (`vec3`).

Конструктор, члены и операторы `vec3`.

### `add(vec3 other) -> vec3`

Оператор `+`.

`a + b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L139)

### `divide(f64 scalar) -> vec3`

Оператор `/`.

`v / k`: деление на скаляр (паника при нуле).

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L154)

### `dot(vec3 other) -> f64`

Метод.

`a.dot(b)`: скалярное произведение.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L129)

### `equal(vec3 other) -> bool`

Оператор `==`.

`a == b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L163)

### `length -> f64 (get)`

Свойство.

`v.length`: евклидова норма.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L124)

### `multiply(f64 scalar) -> vec3`

Оператор `*`.

`v * k`: умножение на скаляр.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L149)

### `normalized() -> vec3`

Метод.

`v.normalized()`: единичный вектор (паника для нулевого).

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L134)

### `not_equal(vec3 other) -> bool`

Оператор `!=`.

`a != b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L167)

### `subtract(vec3 other) -> vec3`

Оператор `-`.

`a - b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L144)

### `to_str() -> str`

Метод.

`v.to_str()`: `vec3(1, 2, 3)`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L173)

### `vec3(f64 x, f64 y, f64 z) -> vec3`

Конструктор.

`vec3(x, y, z)`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L108)

### `x -> f64 (get)`

Свойство.

`v.x`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L112)

### `y -> f64 (get)`

Свойство.

`v.y`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L116)

### `z -> f64 (get)`

Свойство.

`v.z`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L120)


## vec4

Тип `vec4`.

Вектор из четырёх `f64` (`vec4`).

Конструктор, члены и операторы `vec4`.

### `add(vec4 other) -> vec4`

Оператор `+`.

`a + b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L240)

### `divide(f64 scalar) -> vec4`

Оператор `/`.

`v / k`: деление на скаляр (паника при нуле).

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L260)

### `dot(vec4 other) -> f64`

Метод.

`a.dot(b)`: скалярное произведение.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L228)

### `equal(vec4 other) -> bool`

Оператор `==`.

`a == b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L269)

### `length -> f64 (get)`

Свойство.

`v.length`: евклидова норма.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L223)

### `multiply(f64 scalar) -> vec4`

Оператор `*`.

`v * k`: умножение на скаляр.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L252)

### `normalized() -> vec4`

Метод.

`v.normalized()`: единичный вектор (паника для нулевого).

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L235)

### `not_equal(vec4 other) -> bool`

Оператор `!=`.

`a != b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L274)

### `subtract(vec4 other) -> vec4`

Оператор `-`.

`a - b`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L246)

### `to_str() -> str`

Метод.

`v.to_str()`: `vec4(1, 2, 3, 4)`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L280)

### `vec4(f64 x, f64 y, f64 z, f64 w) -> vec4`

Конструктор.

`vec4(x, y, z, w)`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L202)

### `w -> f64 (get)`

Свойство.

`v.w`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L218)

### `x -> f64 (get)`

Свойство.

`v.x`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L206)

### `y -> f64 (get)`

Свойство.

`v.y`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L210)

### `z -> f64 (get)`

Свойство.

`v.z`.

[Реализация](../../src/Kern.Runtime/Num/VectorApi.cs#L214)


## worker

Тип `worker<T>`.

Запущенный поток с результатом `T` (spec round 24). Все потоки видят одни и те же объекты и статику; каждый рабочий поток получает собственный форк интерпретатора.

Фабрика и члены `worker<T>` (spec round 24).

### `is_done -> bool (get)`

Свойство.

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L86)

### `join() -> result<T, str>`

Метод.

Блокирующее ожидание в синхронном коде. В async компилятор подставляет await worker.wait().

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L92)

### `wait() -> task<result<T, str>>`

Метод.

Асинхронное ожидание: `await w.wait()`.

[Реализация](../../src/Kern.Runtime/Threading/ThreadApi.cs#L103)


## xml_node

Тип `xml_node`.

`kern.xml` (spec §18): разбор XML через и нативный handle-тип `xml_node` с членами `name/full_name/namespace/prefix/text/cdata/comments/ children/attr/attr_ns/child/find_all/find_all_ns/add/to_str`.

Члены `xml_node`; первый параметр — `self`.

### `add(xml_node child) -> void`

Метод.

`add(child)`: добавить дочерний элемент.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L113)

### `attr(str name) -> str?`

Метод.

`attr(name)`: значение атрибута или `nil`.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L78)

### `attr_ns(str uri, str name) -> str?`

Метод.

`attr_ns(uri, name)`: значение атрибута в пространстве имён или `nil`.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L87)

### `cdata -> str? (get)`

Свойство.

`cdata`: содержимое CDATA-секций или `nil`.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L60)

### `child(str name) -> xml_node?`

Метод.

`child(name)`: первый дочерний элемент с именем или `nil`.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L92)

### `children -> list<xml_node> (get)`

Свойство.

`children`: дочерние элементы.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L73)

### `comments -> list<str> (get)`

Свойство.

`comments`: комментарии внутри элемента.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L68)

### `find_all(str name) -> list<xml_node>`

Метод.

`find_all(name)`: все потомки с именем (в порядке документа).

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L102)

### `find_all_ns(str uri, str name) -> list<xml_node>`

Метод.

`find_all_ns(uri, name)`: потомки в указанном пространстве имён.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L108)

### `full_name -> str (get)`

Свойство.

`full_name`: имя в форме `{uri}local` (или просто `local`).

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L34)

### `name -> str (get)`

Свойство.

`name`: имя элемента.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L29)

### `namespace -> str? (get)`

Свойство.

`namespace`: URI пространства имён или `nil`.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L39)

### `prefix -> str? (get)`

Свойство.

`prefix`: префикс пространства имён или `nil`.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L47)

### `text -> str (get)`

Свойство.

`text`: текстовое содержимое элемента (включая CDATA).

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L55)

### `to_str() -> str`

Метод.

`to_str()`: сериализованный XML элемента.

[Реализация](../../src/Kern.Runtime/Xml/XmlApi.cs#L117)
