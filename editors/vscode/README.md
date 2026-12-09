# Kern для VS Code

Расширение запускает `kernc lsp`. Оно поддерживает диагностику, автодополнение цепочек,
подсказки сигнатур и имён аргументов, переход к объявлению, поиск ссылок, переименование, семантическую
подсветку, форматирование и быстрое добавление пропущенных ветвей `match`.

Подсказка сигнатуры открывается при вводе `(`. Внутри вызова её можно снова вызвать
сочетанием **Ctrl+Shift+Space**. В подсказке видны имена и типы параметров, а текущий
параметр выделяется при вводе.

Для запуска откройте `.kern` и нажмите **F5**. Вывод программы появится в
**Debug Console**. В настройках запуска VS Code тип **Kern** позволяет явно указать
файл, папку проекта и аргументы.

Чтобы подключиться до первой инструкции, запусти `kernc run --debug-wait main.kern`.
Открой палитру команд (**Ctrl+Shift+P**), запусти **Kern: Attach to PID** и введи
напечатанный PID. Для постоянной конфигурации выбери **Kern: Attach to PID** через
**Add Configuration...**. В `launch.json` PID можно задать числом в `processId` с
`"type": "kern"` и `"request": "attach"`. Вывод остаётся в терминале запуска.
После подключения нажми **Continue** (F5). Для запуска без отдельного PID можно
открыть файл и сразу нажать **F5** с конфигурацией **Kern: Run**.

## 1. Соберите kernc

Из корня репозитория:

```powershell
dotnet build src/Kern.Cli/Kern.Cli.csproj -c Release
```

`kernc` появится в `src/Kern.Cli/bin/Release/net11.0/` (`kernc.exe` на Windows).

## 2. Поставьте зависимости расширения

```powershell
cd editors/vscode
npm ci
```

## 3. Запустите расширение в режиме разработки

1. Откройте папку `editors/vscode` в VS Code.
2. Нажмите **F5** («Run Extension»). Откроется новое окно VS Code.
3. В новом окне откройте папку с `.kern`-файлами.

По умолчанию расширение само находит собранный `kernc` (Release/Debug в
`src/Kern.Cli/bin/net11.0`), а если не находит — пробует `kernc` из `PATH`. Если `kernc`
лежит в другом месте, задайте в настройках нового окна:

```json
{
	"kern.lsp.command": "C:/dev/Kern/src/Kern.Cli/bin/Release/net11.0/kernc.exe"
}
```

На Linux/macOS путь заканчивается на `.../net11.0/kernc`.

### Ошибка `spawn kernc ENOENT`

Значит `kernc` не найден ни автоматически, ни в `PATH`:

1. Соберите его: `dotnet build src/Kern.Cli/Kern.Cli.csproj -c Release` и перезапустите
   расширение (F5).
2. Либо пропишите абсолютный путь в `kern.lsp.command` (пример выше).
3. Проверьте, что `kern.lsp.args` равен `["lsp"]`.

## 4. Установка VSIX со встроенным сервером

Для Windows x64 выполните из корня репозитория. Пакету требуется установленная среда .NET 11.

```powershell
dotnet publish src/Kern.Cli/Kern.Cli.csproj -c Release -r win-x64 --self-contained false -o editors/vscode/server
cd editors/vscode
npm ci
npx --yes @vscode/vsce package --target win32-x64 --out kern-language-win32-x64.vsix
code --install-extension kern-language-win32-x64.vsix
```

Либо используйте любой универсальный LSP-клиент и укажите ему команду `kernc lsp`
(stdio, JSON-RPC). Расширению нужен только запущенный `kernc`; отдельный `kern-lsp`
собирать не обязательно.

## Цели сборки и макросы

В доверенной рабочей области включите `kern.lsp.executeProjectCode` и выполните
**Kern: Restart Language Server**. Это разрешит анализатору выполнять `build.kern`
и раскрывать макросы. При переименовании анализатор проверяет ссылки после повторного
раскрытия макросов.

## Лицензия

MIT, см. `LICENSE` в этой папке и в корне репозитория.
