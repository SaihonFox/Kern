# KNOWN_ISSUES — lessons from the old attempt (`reference/`) and traps to avoid

The reference code (~35k lines C#) was written **without ever being compiled** (the author had no dotnet). The owner built it on Windows in places and pasted errors.
Treat reference as a source of *ideas and structure*, not as truth. Below: every defect known so far, plus design traps.

## A. Compile-time traps (C#)
1. `Kern.Runtime.Math` namespace shadows `System.Math` inside `Kern.Runtime.*` → write `System.Math.Max(...)`.
2. Missing `using Kern.Runtime.Core;` for `Kv` (helpers `Kv.Of/As/Last/Strs`) in several files; missing `using Kern.Compiler.Semantics.Bound;` in the transpiler lowerer.
   Lesson: build early and often; do not trust "looks right".
3. In `Kern.Compiler` these names collide: `Syntax.{TypeKind, MemberFlags, FuncType}` vs `Bytecode.{TypeKind, MemberFlags}` vs `Semantics.Types.FuncType` → use `using Alias = …`.
4. `MacroData.cs` had warning CS9124 (primary-ctor parameter captured and also stored) — avoid capturing primary-ctor params into fields twice.
5. IDE0290/IDE0330 are only suggestions (primary ctor, `System.Threading.Lock`); not errors.
6. `ModuleMap.cs` maps C# namespaces → Kern modules; the namespace `Kern.Runtime.Math` exists, so name new C# namespaces carefully.

## B. Semantic bugs observed when the owner ran the examples
1. **`len` missing on `list<T>` / `dict<K,V>` (KRN2003)**: `len` was an *extension property* implemented as a generic static C# method on `KList<T>`; member lookup failed to unify the receiver with generic parameters.
   Design fix: first-class native members for builtin generics, not "extension with unification". Use `KERN_TRACE_MEMBERS=1`-style tracing in your new lookup code.
2. `contains` ambiguity (KRN1402) between list/collection overloads: make overload ranking prefer the more specific receiver (`list<T>` over `collection<T>`).
3. Conversions to `collection<T>` failed for `set/list/str` arguments and `streamwriter`→`stream` (KRN1404/KRN2001): the collection hierarchy conversion must be in `Conversions` and in generic inference.
4. `regex` type was not found when a program used `x"…"`/`use kern.regex[regex]` (KRN1001) — module/type registration gap.
5. **Attributes on properties/fields were never written into bytecode**, so DI `#[inject]` and reflection saw nothing (runtime panic "call of method now via nil"). Emit attributes for all members.
6. **`panic("…")` as the last statement of a function with a return type gave KRN2104 ("missing return") because `panic` was not `never`. Decision: `never` type (see spec).
7. Lambda result type: `fun(i32 x) -> x * k` parsed `x` as the result type. The language requires `-> Type` before the body: `fun(i32 x) -> i32 x * k`.
8. Example 31 (`kbc`) reported "module 'mathx.vec' not found" simply because `mathx` had not been built as a `.kbc` first — the build order must be explicit (builder task or clear error message).
9. Old examples used things the language does **not** have: `:=`, `const`, leading `.` chains (now **added** by decision), `panic` as non-diverging.
10. Console encoding: Russian printed as `?` until UTF-8 was forced before first write.
11. SQLite native loading from a library folder needed `ResolvingUnmanagedDll` handling and `SQLitePCL.Batteries_V2.Init()` (stage 2).
12. `.NET` exceptions inside natives must become Kern panics with the inner-exception chain in the message.

## C. Design traps
- **Thread safety**: `Interpreter.Fork()` shares Module/Info/types/statics. Lazy caches in shared structures need locks (enum value cache, type factory, reflection `AddType`). KTask/Scheduler belong to the owner thread only; results come back via `Scheduler.BeginExternal/EndExternal`. `await` only on the thread that owns the task.
- `static` mutable state in the compiler/catalog (e.g. `NativeType.CollectionRoot`) breaks parallel xunit tests: avoid statics or make the harness serial.
- Native generics: a bare `T` in a C# signature must not be treated as `T?`; only explicit `T?`/`[Nullable]` means nullable. Reified type args via `[KernTypeArgs] KType[]`.
- `list<T>` element type is `object` for `snapshot()/keys()/values()` of generic native classes — pass element types explicitly.
- Do not use `MethodInfo.Invoke` on hot paths (compile delegates/expression trees).
- Text-expansion macros shift line numbers; keep a line map so diagnostics point to the original source.
- `.kbc` linker matches stubs by key; generated constructors and `<static-init>` have no source spans — design stable keys for them from day one; type matching by simple name conflicts for same-named types (decide a qualified key).
- `kbc` cache hash must include `.kbc` dependencies.
- Peephole optimizer must not merge an instruction that is a jump target with its predecessor; recompute line tables.

## D. Things that were only designed (never run): treat with extra care
Threads/`conc_*`/`parallel.*`, `.kbc` stubs+linker, macros, compile-time reflection, `define_type`, typed HTTP proxy, mocks, builder hash-skip, formatter token verification, `-O2`.

## Fixed — iteration in the REPL

List filters now accept a single expression without braces. The REPL prints standalone loop values. See [example 48](../examples/48_dictionary/src/main.kern).

## E. Current open gaps (updated 2026-12-16)

This section lists only **current** gaps. Items that were fixed earlier are recorded in
`CHANGELOG_LANG.md` / `STATUS.md` and are not repeated here.

### Compiler / language

- **Recursive local functions require a return type when they return a value.** A local function without `-> T` is `void`, is predeclared, and can recurse or be called before its declaration; a value-returning recursive call still needs `-> T` because the return type is not inferred.
- **`with`:** `unit!` is rejected by design; inside `[...]` a `:` starts a dictionary entry, so a with-expression used as a list element needs parentheses: `[(p:{ x = 1 })]`.
- **`array<T>[...]` prefix syntax is intentionally not supported.** The approved form is `<T>[...]` with an expected `array<T>`.

### By design (not gaps)

- **`is` constructor/structural patterns** follow spec §11: only `unit` types; bindings under `!is` and to the left of `||` are rejected with `KRN2101`.
- **Derived `hash`/`compare`/`clone` are materialized as methods** (intrinsic VM opcodes, visible in `MemberTable`, `.kbc` and reflection). This is an implementation detail, not a functional limitation.
- **`kern.text` / `kern.num` stay in C#**, as approved by the owner.

### `use dotnet.X[...]`
- Open generic BCL types are imported (`List<T>`, `Dictionary<K,V>`, …); generic *methods* are imported too and closed at call time (`xs.ConvertAll(fun(i32 x) -> str …)`, `xs.ConvertAll<str>(…)`, `Activator.CreateInstance<i32>()`). Explicit `<…>` on an instance member names the method's own parameters; owner type arguments come from the receiver. Under `build --native` used CLR specializations are emitted as direct calls before NativeAOT publish ([NativeAOT](api/native-aot.md)).
- Static fields, enum constants, static property getters and arbitrary delegate types are imported too (`String.Empty`, `FileMode.Create`, `DateTime.Now`, `MatchEvaluator`). Interfaces and open generic definitions can be imported; imported CLR base classes and interfaces become Kern parents for implicit upcasts (`List<T>` → `IEnumerable<T>`), while member lookup on an imported interface still sees only members declared by the explicitly imported type (for example, `IList<T>.Count` requires importing `ICollection<T>`). Returned CLR arrays and `Task<T>`/`ValueTask<T>` become `array<T>` and `task<T>`.
- `params T[]` accepts both the expanded form and an explicit array.
- `ref`/`out` parameters map to Kern `*T` (argument must be `*variable`/`*field` and is written back).
- Delegate parameters (`Action<T>`, `Func<T,R>`, `Predicate<T>`, `Comparison<T>`, `Converter<A,B>` and other delegates mapped by `Invoke`) accept Kern functions, and a delegate returned by a BCL method becomes a callable Kern value (`var f = helper.Twice(); f(21)`) that also works as a callback and can be passed back to CLR. NativeAOT emits a wrapper that calls back into the same VM for statically known delegate specializations.
- An open generic type can be closed with primitives, Kern collections, other types imported by `use dotnet`, and Kern-declared `type`/`unit` (the latter is an opaque VM object in CLR, so CLR equality is reference equality).
- Members whose return/parameter types are neither primitives nor the imported owner type are skipped and listed by `kernc check --verbose` with the reason.
- Under NativeAOT, Kern native bindings, used CLR calls, delegate wrappers and reflection descriptors from bytecode are statically linked when their specializations are known; unknown runtime types, some nested generic combinations, `ref`/`out` combinations and returned delegates still fall back to the reflection path. `kern.image` Skia codec and foreign RIDs fall back to the single-file host.

### Std / libraries

- **`kern.text` / `kern.num` stay in C#.** The owner allowed a C# fallback; a full Kern port needs BCL primitives that Kern does not expose (`StringInfo` grapheme segmentation, Unicode normalization, UTF-8 codec, complex/linear-algebra kernels). The public Kern API is unchanged (`use kern.text[...]`/`use kern.num[...]`), so a later port is source-compatible.
- **`kern.security`:** BLAKE3, Ed25519, Argon2id and bcrypt use Bouncy Castle. An internal review of the Kern integration (malformed input, algorithm choice, DoS bounds, buffer zeroing) is complete and its findings are fixed; an external independent audit is still recommended. [Review](CRYPTO_REVIEW.md) · [Cryptography API](api/security.md)
- **`kern.num`:** `eigen_symmetric` handles real symmetric matrices (Jacobi), `eigen` covers general matrices (complex QR), and `qr` supports wide and rank-deficient matrices. Only `least_squares` requires full column rank and at least as many rows as columns. The reduced numerator and denominator of `rational` must fit in `i64`. Fixed-size vectors store `f64` coordinates.
- **`kern.toml`:** dates and times are typed (`datetime`, `local_date`, `local_time`). Local date-times map to UTC `datetime` because Kern has no zone-less date-time type; sub-100 ns fractional seconds are truncated, and `toml.to_str` writes a `datetime` back as an offset date-time in UTC.
- **`kern.parse`:** the builders and diagnostics from the spec, plus the typed parser combinators added 2026-12-12: `parser<T>` with `literal`, `char`, `digit`, `letter`, `then`, `or`, `map`, `many`, `sep_by`, `optional` and `run`. PEG grammars are compiled with `parse.peg(grammar) -> result<parser<str>, str>` (first rule is the entry point; left recursion and non-consuming repetitions fail at run time; limits: 128 rule calls, 250 000 cache entries, 4 million steps). [Contract](api/kern-modules.md#комбинаторы)
- **`kern.regex`:** named groups use `(?<word>...)`, `group("word")`, pattern backreferences `\k<word>` and replacement references `${word}` or `$1`.
- **`kern.reflection` / `define_type`:** dynamic types support fields, parents, methods and properties (`method`, `static_method`, `property`); `type.methods`/`properties`/`get_method`/`get_property` include inherited and dynamic members. Dynamic members live only in the current process and are not serialized to `.kbc`. `reflect.functions()`/`find_function` expose native functions referenced by the module's bytecode (not the whole imported catalog); `type.methods` and `type.properties` include native members from the bytecode catalog. Native methods with additional type parameters can be closed with `make_generic_method([typeof<T>()])` before invocation.
- **M7 runtime limits:** ordinary `list`/`dict` are not thread-safe (use `conc_*`/`mutex`); in async functions the compiler substitutes `await worker.join()`, while a blocking `join()` called from synchronous code stops the event loop; proxies (`mock`, `http_client.proxy`) cover abstract `@fun`s only; `mock` matches exact arguments by value equality and predicates (`returns_when`/`calls_where`/`verify_where`) over the argument list.
- **FFI:** calling convention is `cdecl` by default, with explicit `stdcall`/`winapi` for functions and nested callbacks. Primitive pointer parameters use `shared<T>` for copy-in and copy-out. Temporary callback pointers and array buffers are valid for one native call; a saved handler must be registered with `ffi.callback` (`native_callback`) and closed explicitly after unregistering. Callback signatures accept up to 16 primitive/`ptr`/`str` parameters and return a primitive, `ptr` or `void`. A return type `T[N]` copies N elements from the returned pointer into a `list<T>` (`NULL` gives `nil`; the length comes from the signature). Arrays are still not returned by value. Returned pointers are not freed automatically. [Extensions](api/ffi-extensions.md)
- **DB/DI:** ORM stores non-primitive fields as JSON; `migrate()` and `belongs_to`/`has_many` relations are supported; PostgreSQL placeholders differ; `Kern.Lib.Di` expression-bodied factories take the result type from the explicit `<T>` (block bodies still need `-> T`).
- **Backend:** `HttpListener`-based by default; `a.use_kestrel()` before start selects Kestrel (ASP.NET Core shared framework). Rate limits are in memory, or shared via Redis with `middleware.rate_limit_redis` (host/port without AUTH/TLS, or a `redis://`/`rediss://` URL with AUTH, database selection and certificate-validated TLS; Redis, AUTH and TLS failures return 503); SSE replay buffers are in memory; static files negotiate Brotli/gzip with `Vary`/`Accept-Encoding` (ETag gets an encoding suffix; Range requests are served uncompressed); controllers bind primitive parameters by `kern.param_names`.
- **`kern.ui` (Avalonia)** is absent — stage 2, needs owner approval and an external dependency.
- **`kernc wasm` (NetWasm)** is implemented since 2026-12-12 for both targets: WASI Preview 2 and the browser. `#[if(target = "wasm")]` selects declarations, native calls are checked statically and publications are cached. Remaining limits are in [WASM](WASM.md).

### Tools / runtime
- **Intermittent test-host crash (FFI, monitoring):** on 2026-12-09/10 the full xUnit run twice ended with a native `0xC0000005` in a `qsort` callback (and `0xC0000374` heap corruption under parallel runs). The exact trigger was never proven; two real defects were found and fixed on 2026-12-12: UTF-8 arguments were allocated with `StringToCoTaskMemUTF8` but freed with `Marshal.FreeHGlobal` (allocator mismatch, now `AllocHGlobal` on both sides), and forward native calls used hand-emitted `calli` IL instead of the runtime P/Invoke marshaler (`GetDelegateForFunctionPointer` on a cached cdecl delegate type). After both fixes the `~Ffi` filter passed 550/550 consecutive runs (`-maxThreads 1`) and the full suite is green. If it ever reappears, capture a dump (`DOTNET_DbgEnableMiniDump=1`) and treat the run as inconclusive.
- **Capabilities:** Path scopes cover `file.*`, `config.load`, `log.to_file` and file paths passed to `compress`. Package permissions apply to capability-annotated operations. They do not sandbox arbitrary CLR code.
- **Debugger:** synchronous only. `--dap <port>` provides a DAP server for remote/IDE debugging and waits for a client before compiling/running, so a bad source path is reported only after an IDE connects; an invalid `--dap` port is rejected up front. `kernc run --debug` + `kernc debug --attach <pid>` attaches to a running `kernc` process or a self-built Kern EXE (`kernc exe`/`build`) on the same machine (loopback + per-run token, discovery file in `<temp>/kern-debug`). Built EXEs accept leading `--debug`, `--debug-wait`, `--debug-port <1..65535>` and `--`; the first other argument ends option parsing. `.kbc` v4 stores local slot names, so `locals`/`print(name)` work; `print` evaluates literals (including lists), locals, arithmetic/comparison/logic, fields, indexes, calls, construction of `type`/`unit` by short name, `match` (literals, ranges, `_`, bindings, type/constructor/structural, tuple and list patterns, guards, or-patterns), lambdas (`fun(i32 n) -> i32 n * n`, `fun(str s) { … }`) and native functions/methods (`blake3("abc")`); debug expressions are expression-only: no `var`/`loop`/`ret` or assignments. Assignments use `set <name|slot> = <expr>` (or `name = expr`) in the console and `setVariable`/`evaluate` (`name = expr`) in DAP: live locals/parameters (including captured `KCell` cells) are writable, `#…`/unnamed temporary slots are read-only, numeric RHS is converted to the slot kind, `nil` is accepted, and uninitialized `none` is rejected. Source steps stop at executable lines, including a selected match arm. DAP `pause` stops at a bytecode boundary or while the VM is idle in `await`; a native call cannot be interrupted mid-call. `kernc run --debug` and built EXEs with `--debug` attach accept multiple DAP and console clients on one PID: they share pauses, keep independent breakpoints and detach independently; standalone `--dap <port>` also serves multiple DAP clients. Debug info embeds the module-to-file source map (`kern.debug.source`) when enabled, so source breakpoints find full paths.
- **Optimizer:** `-O2` inlines `#[inline]` functions with branches/loops/multiple `ret`; async/generator/ctor/memo/native/ref stay calls. Constant folding, peephole, inlining into async/generator bodies and dead-function elimination apply to async functions and generators; code after `yield` remains reachable (`yield` suspends a frame and resumes at the next instruction). Dead-function elimination keeps type methods and `Pub`/`#[test]` functions.
- **`build --native`:** pre-binds known specializations for NativeAOT; programs with a foreign RID, `kern.image` Skia, unresolved `Kern.Lib.*` libraries or unsupported dynamic specializations fall back to a self-contained single-file host and print the reason (`--verbose` shows details). Needs the source tree and C++ toolchain. [NativeAOT](api/native-aot.md)
- **`kernc test`:** async tests are pumped; `#[test]` instance methods run on a fresh receiver (fields `none`, then the receiver-only constructor). Generic tests require concrete type arguments in each test attribute.
- **Modules:** module-level static initializers of all files are merged and run before the entry point; native module functions are global (a std module must not reuse a common name); qualified `mod.member` access works for both native and source modules.
- **LSP:** incomplete expressions are repaired for completion after `.`, signature help and inlay hints; when a file does not parse, hover/definition fall back to a token-level lookup of locals, parameters, fields and function/type declarations in the current file (no semantic index, cross-file references, rename or references in that state). The repair probe is best-effort and only inserts `nil`/closers/`__lsp_member`; it never publishes or mutates diagnostics.
- **Project mode / `.kbc`:** types are matched by full name (`module.Type`), so a library and a consumer may use the same simple type name; only unqualified legacy types fall back to the simple name.

## F. Files in `reference/` that are *not* part of stage 1
`reference/libs/*` (old attempt) — design material only. The current `libs/` (Db, Di, Backend, Ffi, Transpile) is implemented; only `Kern.Lib.Ui` is still missing.
`reference/src/Kern.Cli/Kbc` and `Build` depend on `kern.toml` — redesign for `build.kern`.
`reference/src/Kern.Tests/Examples/ExamplesCompileTests.cs` enumerates `kern.toml` files — replace with convention-based discovery.
