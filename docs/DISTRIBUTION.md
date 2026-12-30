# Distributing Kern to another machine

Kern has two parts at run time:

1. `kernc` — the compiler/VM (a single self-contained executable);
2. native libraries in `libs/` — `Kern.Lib.Db`, `Kern.Lib.Di`, `Kern.Lib.Backend`,
   `Kern.Lib.Ffi`, `Kern.Lib.Transpile`, `Kern.Lib.Tui`, `Kern.Lib.Visual` (each folder is self-contained, including
   third-party packages and `runtimes/<rid>/native`).

`kernc` finds libraries in this order (see `LibraryResolver`): `KERN_LIBS`,
`libs` next to `kernc`, `~/.kern/libs`, `libs` in the project, explicit `lib_path`.
For a friend, the simplest layout is therefore:

    kern-win-x64/
      kernc.exe
      README.txt
      libs/
        Kern.Lib.Db/
        Kern.Lib.Di/
        Kern.Lib.Backend/
        ...
      examples/
        01_basics/
        13_db_web/
        27_backend/
        ...

`kernc run examples/01_basics` works immediately; `kernc run examples/27_backend`
uses `libs/Kern.Lib.Backend` and `libs/Kern.Lib.Di` automatically.

## One-command packaging

From the repository root (Windows PowerShell):

    pwsh tools/package-release.ps1 -Rid win-x64

It builds `libs/Kern.Libs.slnx` in Release, publishes `kernc` as a trimmed
single-file executable, copies `libs/_out/*` into `libs/`, copies examples,
writes `README.txt` and produces `dist/kern-win-x64.zip`.

Useful options:

    -Rid linux-x64        # or osx-arm64, win-x86, ...
    -NoTrim               # PublishTrimmed=false (safest for unusual reflection)
    -NoZip                # leave an unpacked folder only

The recipient needs no .NET SDK/runtime: the executable is self-contained.
For Linux/macOS the `kernc` binary is not executable after unzip on some
systems; run `chmod +x kernc` once.

Release archives are built with `DebugType=None`/`DebugSymbols=false`, and
`tools/package-release.ps1` removes any `*.pdb` left by the SDK or libraries,
so the `.zip` contains no debug symbols.

## Trimming notes

Native modules/types are discovered by reflection over attributes
(`[KernModule]`, `[KernType]`, `[KernMember]`), and the optimizer is looked up by
type name. `Kern.Cli.csproj` therefore roots `Kern.Core`, `Kern.Bytecode`,
`Kern.Vm`, `Kern.Binding`, `Kern.Runtime`, `Kern.Compiler`, `Kern.Lsp` and `kernc` for the
trimmer, and `Properties/ILLink.Descriptors.xml` preserves the debugger
attributes used by runtime-loaded `Kern.Lib.*` assemblies. Without this,
trimmed builds compile programs with functions that have no bytecode
(`KRN2201`) or crash while reading custom attributes of a library.

For a general-purpose CLI, pass `-NoTrim` as the release workflow does.
The compiler discovers CLR imports from user programs after publication.
Rooting the Kern assemblies alone cannot preserve those framework members.
For example, full trimming can remove the constructor of `PersianCalendar`.
The untrimmed executable is larger. To check a package on Windows, run
`dist/kern-win-x64/kernc.exe run tools/tests/release-interop.kern` and expect
`true` and `12` on separate lines.

## What to send

Send the whole `dist/kern-win-x64.zip` (or the folder). Do not send only
`kernc.exe`: programs that use `kern.db`/`kern.backend` need `libs/`, and
examples need `examples/` if you want them to be runnable out of the box.

## Pinned launcher `kernw`

`kernw` (POSIX shell) and `kernw.cmd` (Windows) run the `kernc` version pinned in the
`kern-version` file next to them:

    ./kernw run examples/01_basics
    kernw.cmd run examples\01_basics

The wrapper downloads the matching `kern-<rid>.zip` from GitHub Releases
(`SaihonFox/Kern`, tag `v<version>`) into `<KERN_HOME>/dist/<version>/kern-<rid>/` and
passes all arguments through. `KERN_HOME` defaults to `~/.kern`. HTTPS is required.

`kern-version` may contain optional per-platform checksums; when present, the downloaded
archive is verified before extraction:

    0.1.0
    tag=v0.1.0-build.54
    sha256-win-x64=...
    sha256-linux-x64=...
    sha256-osx-x64=...
    sha256-osx-arm64=...

The optional `tag=` line pins an exact release tag instead of the default `v<version>`; that is
how a prerelease build such as `v0.1.0-build.54` is selected without changing the base version.
The download URL and the cache directory both use the pinned tag, so two pins never share a cache
entry. Lines starting with `#` are comments.

`KERNW_BASE_URL` overrides the release base URL (mirrors/tests); plain HTTP is allowed only
with `KERNW_ALLOW_HTTP=1`.

## GitHub Releases

`.github/workflows/release.yml` builds `kernc` (self-contained, untrimmed single-file) for
`win-x64`, `linux-x64`, `osx-x64` and `osx-arm64`. Each job runs
`tools/package-release.ps1 -NoTrim`, uploads `kern-<rid>.zip` (kernc + `libs/` + `examples/`) and
the release job attaches all archives plus `SHA256SUMS.txt` to the GitHub release.

Packaging runs alongside verification. Publication requires all four packages
and successful style, build and test steps. The Windows and Linux jobs run the
packaged CLI. Ubuntu runners cross-publish both macOS targets and check their
Mach-O headers and CPU types. This does not test execution on macOS.
The release job uploads archives concurrently, retries each failed upload
independently and publishes checksums after all archives are available.

Triggers:

| Событие | Тег релиза | Тип |
| --- | --- | --- |
| push в `master` | `v<версия>-build.<номер запуска>` | prerelease (не становится latest) |
| push тега `v*` | этот тег | обычный релиз (становится latest) |
| manual dispatch | `v<версия>-build.<номер>` или указанная версия | prerelease |

Версия берётся из первой строки `kern-version`; чтобы выпустить новую версию,
поднимите её там (например `0.2.0`) и создайте тег `v0.2.0`. Обычный push версию
не меняет: сборки получают суффикс `-build.<run>`, поэтому теги уникальны и не
перезаписывают друг друга. Строка `tag=` на версию релиза не влияет: она нужна
только `kernw`, чтобы закрепить точную опубликованную сборку. Перед упаковкой workflow
запускает `tools/check-style.mjs`, `dotnet build` и `dotnet test` на Ubuntu, поэтому
сломанный коммит релиз не публикует.

Архивы автоматических сборок доступны по адресу
`https://github.com/SaihonFox/Kern/releases/download/v<версия>-build.<run>/kern-<rid>.zip`;
`kernw` по-прежнему скачивает закреплённый тег из `kern-version`.
