# Криптография в `kern.security`

Для вызовов вида `security.blake3(...)` подключи `use kern.security.*`.
Полный перечень функций есть в [каталоге стандартной библиотеки](Kern.Runtime.md#kernsecurity).
BLAKE3, Ed25519, Argon2id и bcrypt используют [Bouncy Castle C# 2.7.0](https://www.nuget.org/packages/BouncyCastle.Cryptography/).
Интеграция проверена внутренним обзором ([docs/CRYPTO_REVIEW.md](../CRYPTO_REVIEW.md)) и покрыта эталонными векторами и негативными тестами. Внешний независимый криптоаудит всё ещё рекомендуется.

## BLAKE3

| Сигнатура | Результат |
|---|---|
| `blake3(str text) -> str` | Хеш текста длиной 32 байта в нижнем регистре hex |
| `blake3(str text, i32 size) -> str` | Хеш заданной длины в hex |
| `blake3_keyed(str key, str text) -> str` | Ключевой хеш длиной 32 байта в hex |
| `blake3_keyed(str key, str text, i32 size) -> str` | Ключевой хеш заданной длины в hex |

Текст и ключ кодируются в UTF-8. Размер от 1 до 1024 задаётся в байтах до
преобразования в hex. Ключ должен занимать ровно 32 байта. Неверный размер или
длина ключа вызывают панику.

## Ed25519

| Сигнатура | Результат |
|---|---|
| `ed25519_generate() -> str` | Случайный 32-байтовый закрытый seed в Base64 |
| `ed25519_public(str private_key) -> str` | 32-байтовый открытый ключ в Base64 |
| `ed25519_sign(str private_key, str text) -> result<str, str>` | 64-байтовая подпись в Base64 или ошибка с описанием |
| `ed25519_verify(str public_key, str text, str signature) -> bool` | Результат проверки подписи для текста, закодированного в UTF-8 |

`ed25519_public` вызывает панику при неверном seed. `ed25519_sign` возвращает
`Err` при неверном seed. `ed25519_verify` возвращает `false` для недействительной
подписи, в том числе при неверном формате ключа или подписи.

## JWT HS256

| Сигнатура | Результат |
|---|---|
| `jwt_sign(str payload_json, str secret) -> str` | JWT с заголовком `{"alg":"HS256","typ":"JWT"}` |
| `jwt_verify(str token, str secret) -> result<str, str>` | Payload JSON, если подпись и `alg` верны |
| `jwt_verify_claims(str token, str secret) -> result<str, str>` | То же с проверкой `exp`/`nbf` без допуска |
| `jwt_verify_claims(str token, str secret, i64 leeway_seconds) -> result<str, str>` | То же с допуском по времени |
| `jwt_verify_claims(str token, str secret, i64 leeway, str issuer, str audience) -> result<str, str>` | То же с проверкой `iss` и `aud` |

`jwt_verify` проверяет только подпись HS256 и заголовок `"alg":"HS256"`.
`jwt_verify_claims` дополнительно проверяет стандартные claims: `exp` и `nbf`
учитываются, если присутствуют (`exp <= now - leeway` — истёк, `nbf > now + leeway` —
ещё не действует), `iss`/`aud` — только при непустом ожидаемом значении. `aud`
может быть строкой или массивом строк. `leeway_seconds` по умолчанию равен 0 и
не должен быть отрицательным. Успех возвращает payload JSON, ошибка — `Err`.

## Байтовые ключи и пароли

Все ключи и пароли `kern.security` и `kern.crypto` принимают вместо `str` значение
`collection<u8>` (`list<u8>` или `array<u8>`): `hmac_sha512`, `blake2b_keyed`,
`blake3_keyed`, `aes_gcm_encrypt/decrypt`, `chacha20_encrypt/decrypt`,
`ed25519_public/sign`, `jwt_sign/verify/verify_claims`,
`argon2id_hash/verify`, `bcrypt_hash/verify`, `crypto.hash_password/verify_password`.
Байтовые перегрузки удобны для секретов, которые не являются корректным UTF-8.
Входные байты копируются во временный буфер и затираются после вызова; исходный
контейнер очищает вызывающий код. Байтовый bcrypt принимает до 72 байт и
допускает NUL.

## Пароли

| Сигнатура | Результат |
|---|---|
| `argon2id_hash(str password) -> str` | Запись PHC Argon2id v=19. Память 65536 КиБ, 3 прохода, 1 линия |
| `argon2id_hash(str password, i32 memory_kib, i32 iterations, i32 parallelism) -> str` | Запись PHC с заданной памятью, числом проходов и линий |
| `argon2id_verify(str password, str encoded) -> bool` | Совпадение пароля с записью PHC Argon2id v=19 |
| `bcrypt_hash(str password) -> str` | Запись bcrypt в формате `$2b$` со стоимостью 12 |
| `bcrypt_hash(str password, i32 cost) -> str` | Запись bcrypt с заданной стоимостью |
| `bcrypt_verify(str password, str encoded) -> bool` | Совпадение пароля с записью bcrypt `$2a$`, `$2b$` или `$2y$` |

Хеширование использует случайную 16-байтовую соль при каждом вызове.
Argon2id записывает 32-байтовый хеш. Его параметры хранятся вместе с солью и хешем, например
`$argon2id$v=19$m=65536,t=3,p=1$<salt>$<hash>`. Соль и хеш закодированы в Base64 без `=`.
Допустимы 1–4 линии, 1–10 проходов и память от восьми КиБ на линию до 262144 КиБ
на вызов. При проверке длина соли может составлять 8–64 байта, длина хеша 16–64 байта.

Для bcrypt допустима стоимость 4–16 и пароль длиной до 72 байт UTF-8 без NUL
(`U+0000`). Неверные параметры при хешировании вызывают панику. Проверка
возвращает `false` при несовпадении пароля, неверном формате записи или выходе
её параметров за ограничения API. `crypto.hash_password` и `crypto.verify_password`
используют свой формат PBKDF2-SHA256. Проверка принимает 1..1 000 000 итераций, соль
8..64 байта и хеш 16..64 байта; при выходе за эти границы возвращается `false`.

```kern
use kern.security.*

fun hash_for_storage(str password) -> str
	security.argon2id_hash(password)

fun check_password(str password, str stored) -> bool
	security.argon2id_verify(password, stored)

fun verify_signature(str public_key, str body, str signature) -> bool
	security.ed25519_verify(public_key, body, signature)
```
