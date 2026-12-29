# Kern LSP

`src/Kern.Lsp` is a language server for Kern over JSON-RPC 2.0 on stdio (LSP base
protocol, `Content-Length` framing). It is an implemented tool (part of the stage-2
scope): the compiler and runtime are unchanged.

## Build and run

    dotnet build src/Kern.Lsp/Kern.Lsp.csproj
    src/Kern.Lsp/bin/Debug/net11.0/kern-lsp.exe

Или через основной CLI (рекомендуется):

    dotnet build src/Kern.Cli/Kern.Cli.csproj -c Release
    src/Kern.Cli/bin/Release/net11.0/kernc.exe lsp

`kernc lsp` и `kern-lsp` — один и тот же сервер: JSON-RPC 2.0 на stdin/stdout с
`Content-Length`. Сервер не печатает ничего, кроме протокола, поэтому его можно запускать
из любого редактора. Служебные флаги `vscode-languageclient` (`--stdio`,
`--clientProcessId=…`) игнорируются.

## VS Code

В VS Code нет встроенной поддержки LSP «из коробки» — нужен клиент. В репозитории есть
готовое минимальное расширение `editors/vscode`:

```powershell
cd editors/vscode
npm install
# откройте editors/vscode в VS Code и нажмите F5 (Run Extension)
```

По умолчанию расширение само ищет собранный `kernc` в `src/Kern.Cli/bin/Release|Debug/net11.0`,
затем пробует `kernc` из `PATH`. Если его нет — ошибка `spawn kernc ENOENT`: соберите
`dotnet build src/Kern.Cli/Kern.Cli.csproj -c Release` или укажите полный путь в
`kern.lsp.command` (см. пример ниже).

```json
{
	"kern.lsp.command": "C:/Users/ILNAR/Desktop/KernDS/src/Kern.Cli/bin/Release/net11.0/kernc.exe",
	"kern.lsp.args": ["lsp"]
}
```

Расширение поддерживает пакет VSIX со встроенным `kernc`. Команды сборки и установки
описаны в [руководстве расширения](../editors/vscode/README.md).

## Why LSP

LSP даёт редактору то, чего не даёт обычный текстовый файл: ошибки компилятора прямо при
наборе, подсказки, переход к объявлению, список символов и форматирование. Сервер использует
тот же `ProjectCompiler`, что и `kernc check`, поэтому диагностика совпадает со сборкой.

## Capabilities

| Method | Behaviour |
|---|---|
| `initialize` | `textDocumentSync` = full, completion, signature help, hover, definition, formatting, code actions, document symbols, references, rename and semantic tokens |
| `textDocument/didOpen`, `didChange`, `didClose` | keeps open documents in memory and publishes diagnostics |
| `textDocument/publishDiagnostics` | `ProjectCompiler` over open documents **plus unopened `.kern` files of the project** (so `use` between files resolves); codes/messages/severity are compiler diagnostics. Related locations point to the earlier key or calculation for KRN2605 and KRN2611 |
| `textDocument/completion` | keywords, functions/types/globals with signatures, members after `.` from the receiver type, including member chains, module names after `use`, symbols inside `use mod[…]`. В незавершённом вызове, цепочке или выражении после `.` дополнение чинит текст зондом (добавляет `nil`/закрывающие скобки) и показывает члены типа получателя |
| `textDocument/signatureHelp` | typed parameter names, overloads and the active parameter. VS Code opens it on `(` or with Ctrl+Shift+Space inside the call. Для незавершённых выражений (хвостовой оператор, двоеточие именованного аргумента, вложенный вызов, список, строка, `.` у аргумента, пропущенная `}`) подсказка чинит выражение и сохраняет активный параметр |
| `textDocument/inlayHint` | names of positional parameters rendered before argument values. Keeps hints on unchanged calls while the project has errors |
| `textDocument/hover` | markdown with callable parameter names, types and declared defaults, or the resolved type of a variable; при ошибках разбора в другом месте файла тип и имя локальной/параметра/поля берутся синтаксическим запасным поиском |
| `textDocument/definition` | declaration of `fun`/`type`/`unit`, functions from imported files and members after `obj.` (cross-file, semantic index); при ошибках разбора ищет объявления локальных переменных, параметров и полей по токенам текущего файла |
| `textDocument/references` | locations of references to the bound source symbol, optionally including its declaration |
| `textDocument/prepareRename`, `textDocument/rename` | rename bound source symbols after validating the edited project |
| `textDocument/documentSymbol` | top-level functions, types, units and globals with ranges |
| `textDocument/semanticTokens/full` | UTF-16 delta-encoded tokens for keywords, types, calls, properties, variables, literals and operators, including expressions embedded in interpolated strings |
| `workspace/didChangeWatchedFiles` | refreshes project diagnostics and the index when a project file changes on disk |
| `textDocument/formatting` | full-document edit from `SourceFormatter` (tabs/CRLF/trailing spaces) |
| `textDocument/codeAction` | Insert missing `match` branches (KRN2110), replace a deprecated callee when resolution is unambiguous (KRN2306), add an interpolation prefix (KRN2603), reorder arguments (KRN2607), remove a dead assignment while preserving a call (KRN2609), or replace the length of a literal collection with its count (KRN2623). |
| `shutdown` / `exit` | standard lifecycle |

## Syntax highlighting

Сервер отдаёт семантические токены. Синтаксическую подсветку также предоставляет TextMate-грамматика расширения
`editors/vscode/syntaxes/kern.tmLanguage.json` (ключевые слова, типы, строки с префиксами
`r/f/x/v` в любом порядке, `${…}`, `#[…]`, числа, операторы). После изменения грамматики
перезапустите окно расширения.

## Project analysis

- Проект загружается из `src/**/*.kern` (иначе `*.kern` в корне) плюс открытые документы;
  внешние `Kern.Lib.*.dll` ищутся в `libs/**` и `libs/_out/**`. Если DLL не загрузилась,
  LSP продолжает работать с ядром. Анализ также подключает встроенные исходники std
  и члены CLR из `use dotnet` по правилам CLI.
- Completion после точки использует тип связанного выражения, включая цепочки вызовов и свойств. Для примитивов (`i32.`, `bool.`, `f64.`) показываются
  универсальные `to_str`/`to_debug`, для `str`/`char`/коллекций — их нативные члены.
- Signature help показывает выбранную компилятором перегрузку и активный аргумент.
  Пока вызов набирается, редактор получает доступные сигнатуры по имени функции.
- `build.kern` анализируется с встроенным `build_prelude` (заглушка `__build_env`),
  поэтому `workspace`, `target`, `profile` и их члены видны в редакторе.
- Hover/definition: для известных функций/типов используется семантический индекс (включая
  импортированные файлы и члены после `.`); если имя не найдено в индексе или файл не
  разбирается из-за незавершённого выражения, definition и hover ищут объявление в
  текущем файле по токенам: локальные `var name = expr`, типизированные `Type name`,
  параметры `fun`/`type`/`unit`/`ctor` (включая `$name` и значения по умолчанию) и поля.
  Для `var name = expr` тип выводится из простого инициализатора (число, строка, `bool`,
  имя типа или значение); иначе показывается `var name`/`Type name`. Семантический
  индекс имеет приоритет, если документ компилируется.
- Незавершённые выражения чинятся `SignatureHints.Repair`/`RepairCompletion`: в конец
  вставляются недостающие `nil`, `)`/`]`/`}` и закрывающая кавычка строки, при этом
  сохраняются уже набранные аргументы, запятые, именованные аргументы и вложенность.
  Если курсор на строке продолжения (после оператора в конце строки), продолжение не
  подставляется. Для дополнения после `.` временный зонд вставляет `__lsp_member` и
  пробуется только если обычный анализ не дал индекса; зонд не публикует и не меняет
  диагностику документа.
- Поиск ссылок и переименование работают с привязками исходного проекта. Для переименования
  требуется доступное объявление, а после применения правок проект должен компилироваться.
- Сервер ведёт отдельный индекс для каждой папки рабочей области. При вложенных папках
  открытый файл относится к ближайшей из них. Список папок можно менять во время сессии.
- Внутри папки рабочей области сервер проверяет каждый вложенный проект отдельно.
  По умолчанию он читает литеральные цели и зависимости из `build.kern`, в том числе
  `src`, `deps`, `lib`, `lib_path` и `kbc` (для уже собранных библиотек).
- Запуск `kernc lsp --execute-project-code` включает выполнение `build.kern` и макросов.
  В VS Code для доверенного проекта включите `kern.lsp.executeProjectCode` и выполните
  **Kern: Restart Language Server**.
  Для файла в нескольких целях сервер выбирает первую подходящую app-цель, затем lib-цель.
  При анализе используются зависимости цели, её библиотеки и текущие тексты открытых файлов.
- После раскрытия макросов позиции диагностики и ссылок привязаны к исходному тексту.
  Поиск ссылок и переименование также работают с однозначно сопоставимыми аргументами
  макросов. Если `twice!(value)` подставляет `value` дважды, редактор получает одну
  правку аргумента. Ссылки, сгенерированные из имени исходного объявления, обновятся
  при повторном раскрытии. Сервер возвращает правки только после того, как повторное
  раскрытие и привязка подтвердят ссылки на тот же символ. Захардкоженные имена в
  шаблонах макросов и неоднозначные исходные позиции могут заблокировать переименование.
- Форматирование использует структурные отступы `kernc fmt` и сохраняет исходные вызовы макросов.

## Tests

`src/Kern.Tests/Features/LspTests.cs` drives `LspServer.Handle` directly: capabilities,
diagnostics publication, symbols, definition, completion, hover and formatting.
`LspTests.Incomplete.cs` holds regression cases for unfinished expressions, signature
repair, syntactic navigation/hover fallback, inlay hints after an edit and diagnostic
isolation. `LspSymbolTests.cs` covers workspace symbols; `LspScratchTests` не входит в
репозиторий (временные зонды удаляются до коммита).
