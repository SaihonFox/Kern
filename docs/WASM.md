# WebAssembly

`kernc wasm` компилирует файл или приложение Kern в байткод и встраивает его в VM. NetWasm.Sdk 0.18.0 собирает VM с программой в WebAssembly. Для сборки нужен установленный dotnet SDK (проверено на .NET 11) и при первом восстановлении пакетов доступ к NuGet. Исходники хоста входят в kernc. Целевой фреймворк гостевого проекта — net10.0-netwasm, основное решение использует .NET 11.

## WASI Preview 2

~~~powershell
kernc wasm examples/42_wasm -o hello.wasm
wasmtime hello.wasm Мир
~~~

~~~text
WebAssembly
Привет, Мир!
1
4
9
~~~

По умолчанию результат записывается в dist/wasm/<имя>.wasm рядом с исходным файлом или внутри проекта. Для запуска нужен хост WASI Preview 2. При запуске одиночного компонента NetWasm может вывести в stderr предупреждение об отсутствии файла .type-symbols. Оно относится к именам внутренних CLR-типов в диагностике. Обычный вывод программы идёт в stdout.

## Браузер

~~~powershell
kernc wasm examples/42_wasm/src/main.kern --target browser -o site
python -c "import http.server as h, os; os.chdir('site'); h.SimpleHTTPRequestHandler.extensions_map.update({'.mjs':'text/javascript','.wasm':'application/wasm'}); h.ThreadingHTTPServer(('127.0.0.1',8000), h.SimpleHTTPRequestHandler).serve_forever()"
~~~

Откройте [локальную страницу](http://127.0.0.1:8000/?arg=Мир). Каждый параметр arg передаётся отдельным элементом списка main. Страница показывает stdout, stderr и код выхода. Для размещения копируйте весь каталог и обслуживайте .wasm с MIME application/wasm. Используйте HTTP, так как загрузчик запрашивает файлы через fetch.

Для собственного интерфейса импортируйте модуль из того же каталога. Сервер должен отдавать .mjs с типом text/javascript. В Windows стандартный сервер Python иногда выбирает text/plain, поэтому команда выше задаёт типы явно.

~~~js
import { open } from "./Kern.WasmHost.mjs";
const page = await open({ stdout: console.log, stderr: console.error });
try {
    const code = await page.Run(["Мир"]);
    console.log("Код выхода", code);
} finally {
    await page.close();
}
~~~

Каждый вызов Run создаёт новую VM и вызывает main с массивом строк или без аргументов в зависимости от сигнатуры. Дожидайтесь завершения вызова перед следующим запуском. Обработчики stdout и stderr получают строки. Ошибка выполнения Kern выводится в stderr и возвращает код 1. Ошибки загрузки модуля обрабатывайте через catch.

Для однократного запуска сохранён адаптер run. Он самостоятельно закрывает страницу. Проверяйте и primaryFailure (ошибка хоста), и exitCode (код программы).

~~~js
import { run } from "./Kern.WasmHost.mjs";
const result = await run({
    arguments: ["Мир"],
    stdout: line => console.log(line),
    stderr: line => console.error(line)
});
if (result.primaryFailure) throw new Error(result.primaryFailure.message);
~~~

Проверка в Chrome после публикации примера 42 в site (Python 3.10+):

~~~powershell
python tools/tests/wasm-browser.py site "C:/Program Files/Google/Chrome/Application/chrome.exe"
~~~

Без -o каталог по умолчанию — dist/wasm/<имя>. Выбирайте отдельный каталог для каждого приложения. При повторной публикации файлы сборки в нём заменяются.

## Именованные обработчики

Соберите [пример](../tools/tests/wasm-bridge.kern) командой `kernc wasm tools/tests/wasm-bridge.kern --target browser -o bridge`. В нём main регистрирует echo, который вызывает wrap. Для собственной страницы рядом с модулем используйте следующий код.

~~~js
import { open } from "./Kern.WasmHost.mjs";
const page = await open({ handlers: { wrap: value => ({ value }) } });
try {
    if (await page.Run([]) !== 0) throw new Error("Ошибка main");
    const reply = await page.call("echo", [1, "Привет", null]);
    if ("err" in reply) throw new Error(reply.err);
    console.log(reply.ok.value);
} finally {
    await page.close();
}
~~~

В Kern обе функции возвращают `result<str, str>`. В `js.call(name, json)` передавайте текст JSON, включая кавычки для строк. Обработчик JavaScript получает разобранное значение и синхронно возвращает значение JSON. Для чисел действует точность JavaScript Number. Передавайте большие целые строками. Исключения, неизвестные имена и ошибки преобразования дают Err. Promise не поддерживается.

`js.register(name, handler)` принимает функцию `fun(str) -> result<str, str>`. Успешная регистрация возвращает Ok("null"). Повторная регистрация заменяет функцию. Новый Run сбрасывает обработчики Kern. close освобождает обе стороны. Вызывайте функции последовательно. Для проверки запустите `python tools/tests/wasm-browser.py bridge "C:/Program Files/Google/Chrome/Application/chrome.exe" --bridge`.

## Асинхронный запуск

`async fun main` может ожидать задачи, пока очередь VM пуста. Хост возобновляет VM при завершении внешней операции. Если очередь пуста, задача main не завершена и нет зарегистрированных операций, хост сообщает об ошибке. Завершение main заканчивает запуск. Дождитесь нужных задач до выхода.

~~~kern
use kern.time.*

async fun main() {
	await delay(25)
	println("Готово") // Готово
}
~~~

Для ожидания используйте `await`. Синхронное чтение `task.result` допускается для завершённых задач. Если задача требует внешнего события, синхронное ожидание завершается диагностикой. Указывайте неотрицательное число миллисекунд. В WASI `time.sleep` блокирует поток. В браузере тот же вызов приостанавливает текущую корутину до завершения таймера и оставляет страницу отзывчивой. В синхронных обратных вызовах, например в обработчике `js.register`, нельзя ждать внешних событий.

## Различия целей

| Возможность | CLI | Браузер | WASI Preview 2 |
| --- | --- | --- | --- |
| Таймеры и состояние задач | Да | Да | Да |
| JSONPath, JSON Patch, JSON Schema | Да | Да | Да |
| Именованные обработчики `kern.js` | Нет | Да | Нет |
| HTTP-клиент | .NET | Fetch | Нет |
| `file.*` | Файловая система процесса | Нет | Только открытые хостом каталоги |
| Потоки, CLR, загрузка DLL | Да | Нет | Нет |

### HTTP в браузере

[Пример клиента](../tools/tests/wasm-http.kern) использует `await http.get("/ok")`. Используйте статические методы `http`. Типизированный `http_client` и прокси в браузерный профиль не входят. Также доступны `post`, `put`, `delete`, `post_json`, `request`. Относительные URL разрешаются относительно страницы. Действуют правила браузера, включая CORS и видимость заголовков. Ответ 2xx даёт Ok с полями status, body, headers и методом header. Другие статусы дают Err с кодом и телом, сетевые ошибки дают Err с сообщением. Отменить запрос можно через `task.cancel()`. Новый запуск и закрытие страницы освобождают запросы. Выполняйте Run последовательно.

### Файлы WASI

Передайте каталог через `--dir`. Например, для приложения с `#[needs(fs.read("data"), fs.write("data"))]` и путями вида `data/report.txt` создайте отдельный рабочий каталог и смонтируйте его как /data.

~~~powershell
New-Item -ItemType Directory -Force ./work
wasmtime run --dir "./work::/data" app.wasm
~~~

Область `#[needs]` дополнительно ограничивает операции VM. Она не предоставляет доступ к каталогам, которые хост не открыл компоненту.

### Проверка в Wasmtime

~~~powershell
kernc wasm tools/tests/wasm-files.kern -o files.wasm
kernc wasm tools/tests/wasm-timers.kern -o timers.wasm
python tools/tests/wasm-wasi.py wasmtime timers.wasm files.wasm
~~~

Проверка создаёт временный каталог, сверяет содержимое файлов, затем повторяет запуск без доступа к каталогу.

### Проверка в Chrome

~~~powershell
$chrome = "C:/Program Files/Google/Chrome/Application/chrome.exe"
kernc wasm tools/tests/wasm-timers.kern --target browser -o timers
python tools/tests/wasm-browser.py timers $chrome --timers
kernc wasm tools/tests/wasm-http.kern --target browser -o http-site
python tools/tests/wasm-browser.py http-site $chrome --http
kernc wasm tools/tests/wasm-json.kern -o json.wasm
kernc wasm tools/tests/wasm-json.kern --target browser -o json-site
python tools/tests/wasm-browser.py json-site $chrome --json kernc wasmtime json.wasm
~~~

## Профиль выполнения

- Для обеих целей действует #[if(target = "wasm")]. В обычных сборках действует #[if(target = "cli")]. Условия os и arch по-прежнему описывают машину сборки.
- Поддержаны файлы, папки по соглашению и проекты build.kern с одной app-целью. Доступны -O0..-O2, -p и --deny-warnings.
- Доступны функции Kern и статически связанные операции ядра, коллекций, math, num, text, time, random, uuid, а также базовые утверждения `kern.test`, `kern.ansi`, `kern.regex`, `kern.xml` и `kern.color`. Общий набор задают таблицы `CoreNativeTable` и `StdNativeTable` в `src/Kern.Runtime/Core` с ограничениями `NativeLinkPolicy`. Проверяются ссылки из скомпилированных функций, включая невызываемые. Сам импорт не означает использование операции.
- JSON, INI, TOML и YAML поддерживают разбор и сериализацию в памяти. JSON поддерживает `parse`, `from_str<T>`, `to_str` и `to_str_pretty`. Для `json.query`, `json.patch` и `json.validate_schema` компилятор автоматически подключает таблицу JsonToolsTable и пакеты JSON при публикации.
- Для неподдерживаемой нативной операции компилятор выдаёт ошибку до запуска dotnet publish. Браузерные привязки добавляют JsApi и BrowserHttp, а для WASI используется WasiFileTable.
- Используется несжатый KBC внутри хоста. Обычная запись .kbc сохраняет Brotli. Кеш публикаций находится в Kern/wasm в каталоге LocalApplicationData текущего пользователя. Ключ учитывает версию сборки CLI с исходниками хоста, цель и SHA-256 байткода. Удаление кеша приводит к повторной публикации.
