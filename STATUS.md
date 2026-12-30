# STATUS

## Now

[Automatic Tiny VM selection](docs/api/native-aot.md#tiny-vm). All executable builds try Tiny on Windows x64 with MSVC, including precompiled bytecode and built-in tasks. The development CLI falls back to standalone NativeAOT or single-file on Windows. Use `--tiny` to forbid fallback and `--full` for debugging. Plain `build` still emits KBC.

Tiny has handlers for all 146 current opcodes and 142 native signatures. Coverage includes lazy sequences, numeric conversions, array reductions, virtual calls, inherited generic arguments, derived methods, memoization, references and selected reflection, time and threading APIs. Windows x64 examples 18, 30 and 38 produced 258,560, 347,136 and 445,440 bytes with only KERNEL32.dll imported. Their output matched `kernc run`. Example 54 ran through the standalone NativeAOT fallback with typed collection marshalling fixed. CLR interop, external libraries and many standard library calls still need the full host. See [open size trade-off](DECISIONS_NEEDED.md) and [limitations](docs/api/native-aot.md).

Build and style clean. 1816/1816 tests passed with Redis, KERN_TEST_TINY=1 and KERN_TEST_NATIVE_AOT=1. Further work includes native library coverage and parity checks for scheduling, reflection, formatting and cyclic references. Linux and macOS packaging remain unverified.

CLI bytecode and packaging. `run` and `exe` accept application bytecode, `expand` prints macro output or disassembly, and `exe` embeds bytecode in one host with optional external libraries. Windows x64 development and self-contained hosts verified, including `kern.di`. Updated general and per-command help with bytecode and macro examples. Build clean, 1773/1773 tests with Redis, docs site built. Linux and macOS packaging remain unverified.

[Observable properties](examples/60_observable/src/main.kern). Added counter, order tracking and reactive cart total examples using the existing attribute. Output matches the golden file at -O0, -O1 and -O2. Windows build clean, 1765 tests passed with Redis (zero skips).

[Issue #2](docs/api/issue3-libraries.md). Added optional [Tui](docs/api/tui-widgets.md) and [Visual](docs/api/visual-graph.md) assemblies, typed CLI commands, locale profiles and disposable reactive streams. Windows build clean, style passed, 1763 tests passed with Redis (zero skips). Ran each guide with only its required libraries. Terminal mouse reports tested synthetically. Native terminal input and full locale data remain outside this verification.

[Optimization follow-up and benchmarks](docs/BENCHMARKS.md). Extended -O2 for stepped ranges, indexed reductions, ordered float reductions with SIMD squares, primitive generic and constant specialization, nonescaping tuples and mutual tail calls. Windows build clean, 1746 tests passed with Redis (zero skips). Ten Release workloads verified across three levels in three processes. Median speedup vs -O1 ranged from 1.00x for the control to 76.79x for repeated integer sum of squares. See [limits](docs/ISSUE_3.md) before extrapolating.

[Issue #3](docs/ISSUE_3.md) implemented for the documented cases. Added optimized scalar and loop paths, VM dispatch caching, lint and LSP checks, six standard modules alongside existing CLI support and [Kern.Embedding](docs/api/embedding.md). Windows build clean, style passed, 1723 tests passed with Redis 8.12.2, none skipped. The loop sample printed 595 at all three optimization levels. The six-module sample produced identical output at -O0 and -O2. Use an updated VM for ArraySumI32 and process isolation for hard limits on untrusted scripts.

[Docs site](docs-site/README.md) synchronized. The production build renders 102 documentation pages, checks internal links and indexes API signatures. Includes 65 example projects. Guides annotate printed values inline. Project listings append commented output from golden files or documented sample runs. Windows build clean, 1702 tests passed with Redis, no skips. Public deployment remains separate.

Redis backend complete for the four items in [REMAINING](docs/REMAINING.md). Shared sessions with destroy, SSE replay across instances and pooled connections are available in [example 59](examples/59_kestrel_redis/README.md). Live SSE delivery stays local. Windows build clean, 1702 tests passed with no skips using [the Redis harness](tools/test-redis.ps1) and Redis 8.12.2, including ACL, AUTH, SELECT, TLS, expiry and recovery. Two separate example processes verified 200/429, session sharing, logout and replay.

[WASM](docs/WASM.md) now supports async main, external completions, timers, task state and cancellation, and JSONPath, JSON Patch and JSON Schema. Browser HTTP uses Fetch. WASI file operations respect preopens and Kern scopes. Chrome and Wasmtime 52 verified timers and eight JSON outputs against the CLI. Chrome also passed HTTP failure and cancellation cases and the named JS bridge. Wasmtime verified file access with and without a preopen. Windows build clean, 1695 tests passed.

Example 48 prints the remaining dictionary and reads its mode.

[Examples 53–59](examples/README.md#примеры-обновлённых-библиотек) cover SVD, regex, PEG, mock predicates, FFI, DI and Kestrel with Redis. Clean win-x64 build, style checks and 1689 tests passed, including six new output comparisons and seven compilation checks. Two Kestrel processes shared a key against a RESP stub (200, 429, 503).

NativeAOT now supports [nested specializations, ref/out, returned delegates and Skia](docs/api/native-aot.md). [Example 52](examples/52_native/src/main.kern) covers CLR interop. On win-x64 the build was clean and 1676 tests passed. All 19 focused tests passed with `KERN_TEST_NATIVE_AOT=1`, including actual publication and execution of the interop, PNG, standard library and recursive single-file fallback programs. Linux and macOS native execution remain unverified.

[Example 51](examples/51_attributes/src/main.kern) covers object updates, named and caller arguments, conditional calls, contracts, dimensions, observable and memoized properties, typed scan patterns, strings, formatting and JSON field attributes. See the [language rules](docs/spec/kern.en.md#копирование-атрибуты-и-разбор-строк). Derived JSON readers and builders restore defaults that depend on earlier constructor parameters.

GitHub release packages use `-NoTrim` to retain CLR types imported by user programs. Full trimming removed `PersianCalendar` in the win-x64 reproduction. The Windows and Linux jobs now run [the interop check](tools/tests/release-interop.kern). Verified the local win-x64 archive, backend example check and example 50. See [packaging details](docs/DISTRIBUTION.md#trimming-notes).

Regex patterns in `match` and `is` validate constant templates and optionally bind a `regex_match`. [Syntax and example](docs/spec/kern.en.md#регулярные-выражения-в-паттернах).

`kernc lint` and LSP share KRN2601–KRN2622. Direct-call analysis tracks mutations, streams and joins. Branch analysis checks dead stores and nullable values. LSP adds related locations, dead-store fixes and verified replacements for `#[deprecated(error = true, replace = save)]`. Packaged VS Code 0.2.11 for Windows x64. Verified six documentation examples with the extracted server. The documentation site builds and covers regex patterns, collection expressions, lint and editor fixes.

[Example 50](examples/50_expressions/src/main.kern) covers conditional elements, tuple and lambda inference, optional exits, type alternatives, computed defaults and percentages. Reusable ranges, open match patterns and reverse slices are available in [example 49](examples/49_ranges/src/main.kern). Dictionary shorthand, spreads, match patterns and braceless loop filters are available in [example 48](examples/48_dictionary/src/main.kern). Loop patterns, filters and dictionary comprehensions are available in [example 47](examples/47_generators/src/main.kern). Safe casts, safe indexing and conditional assignment are available in [example 46](examples/46_safe_operators/src/main.kern). The VM enforces [package permissions](docs/CAPABILITIES.md) across calls, closures and async continuations, including imported bytecode. See [coverage and limitations](docs/spec/kern.en.md#расширенная-диагностика-kernc-lint) for the scope of data-flow and concurrency checks.

The solution and XML reference builds are warning-free. Removed 13 unused internal and private methods, including the obsolete single-file compilation path.

Validation uses open and bounded intervals in `range` and `length`. Removed redundant list, stream and macro aliases. See [migration notes](CHANGELOG_LANG.md).

Numeric list extensions resolve by exact receiver, numeric family and generic fallback. Widened receivers retain checked writes in the VM.

Receiver indexing now supports `$[0]`, `$[i]`, slices and assignment while preserving explicit parent selection.

The [derive attribute](src/Kern.Std/derive/derive.kern) is imported from `kern.derive`. The [17 protocol macros](src/Kern.Std/derive/protocols) are imported independently from `kern.derive.protocols`. CLI and LSP share expansion.

See [remaining language extensions](docs/REMAINING.md#расширения-языка). [Percentage operators](DECISIONS_NEEDED.md#процентные-операторы) include all four arithmetic operations and their compound assignments. Integer results truncate toward zero and floating-point results retain their fractional part within type precision.

The [follow-up checklist](docs/REMAINING.md#план-доработок) tracks library examples, documentation, Redis integration, compiler and VM work, NativeAOT, WASM and tooling. UI remains deferred pending owner approval.

### Async and generator optimization (2026-12-25)

- `PeepholeOptimizer.RemoveUnreachable` no longer treats `yield` as a terminator; previously `-O2` deleted the loop back-edge and all code after the first `yield` in a generator. Constant folding, peephole, inlining of `#[inline]` helpers into async/generator bodies, and dead-function elimination now cover async functions and generators; async/generator callees themselves still stay calls.
- Regression coverage: `OptimizerAsyncGeneratorTests` verifies identical results for `-O0`/`-O1`/`-O2` on generator side effects/multiple yields/loops, `await` ordering, panics after `yield`/`await`, plus deterministic bytecode-size and inlining/dead-code effects. Measurement (30×50×100 generator elements): 382 → 299 → 257 ms (`-O0` → `-O1` → `-O2`, −33 %); async with already-completed `await`: 473 → 428 → 392 ms (−17 %).
- Build 0 errors / 0 warnings, full suite **1340/1340** passed, style clean. Docs updated: `REMAINING.md` §2, `KNOWN_ISSUES.md`, `ARCHITECTURE.md` §9, `CHANGELOG_LANG.md`.

### `use dotnet` complex signatures (2026-12-25)

- Static fields and enum constants (`String.Empty`, `Math.PI`, `FileMode.Create`, `RegexOptions.IgnoreCase`) are imported as targetless getter descriptors; static property getters (`DateTime.Now`, `CultureInfo.InvariantCulture`) resolve through the static getter fallback. Types without members (interfaces, enums, delegates, open generic definitions) are still registered.
- Imported CLR base classes and interfaces become Kern parents, enabling implicit upcasts (`List<T>` → `IEnumerable<T>`, `CultureInfo` → `IFormatProvider`). Any delegate type maps through `Invoke`; `Task<T>`/`ValueTask<T>` and CLR arrays marshal as `task<T>` and `array<T>` (including reflection and `.kbc` fallback paths).
- Regression coverage: `DotnetInteropSignaturesTests` (static fields/enums, static properties, interface parents, tasks/ValueTask, custom delegate, arrays, saved `.kbc` reflection keys). Build 0 errors / 0 warnings, full suite 1336/1336 passed, style clean. Docs updated: `REMAINING.md` §2, `KNOWN_ISSUES.md`, spec, `CHANGELOG_LANG.md`.

### Native module function collisions and resolution (2026-12-24)

- Qualified native module calls resolve by short or full module name (`json.parse`, `kern.json.parse`); an unknown member reports `KRN2103`, and ambiguous overloads report `KRN1402` with module-qualified signatures (`kern.json.parse(str)`, `kern.yaml.parse(str)`).
- Explicit `use kern.<module>[name]`/`.*` narrows the provider; own module functions and static methods of the current type take priority, `to_str` falls back to `kern.core`, and local variables, implicit member fields, globals and non-native types shadow modules. Native type short names (`regex`, `config`, `postgres`) do not hide their modules and fall through to static type members when the module lacks the member.
- Regression coverage: `NativeModuleCollisionTests` (qualified calls, explicit/wildcard imports, ambiguity, unique applicable providers, shadowing, source-module alias, `.kbc` round-trip with native resolver). Build 0 errors / 0 warnings, style clean; the 95 targeted tests passed. Full suite: 1286/1288; the two failures (`FormatDeriveTests.Typed_dictionary_preserves_values_and_pretty_json_decodes_generic_units`, `StaticNativeTableTests.Generated_tables_match_the_runtime_catalog`) belong to uncommitted derive work in the working tree and are outside this change.

### Debugger attach to self-built EXEs, console assignments and LSP unfinished expressions (2026-12-22)

- Self-built Kern EXEs (`kernc exe`/`build`/native file) understand leading `--debug`, `--debug-wait`, `--debug-port <1..65535>` and `--`; debug info stores the module→full-path source map in `.kbc` (`kern.debug.source`), so `kernc debug --attach <pid>` and VS Code **Kern: Attach to PID** work for them too. Invalid ports exit 2 with a Russian error.
- Debug console assignments: `set <name|slot> = <expr>` or `<name|slot> = <expr>`; DAP `setVariable` and `evaluate` assignments, `evaluateName` on locals. Live locals/params (including captured `KCell`) are writable, `#…`/unnamed temporary slots are rejected, numeric RHS is adapted to the slot kind, `nil` accepted, uninitialized `none` rejected. Tests: `DebuggerAssignmentTests`, `DapDebuggerTests.Assignments`, `AttachExeDebuggerTests`, `DapDebuggerTests.ExeAttach`.
- LSP: `SignatureHints.Repair`/`RepairCompletion` fix unfinished expressions for completion after `.`, signature help and inlay hints (trailing operators, named args, nested calls, lists, unterminated strings, missing `}`); `SyntacticSymbols` gives hover/definition fallback for locals, parameters and fields when the project has parse errors. Regression tests in `LspTests.Incomplete.cs`. Docs updated: `DEBUGGER.md`, `LSP.md`, `REMAINING.md` §5, `KNOWN_ISSUES.md`.
- Build 0 errors / 0 warnings, full test suite passed (see `logs/test.log`), style clean.

### Shared Redis limits with AUTH and TLS (2026-12-21)

- `middleware.rate_limit_redis(url, prefix, max, seconds)` accepts `redis://[user:password@]host[:port][/db]` and `rediss://...` (certificate-validated TLS), supports password/ACL `AUTH` and database selection; invalid URLs panic, while Redis/AUTH/TLS failures return 503. The existing host/port overload remains plaintext without AUTH.
- Added URL overload coverage (AUTH/SELECT/EVAL command flow, failed AUTH, TLS handshake failure, validation), regenerated the backend API reference and synced the spec, `LIBRARIES`, `KNOWN_ISSUES`, `REMAINING`, `STDLIB_STATUS` and `CHANGELOG_LANG`.
- Build 0 errors / 0 warnings, **1234/1234** tests passed, style clean.

### Library extensions, PEG and optional Kestrel (2026-12-21)

- `kern.parse` gained `parse.peg(grammar) -> result<parser<str>, str>`: PEG grammars with the first rule as entry point, ordered choice `/`, classes, groups, `?`/`*`/`+`, `&`/`!` predicates and loop/cache/step limits, wired into the WASM profile sources and static table generation.
- `num.least_squares_svd(matrix, vector)` returns the minimum-norm least-squares solution for rectangular matrices of any rank via SVD; `least_squares` stays rank-strict. `regex_match.group_names`, named-group replacement `${word}` and pattern backreferences `\k<word>` are covered by tests.
- `mock.returns_when`, `mock.calls_where` and `mock.verify_where` add predicate rules over the argument list; exact and predicate rules win last-first, then the last general rule. FFI return types `T[N]` copy N elements into a `list<T>` (`NULL` gives `nil`) and callback signatures accept up to 16 parameters.
- DI expression-bodied factories in `container.singleton/transient/scoped<T>` take the result type from explicit `<T>` (block bodies still need `-> T`). Backend adds `a.use_kestrel()` (optional ASP.NET Core Kestrel behind the shared `HttpExchange` abstraction) and `middleware.rate_limit_redis(...)` (atomic window in Redis, 503 when Redis is unavailable).
- Regenerated `docs/api` (42 modules, 142 types, 1697 signatures) and synced `KNOWN_ISSUES`, `REMAINING`, `STDLIB_STATUS`, `LIBRARIES`, `WISHLIST`, spec and changelog.
- Verified after the commit: WASI Preview 2 artifact built with `kernc wasm` and ran under wasmtime 52.0.0 (PEG grammar, named regex groups, JSON typed decode); the browser target built and ran in headless Chrome with exit 0; `NativeCompilerTests` passed 9/9 with `KERN_TEST_NATIVE_AOT=1` (including NativeAOT publish and run), and a `kernc build --native --verbose` smoke program using the new natives reported `native: NativeAOT` and printed the expected output.
- Build 0 errors / 0 warnings, **1231/1231** tests passed, style clean.

### Data formats in WASM

- Added in-memory JSON, INI, TOML and YAML to the WASM profile. JSON includes typed decoding through `from_str<T>`. The JSONPath, JSON Patch and JSON Schema extensions remain in the CLI profile.
- Split the generated collection bindings into a separate file and kept `StdNativeTable.Create()` as the shared entry point. Verified browser output and validated the WASI component.
- Fixed NativeAOT generation when publication needs CLR bindings and the built-in tables already cover every used Kern native.
- Build clean, 1199/1199 tests passed including NativeAOT publication and execution. Style checks passed.

### Standalone DAP sessions and WASM result types

- Standalone `kernc debug --dap <port>` now accepts concurrent TCP DAP clients with separate breakpoints and a shared VM stop. The launch waits for the first configured client.
- Static bindings carry the name of a native result payload into WASM so `xml.parse` matches `Ok<xml_node>`. Added coverage through the project compiler and static resolver.
- Build 0 errors / 0 warnings, 1197/1197 tests passed, style clean. Verified the browser-profile WASM artifact with XML matching, a regex callback, ANSI and color.

### NativeAOT bindings, FFI lifetime, multi-client debugger and tooling batch (2026-12-16)

- NativeAOT builds now pre-bind used CLR/Kern specializations (`NativeCompiler.Bindings.cs`/`.Clr.cs`), so generic natives, reflection descriptors and ordinary `use dotnet` calls can be statically linked when compatible; `kern.image` stays excluded. Added `docs/api/native-aot.md`.
- FFI adds explicit `stdcall`/`winapi` calling conventions (including nested callback signatures), persistent reusable `ffi.callback` values with idempotent `close()`, and raw-pointer lifetime safety; documented in `docs/api/ffi-extensions.md`.
- Debugger attach accepts multiple DAP/console clients for one PID with shared pause/resume and independent detach; `docs/DEBUGGER.md` updated.
- Reflection `method_info.expression` reads bytecode control flow/branches without executing calls (`ExpressionReader.cs`); `nameof(owner.member)` resolves member names without reading the receiver; spec and `CHANGELOG_LANG.md` updated.
- ORM queries gained joins, grouping and projections (`OrmProjection.cs`, `docs/api/orm-query.md`); backend static files support Brotli/gzip negotiation with `Vary`/ETag; CLR imports keep optional default arguments and cross-type generic parameters; async `worker.join()` uses `await`.
- docs-site documentation split into lazily loaded per-page modules (`content/docs/`) with changelog data separated; `npm run build` green.
- Build 0 errors / 0 warnings, **1196/1196** tests passed, style clean.

### Release pin and wishlist closure (2026-12-16)

- Audited `docs/WISHLIST.md` against the implementation: every recorded item is closed except
  `kern.ui`. The file now separates the open UI milestone (design requirements, the `19_gui`
  dependency, the eQuantic.UI reference) from the closed library, tooling, language and std items,
  each with its implementation date and evidence link.
- Checked the published release list: the newest build is the prerelease `v0.1.0-build.54`
  (2026-12-16); the current repository has no normal release and no `v0.1.3`, so the earlier note
  about `0.1.3` was stale. `kern-version` keeps the base version `0.1.0` that the release workflow
  uses for `v<version>-build.<run>` tags.
- `kernw`/`kernw.cmd` now honour an optional `tag=` line in `kern-version` (default `v<version>`),
  so the pinned launcher can fetch an exact `-build.<run>` release; the download URL and the cache
  key use the pinned tag. `kern-version` pins `v0.1.0-build.54` plus all four archive SHA-256 values
  from that release, so the wrapper verifies what it downloads.
- `KernwTests` +1: the sh and PowerShell wrappers request `/v9.9.9-build.7/kern-<rid>.zip` and cache
  under `dist/9.9.9-build.7/`.
- Build 0 errors / 0 warnings, **1172/1172** tests passed, style clean; docs-site `npm run build`
  green.

### Documentation site: changelog page (2026-12-16)

- Added a curated `Changelog` page to `docs-site` (`src/content/changelog.tsx`): release and versioning rules from `kern-version` and the release workflow, 27 dated entries grouped by month with category tags, the milestone history table ending with the open `kern.ui` item, and where the canonical records live. Wired into the docs sidebar, the header navigation, the footer and the command palette.
- Fixed stale site claims: the introduction no longer says macros are missing and now names `kern.ui` as the remaining stage-2 item; two pages stopped listing `kern.toml` as a library/package channel; the footer now shows the `kern-version` value and its Changelog link opens the new page.
- `docs/KNOWN_ISSUES.md` §E re-synced: typed parser combinators in `kern.parse` and the `kernc wasm` target are recorded as shipped instead of missing.
- `npm run build` green (type-check + bundle, viewed in the browser); root build 0 errors / 0 warnings, 1171/1171 tests passed, style clean.

### Documentation site (2026-12-14)

- Added `docs-site/`: Vite + React + TypeScript + Tailwind CSS 4 documentation site, dark-first with a light theme. Home page, documentation shell (sidebar, TOC, command palette, theme toggle) and a data-driven gallery of 29 components with live examples, source and props tables.
- Added language guide pages for types, units, pattern matching and async/errors, sourced from the spec; every snippet was compiled and run with `kernc` so examples match the implementation. Wired them into the docs navigation and the introduction links.
- Added reference pages for the standard library (core types, `kern.*` modules, bundled libraries, compile-time calls), the CLI (commands, options, tests, build outputs, exit codes) and the debugger/LSP (console debugger, breakpoints, DAP attach, editor features, project analysis, trust). All code samples were executed with `kernc`; exit codes and output paths were verified against the CLI.
- Expanded every docs page with deeper sections (strings, function types, aliases, formatting, identity, results, cancellation, channels, theming, permissions, project discovery, profiles, debugging) and gave the table of contents nested third-level entries.
- The "On this page" rail now matches the Supabase pattern: a short white marker slides to the active heading with a spring instead of filling the whole rail, and the active label keeps its brand glow.
- `npm run build` green (type-check + bundle); root build 0 errors / 0 warnings, 1171/1171 tests passed, style clean (`docs-site` skipped by the style checker).

### nameof (2026-12-13)

- Renamed the type intrinsic to `nameof<T>()`. Added `nameof(variable)` for locals and parameters without a read or capture. Updated LSP hover, specs and example 24.
- Build 0 errors / 0 warnings, 1171/1171 tests passed. Verified example 24 and constant emission at -O0.

### Compile-time calls and standard library expansion (2026-12-13)

- Fold eligible scalar calls at -O1/-O2. Debug and profiling sessions preserve calls by default. Added validation attributes on primary fields, cache, color, image, schedule, Markdown, diff, and extensions to existing libraries. See [the API guide](docs/api/std-guide.md).
- Build 0 errors / 0 warnings, 1170/1170 tests passed, style clean. Examples 44 and 45 checked and executed. Generated API reference covers 1667 signatures. Next stage remains the deferred UI.

### Units and CLI help (2026-12-12)

- Added kern.units, example 43 and API documentation. Source-backed kern.* types now resolve in signatures. Grouped all 21 CLI topics with width-aware output and per-command -h/--help.
- Build 0 errors / 0 warnings, 1103/1103 tests, style clean. Verified example 43 and the API snippet.

### KernDS migration completed (2026-12-12)

- Ported literal test cases and path argument metadata. Nested calls, async functions and generators inherit active file scopes. Updated the std reference and example 10. Kept the main parser compatible with both async override spellings.
- Build 0 errors / 0 warnings, 1093/1093 tests, style clean, 8/8 runs in example 10. Rebuilt and executed example 42 on Wasmtime. The old checkout was removed after verifying a local Git bundle and patch.

### CLR imports (2026-12-12)

- Added scoped CLR import diagnostics, verbose reporting and AOT roots for non-generic CLR calls. Verified an actual NativeAOT executable with File.ReadAllText, StringBuilder and Math.Abs. Build clean, 1084/1084 tests passed.

### WebAssembly (2026-12-12)

- Implemented `kernc wasm` via NetWasm.Sdk 0.16.1 with embedded VM sources, static native checks, scoped target selection and publication cache. See [WASM](docs/WASM.md).
- Windows build 0 warnings / 0 errors, **1077/1077** tests. Example 42 produced the same output in Wasmtime and headless Chrome with a Cyrillic argument. The cached component matched byte for byte.
- Next stage remains the deferred UI.

### Rectangular QR and NuGet updates (2026-12-12)

- num.qr and least_squares share compact Householder factors. QR supports wide and rank-deficient inputs and preserves a nonnegative diagonal. Tested dimensions, orthogonality and reconstruction over eight input matrices.
- Updated all six outdated direct packages across the two solutions. NuGet.org reports no newer stable direct dependencies. No live PostgreSQL or MySQL endpoints were configured.
- Windows build 0 warnings / 0 errors, **1069/1069** tests, main repository style clean. Verified the QR example in docs/api/types.md.

### Parser combinators, least squares, declarative types and static native bindings (2026-12-12)

- Added typed parser combinators in Kern and Householder least squares without allocating a dense square Q. Generic construction, match and typeof resolve nested type arguments in the current frame.
- Constant reflect.define_type chains survive bytecode round trips. Methods, properties and computed definitions still require runtime execution.
- Generated 298 static bindings for core and selected std modules. CLI run and embedded hosts resolve other bindings lazily. Regenerate with tools/NativeTables as documented in docs/ARCHITECTURE.md.
- Windows build 0 warnings / 0 errors, **1068/1068** tests, **5/5** Kern parser tests, main repository style clean, example 41 verified. WASI/NetWasm host, CLI and publish cache remain separate work.

### Conversions and data formats (2026-12-12)

- Ported postfix casts and implicit/explicit conversion operators with generic inference, nullable lifting and checked downcasts. CastType participates in bytecode validation, linking and stack analysis.
- Added document-local YAML anchors, tags, flow collections and parse_all, XML namespaces, CDATA and comments, and typed regex.replace_with callbacks. Updated the spec, API reference and example 40.
- Windows build clean, **1047/1047** tests passed. Example 40 ran successfully. Checked style on the main repository in isolation because KernDS is a separate nested checkout.
- Remaining port candidates include parser combinators, least_squares, declarative dynamic type persistence and WASI/NetWasm support.

### FFI call stability (2026-12-12)

- Forward native calls no longer hand-emit `calli` IL: `native_fn` resolves one cached `[UnmanagedFunctionPointer(Cdecl)]` delegate type per signature, calls it through `Marshal.GetDelegateForFunctionPointer`, and callbacks reuse the same delegate type. Hand-emitted `calli` and the per-callback delegate builder are gone.
- Fixed an allocator mismatch found while chasing the crash: UTF-8 argument buffers were allocated with `Marshal.StringToCoTaskMemUTF8` but released with `Marshal.FreeHGlobal` (heap corruption risk); both sides now use `AllocHGlobal`.
- The intermittent test-host access violation (qsort callback, `0xC0000005`, ~4–5% of `~Ffi` runs) did not recur: 550/550 consecutive `~Ffi` runs and the full suite green. Exact trigger was never proven; `KNOWN_ISSUES.md` tracks it as fixed-but-monitored.
- Verified on Windows: solution build 0 warnings / 0 errors, **1025/1025** tests, style clean.

### Statically typed reflection descriptors (2026-12-10)

- Both forms of typeof return type. The compiler accepts explicit type annotations, distinguishes type from object in overload resolution, and recognizes descriptor values in runtime type patterns.
- VS Code extension 0.2.9 reports type for inferred descriptor variables and typeof calls. Existing reflection calls on object receivers retain compatibility.
- Verified on Windows: solution build without warnings, 1025/1025 tests, reflection examples 35/37/38, and both hover results from the installed extension server.

### Editor and debugger usability (2026-12-10)

- Hover and signature help show callable parameter names, types and declared defaults. Hover shows inferred local types, and interpolation expressions have independent editor tokens.
- DAP steps through executable source lines and selected match arms. Frame scopes expose arguments, locals and the current bytecode instruction.
- Unbraced if statements accept assignments, parenthesized swaps assign existing locals, and project compilation preserves module metadata. Examples 38 and 39 cover custom and built-in attributes.
- Verified on Windows: solution build without warnings, 1022/1022 tests, examples 16/38/39, and local VS Code extension 0.2.8.

### Crypto extensions: JWT claims and byte-key APIs (2026-12-10)

- `kern.security.jwt_verify_claims(token, secret[, leeway[, issuer, audience]]) -> result<str, str>` verifies HS256 plus `exp`/`nbf`/`iss`/`aud`. `jwt_verify` keeps checking only the signature and `alg`.
- All keys and passwords in `kern.security`/`kern.crypto` accept `collection<u8>` (`list<u8>`/`array<u8>`): HMAC, BLAKE2b/BLAKE3 keyed, AES-GCM, ChaCha20, Ed25519, JWT, Argon2id, bcrypt, PBKDF2. Byte inputs are copied into a zeroed temporary buffer; byte bcrypt allows NUL and up to 72 bytes.
- Added typed pattern binding tests (`list<i32>`, `str?`) in `IsPatternTests`.
- Next: none for this batch; spec §16, `docs/api/security.md`, `docs/CRYPTO_REVIEW.md`, `DECISIONS_NEEDED.md` and `CHANGELOG_LANG.md` updated.

### FFI 0.2 follow-up

- Emit concrete cdecl callback delegates, preserve the VM types of native structure dictionaries, and bind names in generic and nullable type patterns.
- Refresh the FFI reference and run example 20 through the project CLI on Windows x64. It exercises a by-value C structure, qsort with a Kern callback and UTF-8 memory helpers.
- Verified: solution build 0 warnings / 0 errors, 998/998 tests, 18/18 targeted FFI tests, style clean.


### Cryptography review and debugger pause (2026-12-09)

- Internal security review of `kern.security`/`kern.crypto` (`docs/CRYPTO_REVIEW.md`): fixed a PBKDF2 `verify_password` bypass (empty/oversized records), malformed PEM escaping as raw .NET exceptions, JWT `alg` confusion, RSA size validation, unbounded PBKDF2 iterations and sensitive-buffer zeroing. External independent audit is still recommended.
- Debugger `pause` now stops a program that is idle/waiting in `await`; native functions/methods and tuple patterns work in `print`; a second DAP client can attach after a clean disconnect. `DEBUGGER.md`/`KNOWN_ISSUES.md` updated.
- Verified: solution build 0 warnings / 0 errors, **988/988** tests, style clean.

### Typed TOML dates

- `kern.toml` now returns `datetime`, `local_date` and `local_time` values for TOML dates instead of strings. `toml.to_str` writes them as TOML literals and `json.to_str` as ISO-8601 strings. Tests cover offset and local date-times, dates, times, fractional seconds and invalid dates.

### Debugger startup wait

- `kernc run --debug-wait` prints a PID and waits before starting the VM. DAP attach releases startup after `configurationDone` and stops before the first instruction.

### DAP attach and primitive FFI references

- VS Code attaches to a local `kernc run --debug` process by PID. Primitive FFI pointer arguments use `shared<T>` cells, with writeback after the native call.

### LSP rename with macro expansion

- Reference lookup maps verbatim macro arguments to original tokens. Rename validates generated references after re-expansion and rejects ambiguous origins or changed bindings.

### Formatter and REPL

- `kernc fmt` uses parser-provided continuations, reindents delimiters and preserves literal, comment and macro argument bytes. The REPL uses the shared compiler and macro pipeline, buffers incomplete input and reports runtime failures.

### Task scopes and typed configuration

- `tasks.scope` owns child tasks, requests cooperative cancellation on failure and waits for cleanup. `config.load<T>` binds defaults, file values and environment overrides to declared fields.

### Property-based testing

- `kern.test.for_all` runs generated cases with seed replay and reduces the first counterexample. Built-in generators cover integers, booleans, printable ASCII strings and lists. Failed properties surface through the existing test runner.

### Cryptography

- `kern.security` exposes BLAKE3, Ed25519, Argon2id and bcrypt through Bouncy Castle. Added reference-vector, invalid-input and Kern invocation tests. Independent review of the integration remains open.
- Native result marshalling preserves `Ok` and `Err` when `ed25519_sign` runs through the NativeAOT call path.

### Rational numbers and fixed-size vectors

- Documented `rational` and `vec2`/`vec3`/`vec4`. Tests exercise the Kern operators and cover coordinates whose squares would overflow or underflow without scaling.

### Parenthesized calls (2026-12-08)

- Added parser diagnostics and regression coverage for call-like juxtaposition. Native calls, methods, function values and input functions all use a parenthesized argument list.

### Debugger print: match and lambdas (2026-12-08)

- `print`/DAP `evaluate` now accept `match` with literals (numbers, strings, chars, bool, `nil`), ranges (`1..=5`, `'a'..='z'`), `_`, bindings (`v`, `i32 n`, `var n`), type and constructor/structural patterns, list patterns with `..`/`..rest`, guards (`if` or `:`) and or-patterns; the targetless `match { cond => … }` form also works.
- Lambdas (`fun(i32 n) -> i32 n * n`, `fun(str s) { … }`) are callable Kern values (`KClrDelegate`), so they can be passed to user functions/methods and to `list.map`/`filter`; `KFunc` now accepts CLR delegates as callables.
- `print` is parsed as a normal call: `print(value)`, `print (value)` and `print()` are accepted; `print value` and bare `print` are rejected with a hint. Debug expressions stay expression-only: no `var`/`loop`/`ret`, tuple patterns or native calls inside the expression. Docs (`DEBUGGER.md`, `KNOWN_ISSUES.md`, `REMAINING.md`) updated.

### DAP pause request (2026-12-08)

- The DAP server now honours the `pause` request: the next instruction stops with reason `pause` (a request while already stopped is ignored, so it cannot cause a second stop after `continue`).
- `DapDebuggerTests` (+1) runs a long loop, sends `pause`, checks the stopped reason and stack, then continues and waits for the program to exit.

### Interpreted native delegates in NativeAOT (2026-12-07)

- In a NativeAOT host the resolver no longer calls `MethodInfo.Invoke` for ordinary natives: it builds the same expression tree with the non-generic `KMarshal.To(KValue, Type)`/`KMarshal.FromReturn` and compiles it as an interpreted delegate (`Compile(preferInterpretation: true)`).
- Members that need `ref`/`out`, CLR delegates, open generic types, async results (`KTask`, `Task`, `KResult`) or `use dotnet` keep the reflection path. Generic natives still exclude a program from AOT.
- `NativeResolver(catalog, interpretOnly: true)` lets tests exercise the AOT path on the normal host; `InterpretedNativeTests` (2) covers void, primitive, string, handle-return and panic cases.
- The env-gated end-to-end AOT test now also calls a native (`mean`) and passed with a real `dotnet publish` NativeAOT build.
- Verified: solution build 0 warnings / 0 errors, style clean, NativeAOT end-to-end green.

### Sparse matrices and general eigen (2026-12-07)

- `kern.num` has `sparse(rows, cols, [[строка, столбец, значение], …])` (COO storage, repeated coordinates add up, zeros are not stored) with `rows`/`cols`/`nonzeros`, `get`, `to_dense`, `transpose`, `add`, `matmul` and `matvec`. Wrong coordinates, shapes or vector lengths raise a panic.
- `eigen(a[, iterations])` returns `eigen_result` with complex `values` (sorted) and `vectors` for real non-symmetric matrices: Hessenberg reduction, shifted QR with Wilkinson deflation and Gaussian-elimination eigenvectors. `eigen_symmetric` and `qr` are unchanged.
- Tests `NumModuleTests` (+3): shape/get/dense/transpose/add/matmul/matvec, out-of-range panic, rotation-matrix eigenvalues `±i` with residual check and a triangular 2×2 case.
- Verified: solution build 0 warnings / 0 errors, **904/904** tests, style clean.

### Example dependencies in VS Code

- The installed CLI searches for libraries in the project's ancestors. LSP isolates nested projects and reads literal build targets and dependencies without executing the build script.

### VS Code F5 launch

- The Kern extension launches the nearest project or the active file under the debugger. DAP uses stdio and forwards program output to the Debug Console.

### Stable parameter hints

- Inlay hints stay visible on unchanged calls while the project has errors. The server remaps their positions after edits and replaces them after a successful analysis.

### VS Code signature help

- Signature help shows named, typed overloads and highlights the current parameter, including named arguments. It opens on typing an opening parenthesis or by pressing Ctrl+Shift+Space inside a call.

### LSP parameter names

- Inlay hints use the resolved callable's parameter names. Signature help shows names and types while the call is being entered.

### VS Code integration

- The extension can ship with the Kern server, enables semantic highlighting for Kern by default and exposes a restart command and workspace-trusted project analysis setting.

### LSP workspace folders and project-aware analysis

- Each workspace folder has its own document and compiler state. The CLI can opt in to build target analysis and macro expansion with `kernc lsp --execute-project-code`.

### Generic test cases and editor support

- The test runner accepts repeated concrete type cases and applies the CLI capability policy in each VM.
- The language server uses bound expressions for member chains and overload hover. It exposes project references, rename and full semantic tokens, and refreshes diagnostics when project files change on disk.

### Remaining work audit

- Updated the stage 1 backlog and wishlist to record shipped regex callback replacement, TOML multiline strings, path helpers, and the LSP match quick fix and external library discovery. Documented the remaining limits of PID attach, editor analysis and NativeAOT.

### Documentation audit

- Updated the LSP quick fix and compiler tooling references, the standard-library status, and the debugger attach description. The Russian source specification now points to the maintained canonical document.

### Attribute fields, TOML and example coverage

- Attribute instances use the declared field slots, skipping class layout padding. The reflection example exercises both class attributes.
- TOML keeps quotes immediately before multiline closing delimiters, including strings inside arrays and before a following key.
- Example checks include builder workspaces and the nested mathx library. Refreshed the API reference for datetime.of overloads and regex callback replacement.

### Stage-1 limitations, batch 1 (2026-12-05)

- `datetime.of` accepts 3–6 arguments (missing hour/minute/second default to 0) via explicit native overloads; native C# optional parameters are still not imported generally.
- A `with`-expression is now valid as a list element when parenthesized: `[(p:{ x = 1 })]`. Inside parentheses `:` is no longer treated as a dictionary separator.
- `kern.toml` parses TOML 1.0 multiline basic (`"""…"""`) and literal (`'''…'''`) strings, including the opening-newline trim, escapes/line-ending backslash and multiline strings inside arrays.
- `kern.regex.replace(text, fun(str) -> str)` replaces each match with the callback result; a panic propagates.
- `KNOWN_ISSUES.md` §E was re-audited: spec-mandated/owner-decided items (`is` patterns on `unit`, `!is`/`||` binding rules, derived protocol materialization, `kern.text`/`kern.num` in C#) moved to "By design"; stale claims removed (`conc_*.snapshot/keys/values` are already typed, `kern.test.fail` is already `never`, `.kbc` types match by full name). `STDLIB_STATUS.md` and `REMAINING.md` synchronised.
- Spec updated for derived protocols (§15), `with` in lists (round 27), `datetime.of` (§16), TOML multiline and regex callback (§16); `CHANGELOG_LANG.md` has the entries.
- Verified: solution build 0 warnings / 0 errors, **869/869** tests, style clean.

### Debugger attach by PID (2026-12-04)

- `kernc run --debug [--debug-port <port>]` starts a loopback debug server inside the running process and publishes PID, port and a per-run token to `<temp>/kern-debug/<pid>.json`; before attach the program runs normally.
- `kernc debug --attach <pid>` validates the PID and process start time against the discovery file, connects, and stops the program on the next instruction. `break`/`step`/`locals`/`stack`/`print` then work as in the local debugger.
- `detach`/`quit` disconnect without terminating the program; `terminate` aborts it. Closing the client input detaches as well. Discovery files are removed when the host stops.
- Shared command handling moved to `DebugSession` (used by both `ConsoleDebugger` and `RemoteDebugHost`).
- Tests `AttachDebuggerTests` (5): in-process attach/breakpoint/locals/detach, unknown PID, CLI argument validation, `--debug` conflicts with `--watch`/the console debugger, discovery lifecycle.
- Fixed `kernc debug --dap <port>`: the port is validated (`1..65535`) before a listener is created, so `--dap 0`/bad ports now fail with a diagnostic instead of blocking in `AcceptClient()` forever.
- Verified: solution build 0 warnings / 0 errors, **866/866** tests, style clean. Docs: `docs/DEBUGGER.md`, `KNOWN_ISSUES.md`, `REMAINING.md`, `DECISIONS_NEEDED.md`, spec §15, `CHANGELOG_LANG.md`.

### Backlog without owner decisions (2026-12-03)

- `use dotnet`: an open generic type now closes with Kern-declared `type`/`unit` arguments (`List<Point>`); the marshaller keeps the VM object instead of wrapping it twice.
- `kernc test` runs `#[test]` instance methods: fields default to `none`, the receiver-only constructor runs, then the method; tests in generic types and generic methods are skipped.
- Debugger `print` accepts list literals (`[1, 2]`, `[]`) and constructs `type`/`unit` by short name (`Point(21)`), adapting numeric literals to declared field and parameter types. `match` and lambdas remain unsupported.
- `ExampleCompileTests` now runs `kernc check` over every example with `src/main.kern` (all but `19_gui`), not just three fixed paths.
- Docs synced: `examples/README.md` rows 25–37 and sections 32–34, `KNOWN_ISSUES.md` §E ORM claim (`migrate`, `belongs_to`/`has_many` exist), spec §12.10 generic arguments and §15 `kernc test` methods, `docs/REMAINING.md`.
- Verified: solution build 0 warnings / 0 errors, **861/861** tests, style clean.

### Review 2026-12-03: owner push verification

- Local `master` is even with `origin/master` at `b36911f`; the tree is clean.
- The eight owner commits `79d4386..e67eb8d` matched the recorded status: signed and range patterns, native property reflection, `KRN2307` for undeclared attributes, the API reference and examples 35–37.
- `253f247` ("lol") dropped unused `using` directives in `FileApi`/`ReflectionInfoApi` and shortened `System.IO.File`/`Directory` to `File`/`Directory`. `b36911f` ("lol2") removed the two stray `examples/swift_pairs*.swift` files, so those two commits changed nothing except the `using` cleanup.
- Verified: solution build 0 warnings and 0 errors, **821/821** tests, style clean. The API generator still reports 36 modules, 112 types and 1,305 signatures; `docs/api/Kern.Runtime.md` only needed regenerated source line links after the `using` removal.

### Native property reflection and attribute validation

- The bytecode catalog exposes native getters and setters through type.properties, type.get_property and property_info. Receiver type arguments specialize property types and accessors.
- Undeclared attributes now fail compilation with KRN2307. Built-in attributes, expanded attribute macros and declared or imported custom attribute types still work.
- The reflection example instantiates the declared entity and column attribute units and reads their fields. All eight example projects that use attributes pass kernc check.

### Pattern, reflection and standard library fixes

- Signed numeric literals and narrow integer ranges agree across the compiler, VM and transpiler. A negated range rejects incompatible values before comparison.
- Reflection on primitives returns empty declared-member collections, and native descriptors report receiver-specialized signatures. Shared updates are typed as callbacks. Unqualified core formatting and standard module imports resolve without filename collisions.
- Three runnable examples cover declared and dynamic reflection, native generic methods, CSV, paths, regex, JSON and shared cells.
- All 817 tests passed. The generated C# and Kotlin regression compiled with warnings treated as errors and produced the same results as the VM.

### API reference and follow-up checks

- Signed numeric literals work as patterns and as either endpoint of a range. Native reflected methods preserve Kern parameter names through generic specialization.
- Added the Russian API reference for built-in types, Kern-authored modules, standard library and five optional libraries. The generator verifies all 1,305 native signatures against the compiler catalog.
- Solution build passed with zero warnings and errors. All 812 tests passed.


### Match range and native reflection follow-up

- Range patterns accept signed integer constants and reject unsupported types at compile time. Match coverage combines unguarded intervals and individual values.
- Reflection closes native methods with their own type parameters through `make_generic_method`, using receiver type arguments automatically.
- Solution build passed with zero warnings and errors. All 811 tests passed. The emitted Kotlin short-circuit pattern example compiled and ran.

### Compiler, editor, reflection and paths

- Successful is-pattern conditions record their bindings across short-circuit conjunctions. Verified the VM and emitted C#, with regression coverage for Kotlin generation.
- Match range coverage detects unreachable arms. Literal-valued constants are accepted as bounds, and the LSP offers to insert missing match arms. Local declarations that hide imported module names report KRN2310.
- Native type methods are discoverable and callable through reflection, including methods closed by receiver type arguments. Added relative and with_extension to kern.path.
- Verification passed with warnings treated as errors, 802 tests and style clean.

### Warning cleanup

- Backend integration tests pass the xUnit cancellation token to HTTP, SSE and WebSocket calls.
- The transpiler handles nullable slice bounds and property assignments. Unit patterns omit redundant type checks when the subject's static type already matches.
- Clean solution rebuild and generated C# smoke build both pass with warnings treated as errors.

### Batch 2026-12-02: pattern binding fixes

- Both transpiler targets now assign pattern bindings before evaluating guards and make successful `is` bindings available to the following code. A failed guard continues at the next match arm after the first matching alternative. Ordinary unions use the target's object type.
- The binder reports duplicate names in later alternatives as `KRN2106`. Added regression tests for the binder and both generators.
- Compiled and ran the generated C# against guarded, overlapping, and `is` patterns. Kotlin generation is covered by the regression tests.
- Verification met: build 0 errors, tests **797/797**, style clean.

### Batch 2026-12-02: precise `LEX005` for numeric literals

- `Lexer.ReadNumber` is split into `ReadRadixNumber`/`ReadDecimalNumber`; each malformed form now reports the offending character instead of the whole literal.
- Radix digits: `0b102` highlights `2` and says `допустимы 0 и 1`; `0x1G`/`0h19` name the allowed sets. A prefix without digits (`0x`, `0B`) highlights the prefix; the standalone `0b` zero token stays valid.
- Decimal forms: a missing exponent digit highlights the sign (`1e+`) or the bad character (`1.5e-x` → `x`); `_` at an edge or doubled is reported at that separator; an unknown suffix is highlighted whole (`1q`).
- Tests `NumericDiagnosticTests` (19); spec §3 and `CHANGELOG_LANG.md` updated.

### Batch 2026-12-02: bindings in or-patterns

- Every alternative of `p1 | p2` may bind names; the first alternative declares the shared slots and the rest write into them, so the guard and arm body see one value. Name or type mismatches report `KRN2115`.
- Or-patterns are now accepted after `is` as well (`d is width(var n) | height(var n)`).
- The transpiler lowers or-patterns with bindings as one branch per alternative, so each branch declares its own values.
- Tests `OrPatternBindingTests` (8); spec §11 and the diagnostics table, `CHANGELOG_LANG.md` and `docs/WISHLIST.md` updated.
- Verification: build 0 errors, tests **775/775**, style clean.

### Batch 2026-12-02: named argument shorthand and named tuple literals

- `f(host:, port:)` is shorthand for `f(host: host, port: port)`. The value is an unqualified name at the call site, so ordering, duplicate and type checks are unchanged; an unresolved name reports `KRN2103` on `host:`.
- Named tuple literals `(lo = 1, hi = 10)` take their names from the literal (`bounds.hi`). A named expected type must match (`KRN2102`), a duplicate name is `KRN2101`, and a single member needs the trailing comma (`PAR021`).
- Tests `NamedArgumentsAndTuplesTests` (11); spec §3/§6, `CHANGELOG_LANG.md`, `DECISIONS_NEEDED.md` Q27 and `docs/WISHLIST.md` updated.
- Verification: build 0 errors, tests **767/767**, style clean.

### Decisions confirmed for stage 1 on 2026-12-01

- Keep the current std scope, .NET wrappers and type erasure, and attribute validation. Keep dynamic types process-local and regex replacements string-based.
- File capability scopes are enforced for `file.*` by the VM. The owner deferred WASM and UI, and confirmed their order: WASM first, then Compose-style UI with client-side browser navigation.

### Batch 2026-12-02: filesystem capability scopes

- Check dynamic `file.*` paths against the executing function's declared directories. Verified copy after a bytecode round trip, move with a denied source, and a Windows junction pointing outside the scope.
- Verification: build 0 errors, tests **755/755**, style clean.

### Batch 2026-12-01: getter context and inherited generic methods

- Bind expression-bodied getters against the declared property type. Project inherited receivers onto the constructed generic base before overload resolution.
- Verification: build 0 errors, tests **754/754**, style clean.

### Batch 2026-12-01: owner type arguments in instance methods

- Instance methods use the owner type parameters in the binder and carry concrete arguments in the VM. Covered local annotations, sibling calls, `typeof<T>()`, and dictionary validation through an object-returning wrapper.
- Calls through a constructed generic base still have an overload-resolution gap. Property-body typing remains an open decision.
- Local verification: build 0 errors, tests **752/752**, style clean.

### Review 2026-12-01: owner batch `7811f54..ed77918`

- Reviewed the four owner commits and re-verified HEAD: build 0 errors, tests **751/751**, style clean.
- Found two pre-existing gaps of generic `type`/`unit` methods: the owner's type parameters are unusable in a method body, and a `dict<T, V>` key inside such a method is emitted erased, so the VM accepts an unhashable reified key. Reproductions are in `docs/KNOWN_ISSUES.md` §E.
- Expression-bodied property getters do not receive the expected type; options are in `DECISIONS_NEEDED.md`.

### Release workflow 2026-12-01: artifact upload retry

- A transient GitHub artifact-service timeout on `CreateArtifact` failed the `macos-15-intel` package job after the build and packaging had already succeeded. The upload step now tolerates one failure and retries with `overwrite`, uploads the already-compressed zip with `compression-level: 0`, and keeps artifacts for 7 days.
- The failed run itself needs a re-run (or the next push, which re-runs all four packages).

### Batch 2026-12-01: dictionary keys, contextual typing and async profiling

- Check hashability in dictionary type declarations, literals and concrete call results. The VM checks reified keys in generic bodies. Async calls, generators and closures preserve type arguments for dictionary construction.
- Pass the expected type to value-producing `if` branches, `match` arms and the last expression of a block.
- The profiler counts executed instructions by bytecode source location under a shared lock. Tests verify exact counts across interleaved resumes and concurrent sampling.
- Local verification: build 0 errors, tests **751/751**, style clean. `kernc check` passes for 40 of 41 example projects. A generic-unit library built by the previous compiler still links and runs.

### Batch 2026-12-01: call resolution, syntax and Kotlin output

- Applicable module overloads take priority over imported and globally available native functions in unqualified calls.
- A function or lambda without a return annotation discards the expression value and returns `void`. The spec records the rules for `0b`, `?:`, and `with` inside interpolation.
- Kotlin emits a writable slot initialized by the executed branch for generic and result-valued temporaries.
- Local verification: build 0 errors, tests **735/735**, style clean. `kernc check` passes for 40 of 41 example projects (the remaining example needs `kern.ui`).
- Kotlin/JVM 2.2.21 compiled and ran the generated `25_transpile` project. The probe covered both result branches, both list branches and a nullable generic value.

### Batch 2026-12-01: audit the examples

- `kernc check` passes for 40 of 41 example projects. `19_gui` requires the planned `kern.ui` library.
- Corrected comments, checked database and worker results, and removed unreachable code in the async example.
- Confirmed the missing return-type inference in §6 and eager `TODO()` in generated Kotlin from `25_transpile`. Reproductions are in `DECISIONS_NEEDED.md` and `docs/KNOWN_ISSUES.md`.
- Local verification: build 0 errors, tests **726/726**, style clean. Both backend examples answered HTTP 200 on loopback.

### Batch 2026-12-01: .NET 11 migration and language audit

- Projects and release tooling target `net11.0`. The SDK baseline is 11.0.100.
- Fixed multiline member access through `?.` and through `.` after a comment (spec §11). Isolated the CSV test that redirects process-wide stdout.
- Local verification: build 0 errors, tests **726/726**, style clean.
- Four open language questions and reproductions are recorded in `DECISIONS_NEEDED.md`.

### Батч 2026-12-01: нативные функции в рефлексии

Сделано и проверено (build 0 errors, suite **723/723**, style clean):
- `reflect.functions()` после функций модуля перечисляет нативные функции, на которые
  ссылается байткод (каталог подключённых модулей целиком не попадает); `find_function(name)`
  находит нативную функцию при однозначном имени; `functions_with_attribute` тоже видит их.
- `method_info.call`/`call_static` вызывают нативную функцию через нативную привязку;
  `Interpreter.RunValue` больше не падает на нативном `FunctionDef`.
- Тест `ReflectionModuleTests` (+1: `to_debug` через `find_function`/`call_static`; +1:
  сеттер динамического свойства `property.set`); spec раунд 18, `docs/REMAINING.md`,
  `CHANGELOG_LANG.md` обновлены.

### Батч 2026-12-01 (owner request): делегаты CLR → Kern в `use dotnet`

Сделано и проверено (build 0 errors, suite **721/721**, style clean):
- `KClrDelegate` (`Kern.Vm.Values`) хранит `System.Delegate` и вызывает его через
  рефлексию `Invoke`; `NativeResolver` оборачивает возвращённые делегаты и в
  скомпилированном, и в рефлексионном пути.
- Делегат из BCL — обычное вызываемое значение Kern: `var twice = helper.Twice(); twice(21)`,
  работает через `CallValue`, `RunValue` и `StartAsync` (как завершённая задача).
- Такой делегат можно передать обратно в CLR-параметр-делегат и в нативную обёртку,
  ожидающую функцию (`xs.map(twice)`); `ConvertArgument` пропускает его как есть.
- Тесты `DotnetInteropAdvancedTests` (+4: `Func`/`Action`, round-trip через Kern-лямбду,
  колбэк `map`); spec §12.10, `docs/LIBRARIES.md`, `docs/REMAINING.md`,
  `docs/KNOWN_ISSUES.md`, `CHANGELOG_LANG.md` обновлены.
- Попутно: `tools/kernw.ps1` распаковывает архив через `ZipFile.ExtractToDirectory` —
  `Expand-Archive -Force` в Windows PowerShell 5.1 зовёт отсутствующий 3-аргументный
  overload; `KernwTests` снова зелёные. `Interpreter` conversions вынесены в
  `Interpreter.Conversions.cs` (лимит 800 строк на файл).

### Батч 2026-11-30 (owner request): generic-методы BCL в `use dotnet`

Сделано и проверено (build 0 errors, suite **717/717**, style clean):
- `DotnetCatalog` больше не пропускает `MethodInfo.IsGenericMethodDefinition`: generic-методы
  импортируются, `T[]`/`Converter<T,TOutput>` и прочие generic-параметры маппятся в Kern.
- `NativeResolver` закрывает такие методы реальными аргументами через `MakeGenericMethod`
  (рефлексионный путь); у экземплярного члена generic-владельца явные `<…>` относятся только
  к параметрам метода, параметры владельца берутся из получателя.
- `NativeFunctionDescriptor.MethodGenericParameters` отделяет параметры метода от владельца;
  `FunctionSymbol.MethodGenericParameters` + `GenericInference` учитывают это при выводе.
- Нативные обёртки Kern с generic CLR-методом по-прежнему закрываются `object`-ом (скомпилированный
  делегат или рефлексия), поэтому `lazy`, `seq.map`, `tasks.*`, `thread.spawn*` и т.п. не сломались.
- Тесты `DotnetInteropAdvancedTests` (+4): дескриптор `ConvertAll`, вызов без явных аргументов,
  `ConvertAll<str>`, `Activator.CreateInstance<i32>()`; spec §12.10, `docs/REMAINING.md`,
  `docs/KNOWN_ISSUES.md`, `CHANGELOG_LANG.md` обновлены.

### Батч 2026-11-04 (owner request): отладчик, профайлер, рефлексия, протоколы

Сделано и проверено (build 0 errors, suite **714/714**, style clean):
- **Отладчик:** `print` вычисляет выражения (арифметика/сравнения/логика, поля,
  индексы, вызовы функций и методов); `kernc debug --dap <порт>` поднимает DAP-сервер
  для IDE/удалённой отладки (точки останова, стек, локальные, `evaluate`, шаг).
- **Профайлер:** дерево вызовов по токенам кадров (async-возобновления сохраняют
  родителя), плюс прежняя плоская таблица и горячие строки.
- **Рефлексия:** `type.methods/properties/get_method` видят унаследованные члены;
  `reflect.define_type` умеет `method`/`static_method`/`property`, поля родителей
  копируются в раскладку.
- **Протоколы:** derived `hash`/`compare`/`clone` стали обычными методами и видны в
  `MemberTable`, `.kbc` и рефлексии.
- Тесты `DapDebuggerTests`, `ProfilerTests`, `ProtocolMaterializationTests`,
  `ReflectionModuleTests`, `DebuggerTests`; docs/DEBUGGER.md, spec §7/§16/§18,
  `docs/REMAINING.md`, `docs/KNOWN_ISSUES.md` обновлены.

### Батч 2026-11-04 (owner request): модули/сборка, отладчик, `kern.text`/`kern.num`

Сделано и проверено (build 0 errors, suite **705/705**, style clean):
- **Static-init нескольких модулей:** инициализаторы статических полей всех файлов
  проекта склеиваются в один `<static-init>` в порядке зависимостей; `KRN1014` убран.
- **`kernc dll`:** типы `.kbc` сопоставляются по полному имени `module.Type`; библиотека
  и потребитель могут иметь одноимённые типы (тест с двумя `User`).
- **Отладчик:** `.kbc` v4 хранит имена локальных слотов (параметры, `$`, локальные);
  `locals` показывает имена, `print` принимает имя/слот/простое выражение
  (`+ - * / %`, литералы, скобки, конкатенация строк).
- **`kern.text`/`kern.num`:** оставлены на C# (owner разрешил fallback); публичный API
  не менялся. Причина — нужны BCL-примитивы (графемы, Unicode-нормализация, UTF-8,
  комплексные числа/FFT/QR/собственные значения), которых у Kern нет.
- Attach/remote отладчика не реализованы: в `DECISIONS_NEEDED.md` добавлен вопрос о
  протоколе (DAP / свой TCP / не делать).
- Тесты `MultiModuleInitializerTests` (2), `DebuggerTests` (+3), `KbcLinkTests` (+1);
  spec §5, `docs/DEBUGGER.md`, `docs/ARCHITECTURE.md`, `docs/REMAINING.md`,
  `docs/KNOWN_ISSUES.md` обновлены.

### Батч 2026-11-04 (owner request): `use` source-модулей и продвинутый `use dotnet`

Сделано и проверено (build 0 errors, suite **699/699**, style clean):
- **Квалифицированный доступ:** `ModuleScope` хранит импортированные модули по
  короткому имени; `use kern.ini[parse]` → `ini.parse(...)`, `use util.*` →
  `util.twice(...)`. Локальная переменная или тип с тем же именем важнее; неизвестный
  член модуля — `KRN2103` (spec §5).
- **Открытые generic-типы BCL:** `DotnetCatalog` импортирует `List<T>`,
  `Dictionary<K,V>`; члены параметризованы типом-владельцем, CLR-тип закрывается
  аргументами вызова (`NativeTypeArgs` → `MakeGenericType`), значения остаются
  нативными handle-объектами.
- **`params`:** расширенная форма CLR (`String.Join("-", "a", "b")`); binder пакует
  аргументы в `array<T>`, явный массив продолжает работать.
- **`ref`/`out`:** `NativeParameterDescriptor.IsByRef` → Kern `*T`; рефлексионный
  вызов пишет значение обратно в `IValueCell` (`Int32.TryParse("42", *value)`).
- **Делегаты:** `Action`/`Func`/`Predicate`/`Comparison`/`Converter` принимают
  Kern-функции через `DelegateAdapter` (Kern → CLR; NativeAOT не поддержан).
- Тесты `ModuleQualifiedAccessTests` (5), `DotnetInteropAdvancedTests` (7);
  spec §5/§12.10, `CHANGELOG_LANG.md`, `docs/REMAINING.md`, `docs/KNOWN_ISSUES.md`,
  `DECISIONS_NEEDED.md` обновлены.

### Батч 2026-11-04 (owner request): валидация аргументов и целей атрибутов

Сделано и проверено (build 0 errors, suite **686/686**, style clean):
- Новый `Semantics/Attributes/AttributeValidation.cs`: цели и аргументы встроенных
  атрибутов; нарушение — `KRN2101`, неизвестное имя — по-прежнему `KRN2307`.
- Универсальные `deprecated`/`must_use`/`cfg`/`if`/`allow`; только функция —
  `inline`/`no_inline`/`memo`/`needs`/`test`/`macro`/маршруты; `type` или функция —
  `auth`/`roles`; только `type` — `controller`/`singleton`/`transient`/`scoped`;
  поле/свойство — `inject`; `type`/`unit` — `derive`; `module` — только в начале
  файла или перед `project`.
- Проверяются аргументы: 0/1 строка, списки строк, коды `allow`, capability-имена
  `needs` (с `fs.read("scope")`/`fs.write("scope")`), пары `key = "value"` у
  `module`, `optional: true/false` у `inject`.
- Тесты `AttributeValidationTests` (28), `AttributeSymbolTests` переведён на
  неизвестный атрибут для проверки сырых аргументов; spec §7, `CHANGELOG_LANG.md`,
  `docs/REMAINING.md`, `docs/KNOWN_ISSUES.md`, `docs/LIBRARIES.md` обновлены.

### Батч 2026-11-04 (owner request): авто-релиз на каждый push

- `.github/workflows/release.yml` переработан: каждый push в `master` публикует
  GitHub Release `v<версия>-build.<run>` (prerelease, версия из `kern-version`);
  тег `v*` — обычный релиз и latest; manual dispatch позволяет задать версию.
  Перед упаковкой идёт style/build/test, архивы `kern-<rid>.zip` +
  `SHA256SUMS.txt`. Описано в `docs/DISTRIBUTION.md`.
- Первый запуск показал красный `verify` на Ubuntu (CI был красным с 2026-11-03):
  `PackageFetchTests` строил путь кэша из sha256 в верхнем регистре (на Linux пути
  регистрозависимы), а `kernw` на системах без `unzip` падал на GNU `tar`, который
  не читает zip. Исправлено: нижний регистр в тесте; в `kernw` fallback
  `python3 -m zipfile` перед `tar`. Проверено: **658/658** на Windows и на
  Ubuntu 24.04 (WSL).
- Загрузка ассетов: релиз создаёт `softprops/action-gh-release`, а файлы грузятся
  по одному через `gh release upload --clobber` с проверкой состояния и повторами;
  зависший ассет теперь валит job, а не публикуется молча.
- Проверено на живом пуше: `v0.1.0-build.7` — все четыре архива в состоянии
  `uploaded`, скачивание отдаёт 200, `latest` остался `v0.1.3`. В
  `v0.1.0-build.6` linux-архив завис из-за сбоя GitHub (этот prerelease можно
  удалить вручную).
- Осталось: при желании авто-подъём версии и обновление `kern-version` с
  checksums. ~~`kern-version` сейчас `0.1.0`, хотя последний обычный релиз — `0.1.3`.~~
  Устарело: в текущем репозитории обычного релиза `v0.1.3` нет, последняя опубликованная
  сборка — prerelease `v0.1.0-build.54`; `kern-version` закрепляет её через `tag=` и
  контрольные суммы (см. запись от 2026-12-16 выше).

### Батч 2026-11-04 (owner request): закрытие известных ограничений

Сделано и проверено (build 0 errors, suite **658/658**, style clean):
- `with`: заменяет auto-property (через backing-поле) и вычисляемые свойства с `set`
  (вызов setter'а, включая виртуальный); свойство только для чтения — `KRN2105`.
  Тесты `WithExpressionTests` (+2).
- `use dotnet`: статические члены импортируются и у обычных классов (`String.Join`,
  `Int32.Parse`); accessor'ы получают имя свойства (`Capacity`, а не `set_Capacity`);
  сеттеры свойств работают через `obj.Property = value`; `params` импортируется как
  `array<T>` (массив передаётся явно). Тесты `DotnetInteropTests` (+2).
- `kernc test` прокачивает асинхронные `#[test]`-функции до завершения. Тест
  `ToolingCommandTests.Test_command_pumps_async_tests`.
- Одиночный `.kern`-файл компилируется через общий `CompileFiles`: макросы и
  автоподключение `Kern.Std` работают так же, как в проекте. Тест `KernStdTests`.
- Профилировщик считает **собственное** время функции (без времени вложенных вызовов)
  в дополнение к включительному; в отчёте две колонки. Тест `ToolingCommandTests`.
- Чтение через пользовательский `op []` использует общий резолвер перегрузок:
  неоднозначность — `KRN1402` вместо «первого подходящего»; форма расширения
  `op TypeName.[]`/`op TypeName.[]=` теперь парсится и работает. Тесты
  `IndexAssignmentTests` (+1).
- Протокольные операторы `hash`/`compare`/`clone`/`to_str`/`to_debug` проверяют арность
  и тип результата при объявлении (`KRN2101`), а не только в месте вызова. Тест
  `EqualityOperatorTests` (+1).
- `kern.regex`: `escape(text)` и `regex.escape(...)`; `regex.try_new(...)` уже работал.
  Тест `RegexModuleTests` (+1).
- `docs/KNOWN_ISSUES.md` §E переписан: убраны уже исправленные пункты (`result`/`panic`,
  `str`↔`list<char>`, открытые срезы, `fail: never`, константные преобразования,
  однострочные generic-объявления, `seq.len`, module attributes и т.д.) и зафиксированы
  только реально оставшиеся ограничения.
- Обновлены `docs/spec/kern.en.md` (§12.10, `with`, тесты), `CHANGELOG_LANG.md`,
  `DECISIONS_NEEDED.md`.

Осталось (подробно — `docs/KNOWN_ISSUES.md` §E): валидация атрибутов, открытые
generic-типы/by-ref/delegates в `use dotnet`, scope-capabilities, call tree в профайлере,
attach/eval в отладчике, квалифицированный доступ к source-модулям, `kern.text`/`kern.num`
на Kern, `kern.ui`, `kernc wasm`. Краткая сводка — `docs/REMAINING.md`.

### Батч 2026-11-03 (owner request): модульные атрибуты, `op []=`, манифест пакета

Сделано и проверено (build 0 errors, target tests green):
- `#[module(...)]` в начале файла или перед `project a.b:` — модульные атрибуты;
  остальные ведущие атрибуты по-прежнему относятся к первому объявлению.
  `ModuleSymbol.Attributes` → `KbcModule.Attributes` → `reflect.module_attributes()`.
  Тесты `ModuleAttributeTests` (3).
- `op []=(i32 i, T v)` — пользовательский сеттер индексатора: `x[i] = v` и составное
  `x[i] += v` (чтение через `op []` + комбинация + запись). Без сеттера — `KRN2106`.
  Тесты `IndexAssignmentTests` (+2).
- Пакеты: `kern-package.json` (`name`, `version`, `description`, `permissions`) и
  `kern-package.sig` (RSA PKCS#1 SHA-256 по байтам манифеста; ключ из
  `KERN_PACKAGE_PUBLIC_KEY`/`KERN_PACKAGE_KEY_FILE`). Имя должно совпадать с `t.pkg`,
  пакеты без манифеста совместимы. Тест `PackageFetchTests` (+1); `docs/BUILDER.md` §8.
- `use dotnet`: обычные классы теперь импортируют конструкторы и экземплярные
  методы/свойства (`SelfClrType`, приёмник `arguments[0]`, `Expression.New`/AOT `Invoke`).
  Тесты `DotnetInteropTests` (+2); spec §12.10, `KNOWN_ISSUES.md` обновлены.
- `str`: графемные члены `graphemes()`, `grapheme_len`, `grapheme_at(i)` и `normalize(form)`;
  `len`/индексы остаются UTF-16 (spec), `normalize` — no-op при `InvariantGlobalization=true`.
  Тесты `StringGraphemeTests` (3).
- Вложенная деструктуризация кортежей в объявлениях: `(i32 a, (i32 b, i32 c)) = pair`
  (паттерны `match` уже поддерживали вложенность). Тест `TuplePatternTests` (+1).
- `Kern.Std`: `kern.ansi`, `kern.csv` и `kern.parse` на Kern; `StdSources` автоматически
  добавляет модуль при `use kern.ansi…`/`use kern.csv…`/`use kern.parse…`. C# `CsvApi` и
  `ParseApi` удалены; CSV использует псевдонимы `csv_parse`/`csv_parse_dicts`/`csv_to_str`,
  чтобы не конфликтовать с глобальными `parse`/`to_str`. Для `\uNNNN` в `kern.parse` добавлен
  `text.from_code(code) -> char`. Тесты `KernStdTests` (4), `ParseModuleTests` (4) через CLI.
- Исправлена лексика `!`: `!is`/`!in` — только на границе слова, унарный операнд включает
  постфикс (`!is_letter(x)` = `!(is_letter(x))`), маркер `T!` — только вплотную к типу.
  Тесты `OperatorBoundaryTests` (2).
- `use dotnet`: имена членов/параметров/типов сохраняются как в C# (`b.Length`,
  `File.ReadAllText`, `Math.Abs`), `DotnetCatalog` больше не делает snake_case.
  Обновлены spec §12.10, `docs/LIBRARIES.md`, `DotnetInteropTests`.
- `StdSources.Include` не дублирует std-модуль, определённый самим проектом, и не реагирует
  на `use kern.*` в комментариях: `kernc check`/`kernc test src/Kern.Std/std/kern` работают,
  self-тесты std — 5/5. Тесты `KernStdTests` (+2); suite **650/650**.
- Native generics: runtime-аргументы generic-функций — `CallGeneric`, `CallVirtualGeneric`,
  `TypeOfParam`, `TypeFactory.FromSig(TypeSig, KType[])`; `typeof<T>()`, передача `T` и
  generic instance-методы работают. Тесты `GenericTypeArgsTests` и `NativeGenericTests`;
  suite **646/646**. Generic-функция не является значением — её инстанцируют в вызове.
- Обновлены spec §5/§7/§12.10/§18, `CHANGELOG_LANG.md`, `DECISIONS_NEEDED.md`.
- Позже закрыто (2026-11-04): `typeof<T>()` внутри generic-функций (runtime type args) и
  автоподключение `Kern.Std` с заменой C#-модулей (`kern.csv`, `kern.parse`).

### Батч 2026-11-03 (owner request): capabilities — только `--deny`

Сделано и проверено (build 0 errors, тесты 627/627, style clean):
- Capabilities по умолчанию **разрешены все** — это поведение сохранено и теперь
  единственное: `CapabilityPolicy` без политики (`null`) ничего не проверяет.
- `--allow` удалён: `kernc run/debug --allow …` теперь ошибка аргументов с подсказкой.
- `kernc run/debug --deny fs.write,net` запрещает перечисленные capabilities;
  `--deny all` запрещает все. Проверка — в VM перед нативным вызовом.
- `#[needs(...)]` остаётся декларацией функции и compile-time проверкой покрытия
  (`KRN2401`) только для функций, где он указан.
- Тесты `CapabilityTests` обновлены: default allow-all, `--deny`, `--deny all`,
  отказ от `--allow`. Документация: `docs/CAPABILITIES.md`, spec §16,
  `docs/KNOWN_ISSUES.md`, `DECISIONS_NEEDED.md`.

### Батч 2026-11-03 (owner request): bootstrap B1 — AST и парсер

Сделано и проверено (`kernc check bootstrap`, `kernc test bootstrap` 12/12):
- `bootstrap/src/ast.kern` — однородный AST (`ast_node`, `ast_decl`, `ast_program`,
  `parse_error`, `parse_result`) и текстовый дамп.
- `bootstrap/src/lexer.kern` расширен: строки с префиксами `f/r/x/v`, char-литералы,
  числа `0x/0b/0h`, `_`, суффиксы, операторы `**`, `**=`, `..=`, `!in`, `!is`, `?.`, `?:`.
- `bootstrap/src/syntax.kern` — состояние парсера, токены, типы, балансировка скобок.
- `bootstrap/src/parser.kern` — рекурсивный спуск + Pratt: объявления `use/fun/type/unit/
  unit!/op` и расширения, локальные функции, лямбды, `if`/`loop`/`match`,
  деструктуризация и множественное присваивание, диапазоны с шагом, вызовы с
  именованными аргументами, `$`/`$field`.
- `bootstrap/src/parser_tests.kern` — 9 новых тестов; AST для `examples/01_basics`…
  `05_functions` разбирается без ошибок. `docs/BOOTSTRAP.md` и `bootstrap/README.md`
  обновлены; следующий срез — B2 (binder/typecheck).

### Батч 2026-11-03 (owner request): NativeAOT, оптимизатор, шаблоны

Сделано и проверено (build 0 errors, тесты 624/624, style clean):
- `kernc build --native` теперь публикует совместимые программы через **NativeAOT**
  (`PublishAot`, `TrimMode=full`); для generic-нативов, внешних `Kern.Lib.*` DLL,
  `use dotnet`/`kern.reflection`/`type` и чужого RID — осознанный fallback на
  self-contained single-file с причиной в stderr. Пример 01: AOT-бинарник 15.8 MB,
  запускается. NativeAOT-путь в `NativeResolver` больше не использует
  `MakeGenericMethod` (вызов через `MethodInfo.Invoke` + `KMarshal`), поэтому
  `format`/`println` работают. Тесты `NativeCompilerTests` (+ end-to-end под
  `KERN_TEST_NATIVE_AOT=1`).
- Оптимизатор `-O2` доделан: `Inliner` встраивает `#[inline]`-функции с ветвлениями,
  циклами, несколькими `ret` и локальными слотами (корректный ремап смещений/слотов,
  `Ret` → `Jmp` в конец), `DeadFunctionEliminator` не трогает методы типов и
  `Pub`/`#[test]`, `StackAnalyzer` считает точный `MaxStack` по CFG. Тесты
  `OptimizerTests` (+ встраивание ветвлений/локальных).
- `kern.text`: шаблонизатор получил `{{#if}}/{{else}}/{{/if}}`,
  `{{#each items}}` с `{{this}}`, `{{@index}}` и `{{else}}` для пустой коллекции,
  `{{& key}}` без экранирования и `template_render_with(template, values, partials)`
  с `{{> partial}}`. Тесты `TextExtrasTests` (+ цикл, ветвление, partial).
- Std-библиотеки: `kern.num` получил `det`, `inverse`, `matrix_rank([eps])`,
  `qr -> [Q, R]`, `eigen_symmetric -> [values, vectors]` (Якоби); `kern.security` —
  BLAKE2b (`blake2b`, `blake2b_keyed`, размер 1..64); `kern.toml` — inline-таблицы,
  массивы таблиц `[[a]]`, многострочные массивы, hex/oct/bin и `_` в числах,
  `inf`/`nan`, ISO-даты строками. Тесты `NumModuleTests`, `SecurityModuleTests`,
  `StdModulesExtraTests` (+4).

### Батч 2026-11-03 (owner request): capabilities

Сделано и проверено (build 0 errors, тесты 619/619, style clean):
- `#[needs(...)]`, `kernc run/debug --deny` (в исходном батче был и `--allow`, удалён 2026-11-03), проверка в binder (`KRN2401`) и VM.
- `[KernCapability]` на нативных модулях/методах; `kern.io` (файлы), `kern.http`,
  `kern.net`, `kern.process` аннотированы. Path-scope парсится, но пока не ограничивает путь.
- Тесты `CapabilityTests` (5).
- Начат self-hosted компилятор: `bootstrap/src/lexer.kern` (лексер на Kern), `kernc test bootstrap`
  (3 теста) и `kernc run bootstrap`; план — `docs/BOOTSTRAP.md`.

### Батч 2026-11-03 (owner request): identity, оптимизатор, async-генераторы

Сделано и проверено (build 0 errors, тесты 613/613, style clean):
- `===`/`!==` для `unit`/`unit!` и функций — identity ссылки (`RefEq`/`RefNe`);
  присваивание `unit` по-прежнему копирует, `==` структурный. Тесты `UnitIdentityTests`.
- `-O2`: инлайнинг простых `#[inline]`-функций, удаление мёртвых приватных функций
  приложения, точный `MaxStack` (CFG). Тесты `OptimizerTests`.
- Async-генераторы решено не поддерживать: `async fun` + `yield` — `KRN2101`,
  асинхронные источники — `async_iter<T>`. Тесты `AsyncGeneratorTests`.

### Батч 2026-11-03 (owner request): `seq.len`, in/ref/out, M13

Сделано и проверено (build 0 errors, тесты 607/607, style clean):
- `seq.len` и повторная итерация: элементы кэшируются в общем ядре, `iter()` даёт независимый
  курсор, `loop`/`to_list` начинают с начала; `next()` остаётся одноразовым. Тесты
  `GeneratorTests` (+2).
- Параметры `&T` (in) и `*T` (ref): ячейки `IValueCell`,
  опкоды `LoadRef`/`StoreRef`/`RefLocal`/`RefField`/`RefStatic`; алиасы, поля, статика и
  захваты работают. Отдельного `out T` нет — его роль выполняет `*T`. Тесты
  `ReferenceParameterTests` (8), примеры `33_references` и `34_out_parameters`.
- M13: `t.pkg("name", url: …, sha256: …)` — HTTPS, обязательный SHA-256, кэш
  `~/.kern/pkgs/<sha256>/`, распаковка без zip-slip; проект с `build.kern` становится
  include, `.kbc` — зависимостью. `kernw`/`kernw.cmd` + `kern-version` запускают
  закреплённый `kernc` из GitHub Releases. Тесты `PackageFetchTests` (4), `KernwTests` (2).
- Отладчик: `kernc debug <файл|папка>` — точки останова по строке/файлу/функции,
  `step`/`next`/`finish`, `locals`/`stack`/`print`, `quit`; VM-хук `IDebugHook`.
  Документация `docs/DEBUGGER.md`, тесты `DebuggerTests` (4).
- Архитектурные примеры `examples/arch_mvc`, `arch_mvvm`, `arch_mvp`, `arch_mvi`,
  `arch_viper`, `arch_state_machine` — с golden-выводом.

### Батч 2026-11-03 (owner request): закрытие языковых пробелов

Сделано и проверено (build 0 errors, тесты 579/579, style clean):
- Открытые границы срезов (spec §3): `xs[..end]`, `xs[start..]`, `xs[..]`, `xs[start..:step]`
  для `list`/`array`/`str`; новые опкоды `SliceFrom`/`SliceStepFrom`. Тесты `OpenSliceTests` (4).
- Паттерны кортежей (spec §11): `(p1, p2)` в `match` и справа от `is`; кортеж из связываний
  считается безусловной ветвью для KRN2110/KRN2111. Тесты `TuplePatternTests` (4).
- Контекстные `str` ↔ `list<char>`: опкоды `StrChars`/`CharsToStr`, классификация
  `ConversionKind.StrToListChar`/`ListCharToStr`. Тесты `CharListConversionTests` (2).
- `fail` из `kern.test` имеет тип `never`, поэтому допустим в позиции значения. Тесты
  `FailNeverTests` (2).
- Отложены с вопросами в `DECISIONS_NEEDED.md`: `seq.len`/повторная итерация, async-генераторы,
  запись через пользовательский `op []`, `in/ref/out`.

### Батч 2026-11-02 (owner request): размер, проекты, диагностика, инструменты, библиотеки

Сделано и проверено (build 0 errors, тесты 549/549):
- `.kbc` v3: LEB128 + Brotli, без дублирующего канонического текста; старые v2 читаются.
  Пример 17: 136 КБ → 12 КБ. Добавлены `file.read_bytes/write_bytes`, `text.to_utf8/from_utf8`.
- Виды проектов: `kernc new app|exe|console|lib|library|classlib|service`; `kernc build`
  для lib-цели пишет готовый `.kbc` без entry и с `kern.stub`. `kernc dist` (и задача
  `<цель>:dist`) собирает переносимый `dist/<имя>/` с хостом, `program.kbc` и `libs/`;
  `dist --native` — один самодостаточный файл.
- Язык: цепочки сравнений `0 < x < 10` (один раз средний операнд), `#[if(os/arch/target)]`,
  `#[allow(...)]`, `#[memo]`, связанные места диагностики (`примечание:`),
  `--deny-warnings`; `kern run --profile` (функции + горячие строки);
  `kernc explain-type <файл> "<выражение>"`; `kernc build --native [--target rid]`
  (самодостаточный однофайловый хост со встроенным `.kbc`, проверено на Windows).
- Библиотеки: `kern.security`, `kern.text` (Levenshtein/slug/Unicode/Markdown/шаблоны),
  `kern.parse` (базовый разбор), `kern.num` (статистика/матрицы/FFT/complex).
- Бутстраппинг: `string_builder` (эффективная сборка строк) и `use dotnet.System.IO[File, Path]`
  (способ C: статические методы/свойства BCL, работают и в `.kbc`-хосте через рефлексию по
  ключу `dotnet:<тип>`). `file.read_bytes/write_bytes`, `text.to_utf8/from_utf8` — уже были.
- Инструменты: `kernc lsp` (сервер на stdio) и минимальное расширение VS Code
  `editors/vscode` (`npm install`, F5) — диагностика, completion с сигнатурами и членами
  после `.`, signature help, hover, definition (включая импортированные файлы и члены),
  document symbols, formatting; LSP читает
  `src/**/*.kern` проекта и `libs/**/Kern.Lib.*.dll`; `build.kern` видит `workspace`/`target`
  через `build_prelude`; у примитивов подсказываются `to_str`/`to_debug`; см. `docs/LSP.md`.
  Лицензия — MIT.
- Отчёт по бутстраппингу — `docs/BOOTSTRAP.md`; `in`/`ref` (`&T`/`*T`, роль `out` выполняет `*T`) —
  `docs/IN_REF_OUT.md`. `docs/TOKEN_BUDGET.md` удалён.

Не сделано/ограничения: манифест пакета/подпись — отдельное решение;
шаблонизатор `kern.text` не вычисляет выражения в тегах (только имена,
`this`, `@index`); `kern.parse` без комбинаторов/PEG (только базовые разборщики и диагностика);
`kern.num` без собственных чисел/матричных разложений; «настоящие» C#-генерики не
переписаны — вопрос в `DECISIONS_NEEDED.md`; `kernc build --native` откатывается на
single-file для generic-нативов, внешних DLL, reflection и чужого RID.

### Открытый объём (2026-11-02)

Не реализовано:
- UI: `kern.ui` / `libs/Kern.Lib.Ui` отсутствует, `examples/19_gui` не запускается. Решено (2026-11-03): делать **последним**, когда всё главное готово.
- Инструменты: `kernc wasm` (решено 2026-11-03 — WASI P2 через **NetWasm**, не реализовано; нужен reflection-free хост и урезанный std — `DECISIONS_NEEDED.md`). `kernc new`, `kernc doc` (doctest), `kernc run --watch` реализованы 2026-11-02; package fetching (M13), `kernw`, отладчик `kernc debug` и архитектурные примеры — 2026-11-03.
- Язык: префиксы строк `r`/`f`/`x`/`v` в любом порядке (`rf`=`fr`, `xf`=`fx`, `xrf`=`frx`); `use dotnet.X[...]` (только статические члены BCL), запись через пользовательский `op []` (решено оставить как в C#: только чтение). `in`/`ref` (`&T`/`*T`, роль `out` выполняет `*T`), identity для `unit` (`===`/`!==`), async-генераторы (решено не поддерживать), `seq.len`/повторная итерация, инлайнинг/DCE/точный `MaxStack` — реализованы 2026-11-03.
- Известные ограничения: `define_type` без методов/свойств (generics/родители и `instantiate()` атрибута есть); макросы не раскрываются в одиночном `CompileCore`; LSP видит только каталог `Kern.Runtime`.

- **Remaining std modules implemented (2026-11-02, owner request):** `kern.ansi` (colors/styles/strip/256/RGB), `kern.ini` (sections ↔ dict), `kern.toml` (tables/arrays/scalars), `kern.net` (hostname/resolve/IP/reachability), time zones in `kern.time` (`time.zone(s)`, `datetime.now_in/in_zone`, `zone_name`); `StdModulesExtraTests` (5).
- **M14 data structures implemented (2026-11-02, owner request):** `deque`, `priority_queue`, `sorted_dict`, `sorted_set`, `bitset`, `ring_buffer`, `lazy`, `frozen_list/frozen_dict/frozen_set`, `span`; shared `KValue` ordering (`op compare` for user types); example `32_data_structures`; `DataStructuresTests` (14). Native generic member return types now substitute receiver arguments (`SubstituteNativeReturn`).
- **Language/API gaps closed (2026-11-02, owner request):** slice step (`xs[a..b:step]`, positive only), user `op in` on the right operand, `ctor(args)` argument-type checks, configurable VM frame limit (`KERN_MAX_CALL_DEPTH`, default 10 000), module property assignment (`log.level = …`), `regex.try_new(...)` qualified form, native `database` (renamed from `db`, so `Ok(db)` bindings are safe again), `log.to_file -> result<bool, str>`. Tests `LanguageExtrasTests` (7); `DbMigrationsTests` updated.
- **`kern.random` added (2026-11-02, owner request):** internal std module with crypto-strong
  `i32/i64([min,] max)`, `f64`, `bool`, `bytes(n) -> list<u8>`, `hex(n)`, `choice<T>`,
  `shuffle<T>`, `sample<T>`, plus deterministic `random.rng(seed)` (`rng`:
  `next_i32/next_i64/next_f64/next_bool/choice/shuffle/sample`, xorshift64). Contract in spec §16
  and `docs/LIBRARIES.md`; `RandomTests` (2). CI fix commit `66fcc80` pushed to origin.
- **CI fixes (2026-11-02, GitHub Actions report):** an awaited canceled/failed task could leave the
  outer `task<T>` pending forever (`Resume` called `state.Fail` without `CompleteTask`), which made
  example `29_async` flaky/hang in Release; fixed in `Interpreter.Resume`, regression
  `TaskCancellationTests`. `tools/check-style.mjs` now recognises AST subfolders with `/`
  separators (Linux CI reported false namespace mismatches), and `.gitattributes` forces CRLF on
  checkout on every platform (`* text=auto eol=crlf`), so Linux CI no longer sees LF.
- **Trimmed/single-file publish fixed + portable distribution (2026-11-02, owner report):** native
  modules/types and the optimizer are found by reflection, so `PublishTrimmed` removed them
  (`KRN2201 format/println`, `list<str> нет методов`, `__build_env`). `Kern.Cli.csproj` now roots
  `Kern.Core/Bytecode/Vm/Binding/Runtime/Compiler` + `kernc`, and
  `Properties/ILLink.Descriptors.xml` keeps debugger attributes used by runtime-loaded `Kern.Lib.*`
  (otherwise `GetCustomAttributes` throws `TypeLoadException`). Verified trimmed single-file
  `kernc` on examples 01/02 (run) and 13/27 (check) with `libs/`. Added
  `tools/package-release.ps1` + `docs/DISTRIBUTION.md`: publishes `kernc`, copies `libs/_out/*`
  into `libs/`, examples and `README.txt`, and produces `dist/kern-<rid>.zip` (~29 MB).
- **LSP MVP implemented (2026-11-02, owner request):** new `src/Kern.Lsp` (`kern-lsp`, JSON-RPC
  over stdio) with diagnostics from `ProjectCompiler`, completion, hover, definition,
  document symbols and formatting; `docs/LSP.md` documents capabilities and limits (core
  catalog only, syntactic hover/definition). `LspTests` (7) cover the protocol handlers; suite
  **470/470**, style clean.
- **Generators and lazy `seq<T>` implemented (2026-11-02, owner request):** `yield` keyword/statement;
  functions `-> seq<T>` with `yield` are lazy generators; `seq<T>` (native, parent `iter<T>`) with
  `next/to_list/map/filter/take/skip`; VM parks on the new `OpCode.Yield`. `GeneratorTests` cover
  laziness, ordering, `loop`, nil end; suite **463/463**, style clean. `global.json` opts into
  Microsoft.Testing.Platform for `dotnet test` on .NET 10. Known gaps: async generators, `len`,
  restarting a sequence.
- **TCO implemented (2026-11-02, owner request):** append-only `TailCall` opcode; codegen emits it
  for direct self-recursion in return position (last expression, `ret`, `if`/`match`/block tails);
  the VM reuses the frame without pushing. Virtual/async/ctor calls and mutual recursion are not
  optimized. `TailCallTests` recurse 200 000 deep; mutual recursion still overflows. Suite
  **461/461**; build/style clean.
- **Backend package: `kern.auth` + OpenAPI + versioned migrations (2026-11-02, owner request):**
  `kern.auth` native module (Base32 secrets, RFC 4226/6238 HOTP/TOTP, `totp_url`, Base64URL
  tokens, `constant_time_eq`); `Kern.Lib.Db` gained `migration`/`migrator` with a
  `kern_migrations` history table, ordered `up()` in per-migration transactions, `pending`/
  `applied`; `Kern.Lib.Backend` gained `a.openapi(path[, title, version])`,
  `a.openapi_document(...)` and a self-contained `a.openapi_ui(path[, json_path])` building
  OpenAPI 3.1 from HTTP routes (WebSocket/SSE skipped, path params typed). `sqlite`/`postgres`/
  `mysql` now declare the common `db` parent. Tests: **459/459** (33 new); libs and main
  solutions build clean; style clean.
- **Four workstreams approved (2026-11-02, owner request), contract fixed:** (1) `kern.log`/`kern.cli`/
  `kern.config`/`kern.process` tool modules, (2) LSP server, (3) backend package (OpenAPI + auth +
  versioned migrations), (4) generators/`seq<T>` + TCO. The exact API of the four std modules is now
  fixed in spec §16 "Библиотеки" and `docs/LIBRARIES.md`. All four slices are implemented:
  tool modules (`src/Kern.Runtime/{Logging,Cli,Config,Processes}` + `StdToolModulesTests`), the LSP
  MVP (`src/Kern.Lsp`), the backend package (auth/OpenAPI/versioned migrations), and
  generators/`seq<T>` + TCO. Known gap retained: module property assignment (`log.level = …`)
  does not bind (use `log.set_level`); `to_file -> result<void, str>`.
- **Backend WebSocket diagnosis (2026-11-02, owner bug report):** a plain HTTP request to a
  WebSocket-only path now returns `426 Upgrade Required` with `Upgrade: websocket` instead of the
  misleading `405 метод не поддерживается`; a real WebSocket handshake still works. Example 27
  documents `websocat ws://localhost:8080/echo`; regression asserted in
  `BackendIntegrationTests`. Suite **420/420**; style clean.
- **Streaming/cancellation, ORM migrations/relations, 25_transpile (2026-11-02, owner request):**
  backend `res.stream(content_type, fun (res_writer w) { … })` with `write/write_line/flush/close`,
  `ctx.cancelled`/`res_writer.cancelled` (cooperative cancellation on client disconnect); ORM
  `table.migrate()` (create table + add missing columns, no history) and
  `orm.belongs_to`/`orm.has_many` relations (`find`/`all`, no cascades/eager loading). External
  `libs/Kern.Lib.Transpile` (`kern.transpile`) is implemented: `transpiler("csharp"|"kotlin")`,
  `map_script`, `text/file/project` (`result`), C#/Kotlin targets, generated `KernRuntime.cs/.kt`,
  user mappings; example 25 checks/runs and writes C#/Kotlin. Generated C# is compiled in
  `TranspileTests`; example 31 is check/run clean from an empty `out/` after recursive
  `kernc check <container>` + `prebuild.txt`. Suite **420/420**; style clean; examples clean
  **30/31** (only `19_gui`, stage-2).
- **CLI/backend runtime fixes (2026-11-02, owner report):** `kernc run` now sets the current
  directory to the project root (or the source file's directory) for the program and restores it
  afterwards; `<target>:run` uses the target root. Relative paths such as `sqlite db("app.db")`,
  static files and `env.cwd` therefore resolve next to the program, not next to `kernc`. The
  backend HTTP pump restarts `HttpListener` after transient HTTP.sys/listener errors and keeps the
  server alive until `stop()`; verified by a >2-minute example-13 run and a CWD CLI test. Suite
  **415/415**; examples clean **28/31**.
- **DB PostgreSQL/MySQL and FFI finished (2026-11-02, owner request):** `libs/Kern.Lib.Db` now
  works end-to-end on PostgreSQL 18 and MySQL 8 (live CRUD/boolean columns/transactions/`last_id`,
  async query), not just SQLite; placeholders are rewritten to Npgsql-safe `@p1…`, and ORM emits
  `BOOLEAN` for `bool`. `DbCommonTests` + `DbLiveTests` cover URLs/dialects/values and live servers
  (the latter run when `KERN_PG_URL`/`KERN_MYSQL_URL` are set). New external `libs/Kern.Lib.Ffi`
  (`kern.ffi`): `native_lib`/`native_fn`, `.dll/.so/.dylib` loading, `fn("strlen", "i64(str)")`,
  `call([...])`, `has`, `close`, cdecl `calli`, void/bool/ints/floats/`ptr`/UTF-8 `str`; example 20
  checks and runs, `FfiTests` cover strlen/abs/atof and error paths. Full suite **415/415**;
  examples clean **28/31**.
- **Backend library implemented (2026-11-02, owner request):** external `libs/Kern.Lib.Backend`
  (`kern.backend`, `kern.backend.server.*`) with `app`/`route_group` router, middleware, `ctx`/`res`,
  attribute controllers (`#[controller]`, `#[get]`, `#[auth]`, `#[roles]`), DI-scoped controller
  instances, JWT HS256/sessions/roles, WebSocket/SSE and `await a.serve()`. Example 13 was rewritten
  from the nonexistent `kern.web`/`kern.server` to `kern.backend` + `kern.db` and now checks/runs
  (SQLite + ORM + HTTP); example 27 (DI, controllers, JWT, middleware, SSE, WebSocket, `/stop`)
  checks/runs too. Verified over `localhost` (users, login, todos CRUD, roles, WS echo, SSE hello).
  `LibraryResolver` now resolves sibling library dependencies (`Kern.Lib.Backend` → `Kern.Lib.Di`).
  Backend hardening: SSE replay via `Last-Event-ID` (window 256), ETag/Last-Modified/304 and
  `Range` for static files, optional file-backed sessions (`sessions("file.json")`), and the
  library attributes (`controller/auth/roles/singleton/transient/scoped/inject`) are now in the
  compiler catalog (no `KRN2307`). Backend tests: **26** unit/loopback tests in
  `src/Kern.Tests/Features/Backend` (routes, JWT, sessions/file, responses, controllers/DI,
  middleware, static files+range, WS/SSE+broadcast/replay, accept/handle).
  Full suite **415/415**; examples clean **28/31**.
- **DB and DI libraries implemented (2026-11-02, owner request):** external `libs/Kern.Lib.Db`
  (SQLite/PostgreSQL/MySQL + `orm.table<T>`) and `libs/Kern.Lib.Di` (`container`) now build via
  `dotnet build libs/Kern.Libs.slnx` into `libs/_out`. SQLite/PostgreSQL/MySQL CRUD/query/scalar/
  transactions and the ORM are verified end-to-end by example 15 and `DbLiveTests`; DI
  registrations (singleton/transient/scoped, named, factories, `scan`, `#[inject]`, scope, dispose)
  by example 26. Native `e_sqlite3` is
  resolved from the library's `runtimes/<rid>/native`. Examples 15/20/26 check and run; clean
  examples **28/31**.
- **Owner batch "доделай всё" closed (2026-11-01):** Q17 (unit! ctor writes), Q18 (`KRN2192`
  required fields), Q19 (`$.field` and `$[A].member` rejected; `$[A]member` is the new form),
  Q23 (op `==` + dict hash/equality overrides),
  Q25/B8b (`to_str`/`to_debug` convention, 04_flow golden active), Q32 (`regex_match` +
  `r.match`), plus confirmed Q20/Q21/Q22/Q24/Q26/Q27. `is` patterns landed: full match-pattern
  RHS, bindings under `&&`/then-branch, smart casts, `KRN2101` for bindings under negation/`||`.
  Tests added: `SelfAndImmutableTests`, `RequiredFieldTests`, `EqualityOperatorTests`,
  `FormattingConventionTests`, `IsPatternTests` (7). Suite **370/370**; style clean; goldens
  **21 active**; examples clean **27/31**.
- **`kernc test` added (2026-11-01, owner request):** command `kernc test <файл.kern|папка>`
  compiles and runs every `#[test]` function without arguments; a panic/assert failure counts
  as a failed test, the rest continue. For a `build.kern` project all targets are tested, for a
  convention folder — its single target. Examples 10 and 16 pass (`3` and `2` tests); a failing
  test returns exit code 1. Help text, spec and decisions updated; tests `TestCommandTests`.
- **Q19 syntax correction (2026-11-01, owner request):** parent selection no longer uses a dot:
  `$[A]member`, `fun $[A]foo(...)`, `str $[A]name`; `$[A].member` is `PAR003`, `$[A]` alone is
  the parent value. Parser, diagnostics, tests and example 06 migrated; full suite 370/370.
- **M14 `with` + `is` landed (2026-11-01):** `x:{ a = 1 }` returns a copy of a `unit`/`type`
  with instance fields replaced (parser, binder, codegen: `CloneObject` + `StoreField`);
  inherited fields and generic receiver substitution work, `unit!`/static/unknown/duplicate
  fields are diagnosed, the original is unchanged. `x is Pattern` supports type/constructor/
  structural/literal/range/`var`/`_`/`nil`/generic/nullable patterns. Remaining M14 slices:
  generators/`seq<T>`, tail calls, data structures, docs/CLI.
- **M12 hardening (2026-11-01, nearly closed):** goldens for 09/18/23 plus 04 (all active),
  formatter idempotence over every example, compile-only checks for 16/17/31-mathx, CI matrix
  enabled. Suite **370/370**; style clean; goldens **21 active**; examples clean **27/31**. Only CI needs an actual push
  by the owner.
- **M9 closed (2026-11-01, owner request):** reflection and macros finished. Runtime: the `type`
  value exposes `name/full_name/args/parents/fields/properties/methods/constructors/attributes`,
  `is_enum/is_unit/is_abstract/is_interface/is_declared`, `enum_names`,
  `has_attribute/attribute`, `get_field/get_property/get_method(s)`, `get/set`, `create`,
  `is_instance`, `is_assignable_from`; wrappers `field_info/property_info/method_info/param_info/
  attribute_info` (including `matches/named`, `params`, `call_static`); static `reflect`
  (`types/find_type/types_with_attribute/functions/find_function/functions_with_attribute/
  module_attributes/type_of`) and a minimal `define_type` builder (unit/class, fields, field/type
  attributes). Compile-time: `typeof<T>()`, `typeof(x)`, `name_of<T>()`, `field_names`,
  `property_names`, `method_names`, `parent_names`, `attribute_names`, `has_attribute`. Macros:
  `#[macro]`/`#[macro("expr")]`, `#[derive(name)]`, `name!(...)`, `macro_ctx` (`decl`, `args`,
  `member/top/expr`, `error/warn`, `fresh`, `quote`), textual pipeline in the CLI before parsing,
  separate mini-project for macro files, up to 16 expression passes, diagnostics KRN1502/1503.
  Acceptance examples 24 and 28 check, run and have goldens. Limits: macros expand only through the
  project/CLI pipeline (not single-file `CompileCore`); `define_type` has no generics/parents/methods;
  `attribute_info.instantiate()` is not implemented. Suite **328/328**; style clean; examples clean **23/31**.
- **M8 + M10 closed (2026-11-01, owner request):** CLI/builder finished: `kernc dll|exe`, built-in
  tasks `<target>:compile|run|exe|dll|check|dis|test` plus `:compile`/`:clean`, profiles (`-p`:
  optimize/warnings-as-errors/env), `t.args` defaults, env exported to run/tasks, hash skip includes
  `.kbc` contents, `w.include` recursively builds child workspaces, library discovery
  (`KERN_LIBS`, `libs`, `~/.kern/libs`, project/target `lib_path`, `t.lib`) loads external
  `Kern.Lib.*.dll` into the native catalog. `exe` writes `<dist>/<name>[.exe]` as host + `program.kbc`;
  the host runs the adjacent bytecode, so example 11's `app:exe` produces a working executable.
  M10: `kernc dll` embeds interface stubs (`kern.stub(path, module, text)`, bodies → `panic("kbc")`,
  inferred-return bodies kept, `main` cut); consumers with `t.kbc(path)` compile against the stubs and
  `KbcLinker` replaces them with real code (type/field/function/global maps, field-layout check,
  pool-operand relocation, appended lambdas/helpers, chained static init). `w.include` projects can be
  source dependencies (`t.deps = ["child:core"]`) and tasks addressed as `project:target:task`.
  Example 31 now runs end-to-end. Tests `BuilderM8Tests` + `KbcLinkTests`; suite **315/315**. Limits:
  `t.lib` success only once a stage-2 library exists; stub field initializers may run before linked
  static init (idempotent constants); library/consumer types with the same simple name conflict.
- **M7 full (2026-11-01, owner request):** std libraries closed. New modules: `kern.events`
  (`event<T>`/`signal`, `+=`/`-=`/`emit`/`len`/`clear`), `kern.compress` (gzip/deflate/brotli,
  `*_file`, `zip_dir`/`unzip`/`zip_list`), `kern.http` (`http.get/post/put/delete/post_json/request`,
  `http_reply`, `http_client` variant A, `http_client.proxy<Api>` variant B with
  `#[get/post/put/patch/delete("{param}")]` and JSON parsing), `kern.threading`
  (`thread/worker/channel/mutex/amutex/rw_lock/atomic/semaphore/shared/conc_list/conc_dict/conc_queue`;
  shared memory through `Interpreter.Fork`), `kern.tasks` (`all/any/race/settled/select/timeout/delay/
  run/from_result/from_error/with_cancel/retry/yield_now`, `cancel_token`, `pipe<T>`, `pipe_stream`),
  `kern.parallel` (`map/each/for_range/reduce`, `pool`), `kern.test.mock` (proxy objects over abstract
  `@type`s with `returns/returns_for/fail/handle/calls*`/`verify*`/`reset_calls`) and
  `kern.reflection`/members of a `type` value (`name/fields/has_attribute/attribute/get_method/create/get`,
  `reflect.define_type/types_with_attribute/type_of`; compile-time `field_names/attribute_names/
  has_attribute`). Language fixes needed on the way: async calls now spawn a coroutine and return a
  pending `task<T>` (makes combinators/timeouts/`async loop` real), `async_iter<T>` lowering (also for
  native parents like `pipe_stream<T>`), first-class top-level functions, local-function hoisting only
  when used before the declaration (else it sees earlier block variables), postfix `!` non-nil assert,
  `panic`/`exit` typed `never`, proxy dispatch (`MemberFlags.Abstract` + `IKProxyHandler` on
  `KObject.Native`). Tests `Compress/Events/Http/Threading/Tasks/Mock/ReflectionModuleTests` (+23 facts,
  suite **315/315** with the new goldens for 07/14/22/29/30); examples clean **22/31** (added 07, 11, 14, 16, 17, 22, 24, 29, 30); M7 acceptance
  examples 07, 09, 12, 14, 18, 22, 23, 29, 30 all run end-to-end. Reflection's dynamic builder is
  intentionally minimal (no generic params); `kern.db.*`/`kern.ui`/`kern.ffi`/`kern.di`/`kern.backend`
  stay stage-2; `kern.macro` data types belong to M9.
- **M6 full (2026-11-01, owner request):** native binding surface completed. `collection<T>` is a real
  native protocol over `list/array/dict/str/set/queue/stack/observable` (`len`, `is_empty`, `contains`,
  `to_list`; iteration lowers to `to_list`; upcasts from every container; `in` works); `observable<T>`
  (`add/remove/clear/on_change`, callbacks run synchronously); native inheritance derived from the C#
  hierarchy (`streamwriter/streamreader -> stream`, `is` and upcast preserve the runtime handle type);
  `[KernTypeArgs]` factories return their container (`set<T>()`, `observable<T>()`) without a hint;
  `kern.text` (`len/upper/lower/trim*/contains/starts_with/ends_with/replace/repeat/split/lines/join/
  chars/from_chars/parse_i32/i64/f64/pad_left/right`); `kern.numerics` (`decimal`, `bigint` with
  arithmetic/comparison/parse); `kern.io readln`, `kern.math` and `kern.core` prelude are complete.
  Example 23 runs end-to-end. Suite **272/272**; examples clean **14/31** (01–06, 08–12, 18, 21, 23).
- **M4/M7/M8/M11/M12 wave (2026-11-01, owner request "finish M1–M9, M11, M12"):** `.kbc` now carries
  `PropertyDef` (owner type, accessor/backing indices, attributes; round-trip + disassembler), `TypeSigMap`
  keeps union/function/parameter signatures, `TypeFactory` resolves every builtin generic name
  (`set/queue/stack/collection/iter/async_iter/…`). New `ConstantFolder` (`-O1`) and `PeepholeOptimizer`
  (`-O2`: `Not;JmpIf`→`JmpIfNot`, jump threading, jump-to-next, load+Pop, unreachable code, target/line remap);
  CLI accepts `-O0..-O2`, `--time`, `-p profile`. Std: `kern.json` (incl. `from_str<T>` via reified
  `[KernTypeArgs]` + a new `[KernReturn]` override), `kern.env`, `file.*`, `kern.path`, `kern.csv`,
  `kern.yaml`, `kern.xml`, `kern.crypto`, `kern.uuid`, `regex_match`/`find_match`. `kernc run|check` honour
  `build.kern`; `kernc tasks|do`, `kernc fmt` (tabs/CRLF/trailing whitespace, token-verified),
  `kernc repl` (declarations + state replay). Examples clean: **13/31** (01–06, 08, 09, 10, 11, 12, 18, 21),
  all of them run end-to-end; goldens for 01,02,03,05,06,08,10,11,12,21 (04 parked on Q25).
  Compiler fixes found on the way: generic parent ctor resolution (`[Base<T>]`), `result<T,E>` native types
  are the `Ok/Err` union (pattern matching works), `error`/`ok` are binding names in value patterns,
  `match` narrows `T?` after a `nil` arm, void loop bodies in expression position, single-statement loop
  bodies that are assignments, `KMarshal` typed wrappers (`KList<T>`/`KDict<K,V>`/`KArray<T>`).
  Suite **267/267**; style clean. Still open (honest): M6 collection adapters/native instance APIs beyond
  handles, real threading/tasks/channels (`kern.threading`, `kern.tasks`, `kern.events`, `observable<T>`,
  `async_iter<T>`), remaining M7 modules (http/web/db/mocks/di/log/cli/config/ansi/process/net/toml/ini/compress),
  M8 hash-skip/`exe`/library discovery, M9 runtime reflection + macros, M12 goldens for the rest, M10/M14 untouched.
- **`kern.regex` (2026-11-01, libraries):** native type `regex` + module `kern.regex`, no VM/`.kbc` change. `regex(pattern[, flags "imsx"])` (invalid pattern/flag → `KernPanic` по-русски), `try_new(pattern[, flags]) -> regex?` (`nil`), members `is_match -> bool`, `find -> str?`, `find_all -> list<str>`, `replace -> str`, `split -> list<str>`, properties `pattern`/`options`. Two binding fixes: a native type name without constructors no longer shadows a same-named factory (`BindCall` → module function), and `NativeCatalog.MapReturn` reads nullable-reference annotations so native `string?`/`T?` signatures become `str?`/`T?` (`kern.io` `read_line` is now `str?` too). Tests `RegexModuleTests` (8 facts, suite **178/178**); `x"…"`/`fx"…"` lowering and the `match` result type remain open; `examples/` untouched (01–06, 08, 10 `kernc check` clean).
- **`str` numeric parsing + `dict.get_or` (2026-11-01, libraries):** native-only members on builtin types, no VM/`.kbc` change. `str.to_i32/to_i64/to_f64 -> i32?/i64?/f64?` (invariant; nil on failure, integer overflow, non-finite `f64`), `str.to_bool -> bool?` (exactly `"true"`/`"false"`, ordinal); `dict<K,V>.get_or(key, fallback) -> V` returns the value or the fallback without inserting (`BuiltinMemberSignatures` substitutes `V`). Tests `StdStringDictTests` (6 facts), suite **169/169**. `kernc check examples/07_async_errors` no longer reports `to_i32`; `09_collections_json` no longer reports `get_or` (stage-2 blockers remain).
- **`queue<T>`/`stack<T>` native generics (2026-11-01):** same mechanism as `set<T>`; FIFO `enqueue/dequeue/peek` and LIFO `push/pop/peek` plus `clear/len/is_empty/to_list`, with `T` substituted in parameters and results and Russian panics on empty `dequeue`/`pop`/`peek`. `NativeCatalog` now derives the native self type from `GenericArity` (previously only the `list/array/set/dict` name table got `<T>`), so future native generics need no extra table entry. Tests `QueueStackTests` (8 facts, suite **196/196**); example 09 lost `queue`/`stack`, first remaining errors are `json`/`env`/`file`; examples 01–06, 08, 10, 21 check clean; style clean.
- **`kern.time` + native statics/operators (2026-11-01):** `duration`/`datetime`/`stopwatch`/`time.*`; `[KernStatic]` type members, native operators, qualified native module calls (`time.sleep`), `KNativeBox` unwrapping. Tests `TimeModuleTests` (8, suite **204/204**); **example 18 checks and runs**. Native parameter defaults unsupported (pass all args).
- **`set<T>` native generic (2026-11-01):** first generic native type (`GenericArity`, generic symbol registration, `[KernCtor]` factory, targetless constructor hint, member `T` substitution, `in` via `contains`). Tests `SetTests` (6 facts, suite **188/188**); example 09 `set` errors gone, next blockers `queue`/`stack`/`json`/`env`. `queue<T>`/`stack<T>` next.
- **Regex literals + stream types (2026-11-01):** `x"…"`/`fx"…"` lower to `regex(pattern)` (raw pattern / interpolation), tests `RegexLiteralTests` (4); native `stream`/`streamwriter`/`streamreader` symbols registered, `object`-bridge members visible via a native-receiver wildcard. **Example 21 now checks and runs** (9/31 clean). Suite **182/182**.
- **Std batch 1 (2026-11-01):** `str.to_i32/to_i64/to_f64/to_bool` (nullable), `dict.get_or`, `dict.keys`/`values` as properties (and methods). Suite **170/170**; example 07 `to_i32` error gone, example 09 line 13 (`stock.keys`) gone; remaining blockers are `async_iter`/`await` and `set/queue/stack/json/env`.
- **Polymorphic extension receivers + generic constraints (2026-11-01):** `fun list<T>.first_or(T) -> T`, `T Box<T>.value`, generic extension operators work (pattern receiver matching + implicit generic params); `ctor()` enforced, class constraints via upcast; generic union aliases (`Option<i32>`) substitute/nest/import, `Some(v)` patterns match (runtime `NewObjectGeneric` for generic construction). Tests `GenericExtensionTests` (6) + `GenericConstraintsTests` (8), suite **163/163**. `ctor(args)` argument matching remains open.
- **Index stores + iter<T> loop + expression-bodied ops + `~` members (2026-11-01):** writable built-in `list/array/dict` indexing (`xs[i] = v`, `d[k] = v`, compound; new `ListSet`, negative index, panic out of range; `str`/user `op []` read-only), `iter<T>` protocol loop lowering (`async_iter<T>` gap diagnostic), expression-bodied operators/indexers (same or next line), `~` allowed on operators/properties with existence validation. Tests `IndexAssignmentTests` (7), `IterProtocolTests` (7), `OperatorBodyTests` (2), `OverrideAndDispatchTests` +2 → suite **149/149**; `Binder.Loops.cs` split into `Binder.Iterators.cs`. Example 09 lost its `KRN2106` (index store); remaining errors are library APIs.
- **Super calls + extension audit (2026-11-01):** `$[A].foo()` / `$[A].field` as expressions inside instance members (static parent binding, no dispatch; `KRN2106`/`KRN2103`/`PAR003`); extension audit fixed two parser bugs (`$` newline capture, generic receivers `fun list<i32>.total`) and made `use mod[member]` accept extension member names. Tests `SuperCallTests` (8) + `ExtensionAuditTests` (9), suite **131/131**; spec §2/§8/§10, checklist extension row ✅.
- **Native generic member substitution (2026-11-01, M2 closed):** calls to native members of `list<T>`/`array<T>`/`dict<K,V>` now get the substituted result type instead of the CLR bridge `object`: `first`/`last`/`get`/`remove_at` → `T`, `reverse`/`slice`/`filter` → `list<T>`, `map` → `list<U>`, `dict.get` → `V`, `keys`/`values` → `list<K>`/`list<V>`; `map`/`filter` shape violations are `KRN2102`. Implemented with the `BuiltinMemberSignatures` table; tests `GenericNativeMemberTests` (8 facts, suite **114/114**); `logs/generic_native.kern` prints `1`; examples 01–06, 08, 10 check clean; no VM/`.kbc` change.
- **Q31 float formatting (2026-11-01):** `KValue.FormatFloat` prints `1e-6 <= |x| < 1e15` as fixed shortest round-trip (`0.000001`, `2.5`, `1000000`), outside as scientific (`1E-20`, `1E+20`), `f32` via shortest float (`0.1`, `150`); formats `.2f` unchanged. Tests `FloatFormattingTests` (3 facts, suite **105/105**); spec §3, decision recorded.
- **Q29 + Q30 (2026-11-01):** `~fun` requires an inherited `open fun`/`@fun` with the same name+arity (`KRN2101` otherwise; `open fun` is now kept in `FunctionDeclaration`/`FunctionSymbol.IsOpen`); dispatch now covers property accessors, user operators and `op []` (`Virtual` at the binder call sites, VM unchanged). Tests `OverrideAndDispatchTests` (10 facts, suite **102/102**); spec §2/§8, decisions recorded, checklist inheritance row ✅. Note: expression-bodied operator/indexer members (`op +(...) -> T expr`) are not parsed — block bodies only (separate gap).
- **Async/await end-to-end (2026-11-01, M3/M5):** `async fun f -> T` is `task<T>`; body checked as `T`; calls return a completed `KTask` (`Ret` wraps when `MemberFlags.Async`); `await` only in async, requires `task<T>` → `T` (`KRN2101` otherwise); `await delay(1)` parks/resumes via the scheduler; sequential awaits work; panic inside async surfaces on await; `async main` supported. Parser fixed to parse postfix in the await operand (`await f(x)`, `await xs[0]`); top-level `IsAsync` was missing and is fixed. Tests `AsyncTests` (7 facts, suite **92/92**); spec §13, `CHANGELOG_LANG.md`, checklist, `KNOWN_ISSUES.md` updated. Verified: `30`/`14`/`25`/`9`, `KRN2101` for await outside async and non-task, runtime panic in async. Not implemented: parallel spawning/combinators (library stage).
- **Abstract-member audit + list concatenation (2026-11-01):** concrete `type`s must implement every remaining inherited `@fun` (own method or `$[X].foo` selector; a concrete method of an unrelated parent does not count) — `KRN2101` on the type declaration, `AbstractMemberAuditTests` (8 facts). The `Stack<T>.push` panic was **not** missing generic specialization: `list + list` was bound but `KValueMath.Arithmetic` had no `KList` branch; it now returns a new list, so `examples/06_generics_operators` **runs end-to-end** (exit 0) and its `expected.out` was re-saved in UTF-8. Tests `ListConcatTests` (2 facts); suite **78/78**; style clean; examples 01–06, 08, 10 check clean. Remaining generic limit: static erasure for native generic members (`list<T>.first() -> T`) — recorded in `KNOWN_ISSUES`.
- **Diamond inheritance A3b (2026-11-01, M3):** one shared ancestor. `KObject` tracks constructed types (`MarkConstructed`/`IsConstructed`) and the new append-only `CallBase` opcode skips a repeated constructor of the same type; base-constructor calls use it. Layout is topological without duplicates; a member reached by two paths from the same symbol is not a conflict. Verified: `logs/diamond.kern` (ctor once → `1`, `name` → `a`, `is A`/`is B` true), `logs/diamond_b.kern` (`$[B].name` → `a`), `logs/diamond_indirect.kern` (`C[B1, B2]`, both `A` → `a`, `is A` true); suite **68/68**; examples 01–05, 08, 10 clean; example 06 unchanged (`A: 1`/`a`, then known `Stack<T>` panic).
- **Multiple inheritance A3a (2026-11-01, M3):** `type C()[A, B]` — all direct parents' instance members are visible; conflicts resolved by `$[A].foo(...)` / `$[A].name` selectors (static call to the parent implementation, not an override); without a selector `KRN2103` for fields/properties and `KRN1402` for calls. All parent constructors run in declaration order (`[A(x), B(y)]`) before child initializers; upcast and `is` work for every parent. Class layout now uses module-wide field slots with `$slotN` padding marked `MemberFlags.Padding` (formatting skips it), so parent methods keep their slots in any child. Diamonds are staged with a temporary `KRN2101`. Tests `MultipleInheritanceTests` (6 facts, suite 67/67); spec §2, `CHANGELOG_LANG.md`, checklist row updated. Verified: `logs/multi.kern` → `A: 1`/`a`/`a`/`true`, `logs/multi_ctor.kern` → `n`/`t`, ambiguity → `KRN2103`, diamond → `KRN2101`; example 06 prints `A: 1`/`a` before the known `Stack<T>` panic.
- **Loop labels (2026-11-01, M1):** `loop@name` on every loop form (iteration, condition, infinite, do-while, `async loop`, loop-expression); `stop name` / `next name` target the nearest enclosing labelled loop, without a label the nearest loop. Duplicate label in a function, unknown label and `stop`/`next` outside a loop report `KRN2106`. `next label` uses the target iteration loop's increment; `stop`/`next` with a label dispose `use` frames up to and including the target loop body (this also fixed the old bug where `stop` inside a loop-expression did not dispose its own frame). New `Stack<LoopContext>` in the binder, `DisposeFrameIndex` per codegen loop context. Tests `LoopLabelTests` (10 facts, suite 61/61); spec §3/§14, `CHANGELOG_LANG.md`, checklist row updated. `async loop` labels are parsed but async loop binding is still `KRN2109` (M5).
- **Numeric exponents (2026-11-01, M1):** `1e3`, `1e-6`, `1.5e+3`, `2E10`, `_` in mantissa/exponent (`1_000e-3`), suffix keeps `f32`/`f64`; malformed forms (`1e`, `1e+`, `1.5e-x`, `1e_`) report `LEX005`. `Lexer.ReadNumber` only; binder path already parsed the exponent text. Tests `NumericLiteralTests` (suite 51/51); spec §3 and `docs/M1_M3_CHECKLIST.md` updated, `KNOWN_ISSUES` entry removed. Float printing still uses round-trip (`1E-06`) — filed as Q31.
- **Virtual dispatch for class instance methods (2026-11-01, M3 slice A2):** `@fun`/`~fun` now dispatch by the runtime receiver type. New append-only `CallVirtual` opcode (same operands as `Call`, no `.kbc` bump); `Call` and `CallVirtual` share one frame-setup helper (`Interpreter.Dispatch.cs`), so the depth guard, `unit!` construction windows and `Ret` balance cannot diverge. The VM finds the nearest override by name/arity in `TypeDef.Methods`, then walks `TypeDef.Parents`, and falls back to the static target. Binder sets `BoundCallExpression.Virtual` only for non-static, non-native instance methods of a class receiver; `unit`/`unit!` methods, constructors, natives and extensions stay `Call`. `examples/06_generics_operators` now prints `площадь 3.14` / `площадь 4.00`; its `Stack<T>.push` panic is the unrelated generic-specialization gap. Verified: `logs/virtual_dispatch.kern`, examples 01-05, 08, 10 check clean, suite **45/45**, style clean. Tests: `VirtualDispatchTests` (4 facts). No `base.`-style super call yet.
- **Green baseline (verified 2026-10-31, new regime):** `dotnet build Kern.slnx` 0 errors · `dotnet test` **1/1** (fresh suite: only `SmokeTests`, the old suite is archived) · `node tools/check-style.mjs` clean (logs: `logs/build.log`, `logs/test.log`, `logs/style.log`).
- **Working regime 2026-10-31 (owner):** finish M1–M3 completely; the previous 1144-test suite is moved to `archive/legacy-tests/` (not built/run, kept as reference) and a fresh `src/Kern.Tests` starts with one smoke test; tests are written **only after a batch of five implemented functions**; subagents work in parallel on disjoint files (`docs/M1_M3_PLAN.md`). Batch 0 (already done) = iteration loop, swap/multi-assignment, `?.`, constant literal conversions, `f"…"`/`?:`; example 01 runs end-to-end.
- **B1 bitwise operators (2026-10-27, owner batch item 1):** `& | ^ ~ << >>` plus `&= |= ^= <<= >>=`, integers only (`bool & bool` stays `KRN2101`; `bool` keeps `&&`/`||`/`!`). `& | ^` widen to a common integer type; shifts keep the **left** operand type and accept any integer count without converting it; `~` keeps its type. Lexer is longest-first; the parser precedence table matches C# exactly (`||` < `&&` < `|` < `^` < `&` < equality < relational/`is`/`in` < shifts < additive < multiplicative < `**`). `>>` still closes nested generics: the **type** parser splits the token into two `>` (`SplitClosingAngle`), expression parsing never does, and the generic-depth lookaheads count `>>` as −2. Opcodes `BitAnd BitOr BitXor BitNot Shl Shr` appended (no `.kbc` bump); VM masks the count (`&31` for 8/16/32-bit, `&63` for 64-bit), `>>` arithmetic for signed / logical for unsigned, `1 << 31` wraps. Two real bugs found by the test sessions and fixed: mixed-kind shift counts panicked in `KValueMath.Bitwise` (same-kind check now only for `& | ^`), and `CodeGenerator.EmitLiteral` crashed with `OverflowException` on legal `u64` literals above `long.MaxValue` (`0xFFFF_FFFF_FFFF_FFFF` now emits as `ulong`). Tests: `BitwiseParserTests` (8), `TypeSyntaxTests` (+3), `BinderTests` (+8), `BitwiseTests` (9, incl. u64 max and FNV loop). Spec §3 + `CHANGELOG_LANG.md`.
- **B2 discarded `result`/`task` warning (2026-10-27, owner batch item 3):** new warning `KRN2305` when an expression statement drops a `result<T, E>` or `task<T>` value; `_ = expr` is the explicit opt-out (`Binder.Discards.cs`: `_` is not a variable, cannot be read, only `=` is allowed, `_ += 1` is `KRN2106`), and `BoundDiscardStatement` emits the value + `Pop`. `BindBlock`/`BindStatement`/`BindExpressionStatement` carry a `consumeValue` flag so used values (returned, assigned, passed, non-void body tail, loop tail, `if`/`match` arm) never warn; `if` without `else` is checked through its then-branch so `if cond { f() }` warns exactly once. Tests: `DiscardWarningTests` (14, incl. exact warning counts and the `_ =` side-effect path). Spec §11 + `CHANGELOG_LANG.md`. Note: `result`/`task` still have no runtime representation (`Ok`/`Err` constructors absent), so the end-to-end discard test uses an `i32` value; the discard path is type-agnostic.
- **M3-E `match` coverage diagnostics (2026-10-27, Q12):** new `Binder.MatchCoverage.cs` runs after the arms are bound and adds `KRN2110` non-exhaustive (`Warn`) and `KRN2111` unreachable arm (`Warn`) on the match/arm span; coverage skips targetless matches, `never`/error subjects and matches with an unguarded `_`/binding, and knows `bool` (needs `true`+`false`), unions (every variant, symbol comparison for generics) and `T?` (`nil` + `T`); guarded arms never cover, and unreachable arms are those after an unguarded catch-all or repeating an earlier unguarded literal/type/`nil`. `Binder.Patterns.cs` now reports `KRN2112` (literal/`nil`/type mismatch), `KRN2113` (constructor/structural on a non-unit, unknown or duplicate member, positional arity) and `KRN2114` (rest in structural, ranges, unsupported forms); `KRN2102`/`KRN2109` stay for non-pattern cases. Tests: `MatchCoverageTests` (17), `BinderMatchTests` updated, one `BinderFlowTests` expectation retargeted. Spec §11 + `CHANGELOG_LANG.md`.
- **B3a list literals end-to-end (2026-10-27, owner batch item 7, first half):** untyped `[1, 2, 3]` now binds and runs: `BoundCollectionLiteral` (one ordered item list with a spread flag) in `Semantics/Bound/BoundCollectionLiteral.cs`; `Binder.Collections.cs` unifies elements (numeric widening inside one family only, exact match otherwise, nested literals recursively, spread requires `list`/`array` and copies, empty `[]` -> `KRN2102`, typed/dict forms still `KRN2109`); `CodeGenerator.Collections.cs` emits the `NewList` byte-count path, or `NewList 0` plus the new `ListAppend`/`ListAppendRange` opcodes for spread and literals over 255 elements (no `.kbc` bump); expected-type hints are wired for local initializers, assignments and `ret` (`BindExpression` gained an optional hint). Tests: `ListLiteralTests` (16 - values, spread copy semantics, nested literals, `list<i64>`/`list<f64>` hints, mixed-family error, non-collection spread, nested mismatch, empty `[]`). Spec 3 + `CHANGELOG_LANG.md`. Left for later: Q21 (empty `[]` with a known expected type) and native generic members binding as `object`.
- **Owner batch 2026-10-27 (approved, in progress):** eight language-polish items recorded in `DECISIONS_NEEDED.md` ("Decided — owner additions") and scheduled as B1–B9 in `docs/ROADMAP.md`: B1 bitwise operators, B2 discarded `result`/`task` (`KRN2305`, `_ =` opt-out), B3 collection literals end-to-end (recon shows literals are parse-only today, so B3 is split into B3a untyped `list`/spread and B3b typed `<T>[…]` with `array`/`dict` kind from the expected type), B4 match ranges/or/list patterns, B5 indexer `op []`, B6 `hash`/`compare` protocols (structural defaults for `unit`, hashable dict keys), B7 attribute catalog (`#[deprecated]`, `#[must_use]`, `#[inline]`, unknown-attribute `KRN2307`, `#[cfg]`/`#[test]` documented), B8 built-in derives before macros, B9 `lazy<T>` as a std/library type (no keyword). **Done: B1, B2 (2026-10-27).**
- **M3-D4 nested `unit` stores (2026-10-27, Q13):** writes through a member chain (`o.inner.x = 5`, `T.cache.x = 5`, `$.inner.x = 5`) bind to `BoundChainStore` (`Semantics/Binding/Binder.StoreTargets.cs`, `Semantics/Bound/BoundStore.cs`): the root must be a place, every intermediate `unit` link is copied out and written back outward (field, static, unit local, `$`, property setter), class links mutate in place, and every receiver evaluates exactly once. Get-only and `init`-only links outside construction plus `unit!` anywhere in the path report `KRN2105`; a temporary `unit` root or temporary single-link receiver reports `KRN2106`; compound assignments read the current value through `BoundStoreCurrentExpression`. Codegen in `CodeGenerator.FieldStores.cs` (root load → per-link `Dup`/`CopyUnit` → final `Dup` + value + store → reverse write-back); static `unit` reads now copy according to Q15a2. Tests: `NestedStoreBindingTests` (11), `NestedUnitStoreTests` (8, end-to-end), `ChainStoreCodegenTests` (4: exact op sequence, compound, three levels, set-only final property; each round-trips through `.kbc` and runs). Spec §9/§8 + `CHANGELOG_LANG.md`. Reviewer caught the initial stack imbalance (missing `Dup` at the final link, extra `Pop` after `StoreLocal`, bogus set-only rejection) before it shipped; the fix session closed it and the op-sequence tests pin it.
- **Owner message 2026-10-27 (recorded, NOT implemented by the owner's own "пока не делать"):** (a) async functions return `task<T>` the way C# async methods return `Task<T>` - the exact mapping still needs one confirmation, because the message says "task(task<T>)" (**Q20**); (b) the `$` receiver has a single member spelling `$field`, the long form `$.field` is an error (**Q19**) - spec §1 line 34 currently documents both forms, so that sentence, its samples and `CHANGELOG_LANG.md` change when it lands (examples and tests already use `$field` only); (c) the owner wants an examples refresh (`type`, inheritance, multiple inheritance; fix the existing examples and report which, add new ones) - recorded in `DECISIONS_NEEDED.md` under "Deferred work".
- **M3-D3b static fields, part 1 (2026-10-27):** `#` static fields and static auto-property backing fields now get module-wide slots in `KbcModule.FieldPool` (`MemberFlags.Static`, `Slot` = pool index; `_staticSlots` lives in `CodeGenerator.StaticFields.cs` after the file-size split) and reads/writes emit `LoadStatic`/`StoreStatic` with no receiver. `Type.field` works from anywhere, a bare `field` resolves inside the owning type's members with locals/parameters shadowing it, and the wrong directions (`obj.staticField`, `$staticField`, `Type.instanceField`) report `KRN2103`; writing a `!` static constant reports `KRN2105`. Tests: `StaticFieldTests` (13, runtime values incl. shared slot, distinct slots, shadowing, `unit` static, static auto-property) and `StaticMethodCallTests` (9). **Static method calls are now bound:** `read()` unqualified inside the owning type and `T.read(...)` produce a targetless `BoundCallExpression` (new `Binder.Calls.cs` `BindTargetlessCall`, shared with module/builtin calls), overloads share one candidate set, and `obj.staticMethod()` / `$staticMethod()` / `T.instanceMethod()` report `KRN2103`.
- **M3-D3b static initializers, part 2 (2026-10-27):** `.kbc` is now **version 2** with a `StaticInit` function index (default -1) written right after `EntryPoint`, validated and disassembled (`.static-init N`). The interpreter runs it exactly once per shared module state before any `Run`, across `Fork()`s, without re-entry and without retry after a panic (the cached exception is rethrown). Compiler: per-type initializer bodies are bound from static field/property initializers in declaration order (same span-sort as instance initializers), the module `<static-init>` calls them in type-declaration order, codegen names per-type functions `Type.<static-init>` and sets `_module.StaticInit`. `!` statics are writable only inside their own type's static initializer; `init` and `$` stay forbidden there. `ReportUnsupportedStaticInitializers`/`KRN2109` for statics is gone. Tests: `StaticInitializerTests` (13), `StaticInitTests` (8 VM), bytecode round-trip/validator/disassembler updates. Spec §8 + `CHANGELOG_LANG.md` updated. Reviewer follow-ups landed too: `BindStaticInitializer` now saves/restores every binder field it touches (incl. `_returnType`), an empty module `<static-init>` is guarded, and the `!`-static gate compares the field's **declaring** type (`FieldSymbol.Owner` was added) so a future derived type cannot write an inherited constant; 3 extra tests (`KRN2105` cross-type, `KRN2106` for `$`, and the reversed-declaration `none` panic).
- **M3-D3a `init` write contexts (2026-10-27, Q15b):** new `Binder.InitWrites.cs`; `_constructionType` marks the type being constructed, set only for instance ctors and while binding instance initializers, reset per function, so accessors/lambdas/local functions never inherit it. Auto `init` property -> backing-field store (compound assignments included, they cannot bypass the rule); body `init` accessor -> accessor call with the implicit `value` parameter. Violations report `KRN2105` (existing "assignment not allowed" family; no new code invented). `unit!` types: `init` is writable during construction (`set` stays forbidden) - spec §9 line 557 forbids changes only **after** creation. `DeclarationCollector` gives `init` the same implicit `value` param as `set`. Spec §8 write rules + `CHANGELOG_LANG.md` updated. Tests: `InitAccessorTests` (19).
- **VM companion: per-object construction window (2026-10-27):** `KObject` gained `_constructionDepth` + `BeginConstruction/EndConstruction`; `SetField` rejects `unit!` writes while the depth is 0. The interpreter opens the window after the `MaxCallDepth` guards on `Call` of an immutable-unit instance ctor, records the opened object on the caller `Frame` (`Frame.Construction`), closes exactly that window on `Ret`, and closes every still-open window when a panic/await failure/cancellation unwinds frames (`CloseConstructionWindows`, `Pump`/`Resume` Failed|Canceled paths). Unbalanced `EndConstruction` panics loudly instead of clamping to 0; the invariant ("any future path that constructs an immutable unit outside `Call`, or leaves a ctor without `Ret`, must close the window") is documented next to the code. Tests: `ImmutableUnitConstructionTests` (12, includes mutation-verified window-open/close and panic/await paths).
- **Batch 1 of the owner decisions (2026-10-27):** Q16 `KRN2191` - constructor chains with no path to a root are rejected at bind time, exactly one diagnostic per cyclic SCC, representative = the type's last-declared ctor, span = its `: $(...)` chain (Tarjan over `Members.Constructors`, roots found by reverse BFS); spec §8 line 829 + `CHANGELOG_LANG.md`. Q2 added `ShortCircuitTests` (8) which observe `&&`/`||` short-circuiting through a real `KernPanic` RHS instead of only the resulting value. Q9/Q3/Q8 audits: code already matched the decisions (`nil` only for `T?`, function types identity-only, lifted conversions allowed) - the deliverable is the pinning tests.
- **Review hardening (2026-10-26):** reviewer passes on both M3-D slices found and fixed a real bug (primary-ctor field copies were emitted *after* initializers, so `$.x` in an initializer panicked with `none * i32`), a missing `EmitCopyIfUnit` on the prologue store, a silent `continue` on a missing field slot, and a fragile flow snapshot; tests now decode bytecode via `OpCodeInfo` instead of scanning raw `int[]`, pin `KRN2190` per offender with span equality, and a `Debug.Assert` guards «цепочка ⇒ нет инициализаторов». Open question Q16 (cycle diagnostic code) added; `docs/KNOWN_ISSUES.md` updated.
- **M3-D ctor chains (2026-10-26, slice D2):** `: $(...)` is bound in the current ctor's parameter scope and resolved by normal overload resolution over the type's other constructors (`KRN1401`/`KRN1402` on failure; chaining to itself is rejected). A secondary ctor of a type with a primary ctor must chain, otherwise `KRN2190`; a primary ctor carrying a chain is rejected (`KRN2106`). The bound chain (`BoundFunction.Chain`) suppresses only the initializer step (field/parent initializers, spec line 829), so codegen emits `LoadLocal 0, <args>, Call target, argc+1, Pop, <own $param stores>, body`; initializers run only in the chain root. Tests: `ConstructorChainTests` (6), `BinderConstructorTests` (5). Chain cycles are now rejected with `KRN2191` (Q16, batch 1).
- **M3-D instance initializers (2026-10-26):** field and auto-property initializers are bound (`Binder.Initializers.cs`, `BoundFunction.Initializers`) and emitted in the ctor prologue in spec §8 order (line 827): primary-ctor parameter field copies → declaration-ordered initializers → explicit `ctor(... $name)` copies → body; auto-property initializers write the backing-field slot directly. `$`-parameter stores copy mutable `unit` (`CopyUnit`), missing slots report `KRN2201`, each initializer records its own line, and the binder binds initializers in a cloned flow state restored in `finally`. Types without a ctor reuse the collector's synthesised parameterless ctor, so `T()` runs the initializers (spec line 828). Static initializers were silently dropped and now report `KRN2109` once per type (no `<static-init>` codegen yet). Tests: `InitializerCodegenTests` (10), 2 binder tests in `BinderMemberTests`, 1 line-table test.
- **M4 line tables (2026-10-26):** new `Kern.Core.Text.SourceText` (offset → line/column, `\n`/`\r\n`/`\r`) and `CodeGenerator.Generate(bound, SourceText?)` now fills `FunctionDef.LineTable`/`SourceFile` sparsely at statement boundaries (strictly increasing offset, no repeated line). Panics therefore report `файл:строка` through the existing VM `LineAt` path. Only statement starts are recorded, so an expression-bodied accessor keeps an empty table (reports `смещение`). Tests: `SourceTextTests`, `LineTableCodegenTests` (incl. end-to-end panic frame).
- **M3-B flow analysis done:** definite assignment of locals (nullable locals read as `none` until written), smart casts for `T?`/union after `if x`, `x != nil`, `x == nil`/early return, `is`/`!is`, short-circuit `&&`/`||` operands, match guards and loop conditions; `never` divergence (`ret`, `panic`, `stop`, `next`, infinite loop) and the `KRN2304` unreachable-code warning emitted once per region. `none` now binds as the internal state for `x == none`/`x != none` while staying non-assignable. Tests: `BinderFlowTests`, plus codegen coverage for nil/`none`/truthiness/early return/`is`/short-circuit `&&`.
- **Round 27 absorbed (2026-10-26):** spec «Раунд 27», `CHANGELOG_LANG.md`, `DECISIONS.md` §J and M14 in `docs/ROADMAP.md` cover tail recursion, `with`, loop labels, generators/`seq<T>`, `is` patterns, generic sums, `result` labels, `span`/frozen/data structures, new `kern.*` modules, nesting limits, `///`/doctest/`kernc doc`, wasm/new/watch. Only the first-line shebang, numeric separators and `none` flow state are implemented so far; the rest is documentation-only and scheduled as M14.
- **M3-E `match` (basic, end-to-end):** binder + codegen for literal/wildcard/bool/binding/nil/type/constructor/structural patterns, guards and targetless arms. The subject is evaluated once; `MatchFail` panics in Russian when no arm matches. Tests: `BinderMatchTests`, `BinderLiteralTests`, `CodeGeneratorTests`.
- **String/char literals decoded in the binder** (`Lexing/StringLiteralText.cs`): normal escapes, `r` raw, `v` verbatim, triple quotes; pattern literals use the same decoder. `f`/`x` prefixes still report `KRN2101` until the interpolation/regex slices.
- **File-size style rule:** match emission lives in `CodeGenerator.Match.cs`, the VM loop in `Interpreter.RunLoop.cs`; both originals are under 800 lines.
- **M2 closed; M3-A/B/C done; M3-D members partial (properties/field initializers done; inheritance open; ctor chains done); M4/M5 slices moving.**
- **Owner questions:** Q1–Q16 answered (2026-10-26/27; see the `Decided` block in `DECISIONS_NEEDED.md`). Two new questions are open and both are non-blocking: **Q17** (`unit!` field stores inside their own ctor are rejected, so a hand-written `init` accessor body on a `unit!` field cannot compile) and **Q18** (`!` required fields are never checked). Language-visible answers (Q7, Q9, Q11, Q13, Q15) still owe their spec text in the implementing slice; Q7, Q9, Q11 and Q13 are now done.
- **B4a1 range patterns (2026-10-27, owner batch item 2, first part):** `1..=5` (inclusive), `1..5` (exclusive) and `'a'..='z'`/`'a'..'z'` for `char`. `BoundRangePattern` in `BoundMatch.cs`; `BindRangePattern` in `Binder.Patterns.cs` validates literal bounds against the subject (non-literal or `f64`/`str` -> `KRN2114`, wrong bound type -> `KRN2112`, reversed/empty -> `KRN2113`); `CodeGenerator.Match.cs` stores the subject once in a temp local and tests `>= start` plus `<= end`/`< end` with the existing comparison opcodes (no new opcodes). Range arms never count as coverage, so an uncovered match still reports `KRN2110`. Tests: `MatchRangeTests` (4: inclusive, exclusive, char, binder codes) plus updated `BinderMatchTests`/`MatchCoverageTests` range expectations. Spec 11 + `CHANGELOG_LANG.md`.
- **B4a2 or-patterns (2026-10-27, owner batch item 2, second part):** `p1 | p2` in one arm via `OrPattern`/`BoundOrPattern`; the parser consumes `|` only at arm top (guards and bodies keep bitwise OR from B1). Any matching alternative selects the arm, guards/bodies cover the whole arm; coverage counts alternatives individually (`true | false` exhausts `bool`, `nil | T` follows `T?`) and a `_` alternative makes the arm catch-all (following arms get `KRN2111`, `MatchFallsThrough` updated). Bindings inside an or-pattern are not supported yet and report `KRN2114`. Codegen stores the subject once in a temp slot and tests alternatives sequentially with existing jumps - exactly one bool, no new opcodes. Tests: `MatchOrPatternTests` (5: literals, chars, range+literal, coverage/catch-all, binding rejected). Spec 11 + `CHANGELOG_LANG.md`.
- **B4b1 fixed-length list patterns (2026-10-27, owner batch item 2, third part):** `[p1, p2]` matches `list<T>`/`array<T>` of exactly that length and `[]` matches an empty collection; element patterns (literal, range, `nil`, `_`, binding, type/constructor) are tested in order with short-circuit jumps, so no out-of-range read is possible; a non-list subject is `KRN2112` and `..rest`/`..` inside a list pattern is `KRN2114`. New `ListPattern`/`BoundListPattern`; two new opcodes `ListLen`/`ListGet` (appended, no `.kbc` bump) read both `list` and `array`; list patterns never exhaust a match. Tests: `MatchListPatternTests` (4: length+bindings incl. `array`, empty `[]`, literal/wildcard/range elements, diagnostics). Spec 11 + `CHANGELOG_LANG.md`.
- **B4b2 rest patterns (2026-10-27, owner batch item 2, final part):** one `..`/`..name` per list pattern in any position (`[a, ..rest]`, `[first, ..]`, `[..]`, `[a, .., z]`, `[a, ..rest, z]`). Without a rest the length must match exactly, with a rest it must be at least the number of items around it; `..` ignores the remainder and `..name` binds it as a fresh `list<T>` copy for both `list<T>` and `array<T>`; a second rest is `KRN2113`. New `ListSlice` opcode (appended, no `.kbc` bump) implements the copy. In constructor/structural patterns an unnamed `..` must be last and accepts the remaining fields (wrong position or `..name` -> `KRN2114`, two rests -> `KRN2113`). Tests: `MatchListPatternTests` grew to 8 (trailing `..`, named rest copy, middle rest with items on both sides, structural rest + bad forms). Spec 11 + `CHANGELOG_LANG.md`.
- **B3b1 typed collection literals (2026-10-27, owner batch item 7, second part):** `<T>[1, 2, 3]` fixes the element type and builds `list<T>` by default; when the expected type is exactly `array<T>` the same literal builds `array<T>` (`array<i32> a = <i32>[1, 2, 3]`), including as a function's final expression (return-type hint threaded through `BindBlock`). `<T>[]` is a valid empty collection; bare `[]` still reports `KRN2102` (Q21 open). No implicit `list -> array`; spread is list-only, so an array literal with spread is `KRN2101`. `CollectionHintMismatch` maps literal/hint mismatches to `KRN2101`; emission picks `NewArray` vs `NewList` from the literal type. Spec 3 + `CHANGELOG_LANG.md`; the legacy `array<i32>[...]` prefix syntax is replaced by the approved form. Tests: `ListLiteralTests` +5 (typed list, array hint, `match` over the array, empty typed/untyped, three mismatches).
- **B3b2 dict literals (2026-10-27, owner batch item 7, final part):** untyped `["a": 1, "b": 2]` infers `dict<str, i32>` (keys and values unify separately, family-only numeric widening), typed `<str: i32>["a": 1]` fixes both types, `<str: i32>[]` is an empty dict, and an expected `dict<K, V>` widens keys/values within a family. `BoundDictionaryLiteral`/`BoundCollectionEntry`; `BindDictionaryLiteral` plus the typed path in `BindTypedCollectionLiteral`; new `DictSet` opcode (appended, no `.kbc` bump) and `EmitDictionaryLiteral` (`NewDict` + key/value + `DictSet`). A dict literal in list/array context is `KRN2101`; a repeated key keeps the last write (Q22 open). Tests: `DictLiteralTests` (5). Spec 3 + `CHANGELOG_LANG.md`; **B3 is now fully closed**.
- **B5a user-defined indexer (2026-10-27, owner batch item 4, first part):** `op [](i32 i) -> i32 { … }` in `unit`/`unit!`/`type` is called by `x[i]`/`x[a, b]` (read-only). The parser accepts `[]` as the operator symbol; `Binder.Indexers.cs` matches arity and converts arguments, missing indexer/arity/`-> R` are `KRN2101`, argument conversion is `KRN2102`. Operator bodies now become `BoundFunction`s and are emitted; `x[i]` compiles to the same call as `x.method(i)` with the receiver (no codegen changes). Built-in `list`/`array`/`dict`/`str` indexing and slices remain B5b and report `KRN2101`. Tests: `IndexerTests` (5: one/two-arg, arithmetic, diagnostics incl. built-in and read-only assignment, class receiver). Spec 5 + `CHANGELOG_LANG.md`.
- **B5b1 built-in collection indexing (2026-10-27, owner batch item 4, second part):** `xs[i]` on `list<T>`/`array<T>` returns `T`, `d[k]` on `dict<K, V>` returns `V` (key converted to `K`); exactly one index; a negative index counts from the end; out-of-range/missing key panic. `BoundIndexExpression`; `BindBuiltinIndex` dispatches before the user `op []`; new `DictGet` opcode (appended, no `.kbc` bump); `ListGet` normalises negatives via `NormalizeIndex`, so list-pattern codegen is unchanged. `str[i]` and slices stay `KRN2101` (B5b2). Tests: `BuiltInIndexingTests` (5: list ±, array ±, dict, 3 panics, binder codes). Spec 5 + `CHANGELOG_LANG.md`.
- **B5b2 `str` indexing and slices (2026-10-27, owner batch item 4, final part):** `s[i]` on `str` returns `char` with negative indices from the end and a panic out of range; `xs[start..end]`/`xs[start..=end]` on `list<T>`/`array<T>` returns a new `list<T>` copy (arrays too), and the same form on `str` returns a new `str`; negative bounds count from the end, `..=` includes the end, an invalid range panics. `BoundSliceExpression`, `BindStrIndex`/`BindSlice`; new `StrGet` and `Slice` opcodes (appended, no `.kbc` bump) with a 1-byte inclusive flag validated/disassembled; `NormalizeSlice` handles negatives and inclusive ends. Step in a slice, dict slicing and extra indices are `KRN2101`, non-`i32` bounds `KRN2102`. Open ranges (`xs[..3]`, `xs[1..]`) are parser errors (KNOWN_ISSUES); `str` offsets are UTF-16 units. Tests: `SliceTests` (5). Spec 5 + `CHANGELOG_LANG.md`; **B5 is now fully closed**.
- **B6a unit equality and hashable dict keys (2026-10-27, owner batch item 4, third part):** `==`/`!=` now bind for `unit`/`unit!` (structural field-by-field, nested units recursive) and for `type` (reference identity); different unit types remain `KRN2101`. VM `KValue.Equals/GetHashCode` and `KValueMath.AreEqual` treat unit objects structurally (type + fields, hash consistent), so `dict<Point, str>` finds an entry by a fresh equal key; non-unit refs stay reference-based and cross-kind numeric `==` is unchanged. `dict` literal keys must be hashable (numbers, `bool`, `char`, `str`, classes by identity, units with hashable instance fields); lists/arrays/dicts/functions/tuples/`object` and units containing them are `KRN2101`. Tests: `UnitValueEqualityTests` (5, VM-level) + `EqualityTests` (5, execution/diagnostics). Spec 3/16 + `CHANGELOG_LANG.md`. B6b (`op hash`/`op compare` overrides) waits for Q23.
- **B7 attribute catalog (2026-10-27, owner batch item 6):** known attributes `deprecated`, `must_use`, `inline`, `no_inline`, `cfg`, `test` (`Semantics/Attributes/AttributeCatalog.cs`). `DeclarationCollector.Attributes.cs` walks types/units/functions recursively and warns `KRN2307` (warning) for an unknown name; arguments/arity/targets are not validated. `Binder.Attributes.cs` warns `KRN2306` at every deprecated function call (targetless and member) and deprecated type construction; `WarnDiscardedValue` now also reports `KRN2305` for a discarded `#[must_use]` function/type value (result/task first, exactly one diagnostic; `_ =` opts out). `#[inline]`/`#[no_inline]`/`#[cfg]`/`#[test]` are accepted no-ops. The parser now keeps attributes on `unit` declarations too. Tests: `AttributeTests` (5: unknown name, deprecated function, deprecated type, must_use function/type/`_ =`/result-dedup/nested `if`, known no-ops). Spec §7/§11 + `CHANGELOG_LANG.md`. Gaps in `docs/KNOWN_ISSUES.md` (grouped `#[A, B]`, member attributes, `.kbc` emission).
- **B6b1 hash/compare protocols (2026-10-29, owner batch item 4, fourth part):** `op hash() -> u64` and `op compare(other) -> i32` parse (identifier-named operators; the `op i32.foo` extension form is intact) and are callable directly as `x.hash()`/`x.compare(y)`. Without a declaration, `unit`/`unit!` gets a structural hash (reified type + fields, consistent with `==`) and a structural lexicographic `compare` (fields must be comparable: numbers, `bool`, `char`, `str`, nested units); `type` gets identity hash, and `compare`/ordering without `op compare` is `KRN2101` (Q24). `<`/`<=`/`>`/`>=` on user types compile to `compare(...) <op> 0`; wrong result types are `KRN2101`. New bound nodes `BoundHashExpression`/`BoundCompareExpression` + codegen `ValueHash`/`ValueCompare` (VM part verified separately: `StructuralHash64`/`StructuralCompare`, opcodes appended, no `.kbc` bump). Tests: `UnitValueCompareTests` (4, VM) + `ProtocolTests` (7). Spec §16 + `CHANGELOG_LANG.md`. B6b2 (dict keys honouring overrides, user `op ==`) waits for Q23.
- **B8a `#[derive(hash, compare)]` (2026-10-30, owner batch item 8, first part):** `derive` joins the attribute catalog (`KRN2307` no longer fires) and is accepted on `type`/`unit`/`unit!`; `DeriveCatalog` parses the raw mention strings and merges several `#[derive(...)]` attributes. On a `type` (class) a derive turns on field-wise protocol behaviour: `x.hash()` → `BoundHashExpression(Structural: true)` → new `ValueHashFields` (reified type + field count + each field; nested units structural, class refs still identity), `x.compare(y)` / `<` `<=` `>` `>=` → `BoundCompareExpression(Structural: true)` → `ValueCompareFields` (type canonical, then fields lexicographically, then field count), argument converted to the receiver class type. `unit`/`unit!` already behave structurally, so a derive there is accepted and is a no-op. Diagnostics: empty `#[derive]`, unknown/not-yet-implemented name (`to_str`, `to_debug`, `clone`, `json`, typos), or a wrong target (function, union alias, static `#type`) → `KRN2101`; a repeated protocol inside/across `#[derive]` and a conflict with a hand-written `op hash()`/`op compare(T)` or a non-static `hash()`/`compare(T)` method → `KRN2106` (one per protocol, span on the attribute), the hand-written member still wins at call sites. VM half landed first and independently (`KValueMath.FieldHash64`/`FieldCompare` share the field-wise core with `StructuralHash64`/`StructuralCompare`, so unit hashes are unchanged; opcodes appended, no `.kbc` bump). `==`/`!=` for classes stay identity-based (B6b2 waits for Q23). Tests: `DeriveTests` (15) + `DerivedProtocolVmTests` (5) + bytecode round-trip additions. Spec §7/§16 + `CHANGELOG_LANG.md`; gap (derived members not materialized in `MemberTable`/`.kbc`) in `docs/KNOWN_ISSUES.md`.
- **B8c `#[derive(clone)]` (2026-10-31, owner batch item 8, second part):** `clone` joins the derive catalog; `x.clone()` on a `type` with `#[derive(clone)]` (or a declared `op clone() -> T`) returns a **new** instance with a shallow copy of the field array (`CloneObject` opcode; `KObject.CloneShallow` — `unit`/`unit!` fields copied recursively, `type`/collection refs shared). `unit`/`unit!` return the value itself (derive is a no-op). Hand-written `op clone()`/non-static `clone()` conflicts (`KRN2106`, span on the attribute); a class with neither derive nor operator reports `KRN2101`; a manual operator with a wrong return type is `KRN2101`. `==`/`!=` stay identity-based. Tests: `CloneDeriveTests` (7) + 3 `CloneShallow` VM facts + `CloneObject` in the bytecode round-trip. Spec §7/§16 + `CHANGELOG_LANG.md`; shallow semantics is recorded for owner confirmation as Q26, `to_str`/`to_debug` format as Q25.
- **M5 `use`/dispose (2026-10-31, owner request: finish the M5 runtime):** `use T x = expr` / `use var x = expr` now bind (`Binder.Use.cs`, `BoundUseStatement`) and dispose via a non-static `dispose()` with 0 parameters — own member or native member of a built-in type; otherwise `KRN2101`; `nil` initializer is `KRN2102`. Codegen keeps a stack of dispose frames per lexical block (`CodeGenerator.Use.cs`): normal block exit disposes in reverse declaration order, `ret` disposes every frame of the function, `stop`/`next` dispose down to (and including) the innermost loop-body frame, panics skip cleanup (spec §11). Nested blocks dispose inside-out and the loop-body marker is part of the frame stack, so nested loops are correct. No new opcodes, no `.kbc` change. Tests: `UseDisposeTests` (7: order, `ret`, `stop`/`next`, `stop` из вложенного блока, panic, `KRN2101`, declared type). Spec §11 subsection + `CHANGELOG_LANG.md`.
- **CLI `kernc run` / `build` (2026-10-31, owner request):** the CLI can now actually run Kern source. `kernc run <файл.kern> [аргумент ...]` compiles one file through the real pipeline (parser → symbols → declarations → native catalog of the whole `Kern.Runtime` assembly → binder → codegen with `SourceText` → `KbcModuleValidator`) and executes `main`; trailing arguments reach `main(list<str> args)` (spec §13) and are ignored by a parameterless `main`; an async `main` returning `task<T>` is pumped by the VM scheduler (30 s watch); runtime `KernPanic` prints `ошибка выполнения: …`, exit 1. `kernc build <файл.kern> [-o out.kbc]` writes and prints a `.kbc` (default: same name with `.kbc`). Diagnostics print as `путь:строка:колонка: ошибка|предупреждение CODE: текст`; exit codes 0/1/2 as before. Binder fix: `CheckMainSignature` now allows exactly `main(list<str> args)` (spec §13) instead of rejecting any parameter with `KRN2107`; other parameter lists and a non-void `main` still report `KRN2107`. Files: `Commands/RunCommand.cs`, `Commands/BuildCommand.cs`, `Infrastructure/SourceCompiler.cs`, `Infrastructure/CompileResult.cs`, `Infrastructure/SourceArguments.cs`, `HelpText.cs`, `KernCli.cs`. Tests: `RunCommandTests` (13→ +4) and `BuildCommandTests` (7+1), `BinderTests` main-signature facts. Spec CLI list + `KNOWN_ISSUES` updated.
- **M8 project mode (2026-10-31, owner choice «остаток M8»):** multi-file compilation landed in the compiler — `Kern.Core.Text.SourceBundle` concatenates project-relative files into one `SourceText` plus a source map (`GetLineColumn`/`PathAt`/`GetLocalLine`), `CodeGenerator.Generate(bound, SourceBundle)` sets per-function `SourceFile` and file-local `LineTable`, `DiagnosticText.Format(diagnostic, bundle)` prints `путь:строка:колонка`. CLI follows `BUILDER.md` §2: `kernc run|build|check|clean <dir>` uses `<dir>/src/**/*.kern` (else `<dir>/*.kern`), sorted, module name = folder name, `build` writes `<dir>/out/<name>.kbc` (`-o` overrides), `check` compiles without output, `clean` removes `out/`+`dist/`; single-file `run`/`build` behaviour is unchanged. Diagnostics in project mode carry the real `src/…` path; panics keep the file-local line. Files: `Infrastructure/ProjectSources.cs`, `Commands/CheckCommand.cs`, `Commands/CleanCommand.cs`, extended `SourceCompiler`/`SourceArguments`/`RunCommand`/`BuildCommand`/`HelpText`/`KernCli`. Tests: `SourceBundleTests` (10), `MultiFileCodegenTests` (4), `ProjectCommandTests` (14); a console-capture collection fixes the parallel-test race in the CLI tests. Spec CLI paragraph + `KNOWN_ISSUES` updated. Known limits (recorded): directory mode is ONE concatenated module (no per-file modules, no inter-file `use path.module`), `build.kern` is not consulted yet, no `--entry`, `project a.b:` only works in the first file, no `src/` → root files (no fallback).
- **Examples audit (2026-10-31, after `f"…"`/`?:`):** `kernc check` over all 31 examples → only `08_multi_module` clean; 395 diagnostics total. Top blockers: `KRN2103` 233 (std/import names — `use` imports are not implemented, so `json`/`env`/`ui`/`mock`/`assert_eq`/`time`/`table` are unknown; many are cascades), `KRN1001` 70 (`Ok`/`Err` 34, library types), `KRN2109` 38 (iteration `loop … in …` 23, destructuring 5, lambdas 3, local functions), `KRN2307` 19 (library attributes — warnings only), `KRN2101` 15 (`in`/`!in` 8, `await` 4), `KRN1401` 6 (generic ctor inference `Box(5)`, abstract `[Shape]` calls), `KRN2104` 6. Concrete needs for 01–06: `u8 x = 5` constant conversion, swap/multi-assignment, `?.` member on nullable, iteration loop, `in`/`!in`, destructuring, lambdas, `await`, generic ctor inference; stage-2 examples 13/15/19/20 are out of reach by design, `02_types` also uses the removed `array<i32>[…]` syntax (example refresh). Full log: `logs/examples-check.log`.
- **Batch 1 (partial, 2026-10-31):** `in`/`!in` for `list`/`array`/`dict`/`str` (`char in str` via `to_str` + `contains`), list/array destructuring with `..rest` and `_` (`Binder.Membership.cs`, `Binder.Destructuring.cs`), plus the parallel std slice: `kern.test` asserts (`src/Kern.Runtime/Test/TestModule.cs`) and `kern.io` streams (`src/Kern.Runtime/IO/StreamApi.cs`, `ConsoleModule` now `partial`). Verified with `kernc run` scratch programs; `examples/10_testing` checks clean, `examples/02_types` now only reports tuples (`TupleExpression`/named destructuring) and the removed `array<i32>[…]` syntax. Tuple literals/item access are the missing prerequisite for tuple destructuring. Tests for Batch 1 are intentionally not written yet (owner rule: tests after five functions). Live checklist of every M1–M3 acceptance item: `docs/M1_M3_CHECKLIST.md`.
- **Git (owner enabled 2026-10-31):** remote `origin` = `https://github.com/SaihonFox/Kern.git`, branch `master`; initial commit `577ff6e` (848 files), housekeeping `f68e272`; `AGENTS.md` now documents the git rules (`git.exe`, commit per green batch, no force-push, no secrets).
- **Batch 1.5 (2026-10-31):** lambdas with by-value captures, extension functions/properties/operators, parameter default values, repeat operator (`Repeat` opcode), `main() -> i32` exit codes, native type registration, local functions with hoisting (by-value captures; recursion and mutable captures pending). Batch 1 test file `Features/BatchOneTests.cs` (10 facts) is in the repo and green — the five-language-feature threshold was crossed.
- **Modules and `use` (2026-10-31, M3-F):** project compilation is module-per-file (`project a.b:` or path relative to the source root); `use path[A, B]` / `use path.*` import names with re-export, own declarations win, duplicate imports are `KRN1011`, unknown module `KRN1010`, plain `use path` was removed (`KRN1009`); `main` must be in one module (`KRN1012`); projects without `main` build as libraries. Type symbols are pre-created and modules collected in dependency order, so imported types/union aliases resolve during declaration collection; `kernc` project mode now uses `ProjectCompiler`, single-file mode is unchanged. Example 08 works with real modules. Q21 (empty `[]` with an expected type) also landed. Tests: suite 16/16; module tests come with the next batch file.
- **Common base list literals + `T[num]` comparisons (2026-11-01, M3):** `[Circle(1.0), Square(2.0)]` unifies class elements to their nearest common ancestor (`Shape`), respecting generic invariance and excluding units; no common base still `KRN2101`. `< <= > >=` work for equal `T` operands constrained by `num`/`inum`/`fnum` (`ValueCompare` + compare with 0, no new opcodes); arithmetic on `T` stays closed. `examples/06_generics_operators` now **checks clean (8/31)**; it still prints `площадь void` and panics in `Stack<T>.push`, because virtual dispatch and generic runtime specialization are separate slices. Tests `CommonBaseAndGenericCompareTests` (5 facts, suite 41/41); spec §3/§14, `CHANGELOG_LANG.md` updated.
- **Compile-time `typeof<T>()` / `name_of<T>()` (2026-11-01, M3):** `typeof<T>()` returns the `type` value (`object` in the binder) via the existing `TypeOfSig` opcode and prints as the canonical type text (`i32`, `list<i32>`, `Box<i32>`); `name_of<T>()` is computed by the binder into a `str` literal (`User`, `i32`, `list<i32>`) — spec §17. Both require exactly one type argument and no value arguments; wrong forms report `KRN2101`. They are contextual: a visible user function with the same name and no type arguments still wins. New `BoundMeta.cs`/`Binder.Meta.cs`, tests `ReflectionStubTests` (3 facts, suite 36/36). Not done: `field_names`/`property_names`/`method_names`/`parent_names`/`attribute_names`/`has_attribute`, value form `typeof(x)`, members on the `type` value. Example 06 now only has the `T > T` and `[Circle, Square]` errors.
- **`result` labels are constraints (2026-11-01, owner hybrid decision):** `result<T, E>` accepts any types (union `Ok<T>`/`Err<E>`, constructors/patterns unchanged), while `result<T[ok], E[error]>` requires `T` to inherit the new abstract marker types `ok` and `E` to inherit `error`; user variants are `type SomeOK[ok]` / `type SomeError[error]`. Parser keeps labels in `NamedTypeSyntax.ArgumentLabels` instead of discarding them; labels outside `result`, with a wrong name/position are `KRN1007`, an argument not inheriting the marker is `KRN1008`. Bare `ok`/`error` are the markers, `ok<T>`/`error<E>` stay variant aliases. Verified: `logs/labels_hybrid.kern` prints `7` / `3`; `logs/labels_negative.kern` gives 2× `KRN1008` + `KRN1007`; plain `result<i32, str>` unaffected; examples 01–05, 08, 10 clean; suite 33/33; style clean.
- **Implicit member access + four regression fixes (2026-11-01):** inside a type member, own/inherited fields, properties and methods are written without `$` (`radius`, `_val`, `items`, `hello()`, `area()`, `_val = value * 2`); `FindField`/`FindProperty` prefer own members so a child field shadows a parent one; abstract `@fun` no longer reports `KRN2104`; a local declared as a union keeps the declared type (`result<i32, str> v = Ok(3)` matches both variants); overload resolution seeds class generic arguments from the receiver and the synthesized ctor carries the owner's type parameters, so `Stack<i32>.push(1)` resolves and `<T>[]` in a field initializer no longer reports `KRN1001`. Verified: `logs/ok_inline.kern` 3, `logs/shadow_field.kern` 9, `logs/abstract_fun.kern` 12, `logs/field_access.kern` 8; suite 32/32; style clean (Binder split into `Binder.Locals.cs`). Known gap: generic member bodies are not specialized at runtime (`logs/generic_implicit.kern` panics with `+` for `object`).
- **Batch 3 tests (2026-11-01):** `src/Kern.Tests/Features/BatchThreeTests.cs` — 16 facts: `result` construction/matching, union inferred from `if`, `KRN2305` + `_ =`, `[ok]`/`[error]` labels and `ok<T>`/`error<E>` synonyms; single-parent inheritance (inherited field/method/property, own member wins, three-level parent ctor runs once, upcast + `is`, abstract `@type` → `KRN2103`); module `use` (import/re-export, `KRN1009`/`KRN1010`/`KRN1011`); Q21 empty literals; iteration (dict pairs, no binding, bare variable, tuple destructuring). Suite now **32/32**; style clean.
- **Single-parent inheritance, slice A1 (2026-11-01):** parent instance fields/properties/methods are visible on the derived type (`MemberTable` inherited view, own member wins; statics/ctors not inherited); instance layout is parent-first in the parent's own order (own fields then auto-property backings), so parent methods keep their slots; `TypeDef.Parents` is filled and VM `IsType` walks it, so `is Parent` is true for a derived object; upcast conversion works (was already classified by `Conversions`); the root ctor calls the parent ctor (`[A]` = `[A()]`, `[A(x)]` with args) before own initializers, and initializers were moved to own members only to avoid double init; abstract `@type` no longer gets a synthesized ctor (`KRN2103`, Q28). Verified: `logs/inherit1..3.kern` (`A: 1`/`a`; property+field writes and `is` → `true`; three-level init `1/2/3/6`), suite 16/16, style clean, examples 01–05, 08, 10 still clean. Out of scope: `@fun`/`~fun` dispatch, multiple inheritance, `$[A].member`, generic substitution in inherited members.
- **`result`/`Ok`/`Err` (2026-10-31, M2/M3):** `result<T, E>` resolves to the union of the built-in `Ok<T>`/`Err<E>` units (`value`/`error`), `Ok(v)`/`Err(e)` construct without a synthesized ctor, `match Ok(v)`/`Err(e)` and coverage work, branches unify into a result union, and a discarded value warns `KRN2305`. New append-only `NewObjectGeneric` opcode reifies generic arguments (`typeIdx`, signature-list index) — `NewObject` alone lost `<i32>` and `match` never matched. Labels `result<T[ok], E[error]>`, `ok<T>`/`error<E>` synonyms, diagnostics print `result<T, E>`. `Binder.Expressions.cs` split (`Binder.CallBinding.cs`) to stay under the 800-line style limit. Verified: `logs/res.kern` prints `5`/`negative`, `logs/res_labels.kern` prints `ok=7`/`42`/`беда`, suite 16/16, style clean.
- **Examples status 2026-10-31 (after tuples + Batch 1):** `kernc check` clean for **01, 02, 03, 04, 05, 08, 10** (7/31; at the start of the day it was 1/31). Examples 01, 02, 03, 04, 05 and 08 also `kernc run` end-to-end; 02's `expected.out` was re-saved with correct Cyrillic. Remaining 24 fail on the M1–M3 gaps tracked in `docs/M1_M3_CHECKLIST.md` (`result`/`Ok`/`Err`, inheritance/reflection, std libraries, stage-2 libs).
- **Batch 2 (2026-10-31):** cells (mutable captures), unit destructuring, `Point a(...)` declarations, generic constructor inference, dict/str iteration, loop expressions; tests `Features/BatchTwoTests.cs` (6 facts); suite 16/16.

