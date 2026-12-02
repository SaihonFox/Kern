# WISHLIST — remaining stage 2+ (do NOT start without the owner's explicit go-ahead)

Order is a suggestion; ask the owner which first. Implemented items are marked below. Round 27 additions are **not** stage 2: they are scheduled as M14 in `docs/ROADMAP.md`.
1. **External libraries** (separate projects in `libs/`, built with `libs/Kern.Libs.slnx` to `libs/_out/<name>/`, attributes identical to std, discovered by the builder):
   `kern.db` (+ `.sqlite/.postgres/.mysql`, mini-ORM `orm.table<T>`), `kern.ffi` (C/C++ DLLs: `native_lib`, `fn("strlen", "i64(str)")`), `kern.transpile` (Kern → C#/Kotlin, user mapping scripts), `kern.di` (both variants), `kern.backend` (router, middleware, controllers, JWT/sessions, WebSocket, SSE; needs `kern.di`).
   **Implemented 2026-11-02:** `kern.db*`, `kern.di`, `kern.backend*`, `kern.ffi`, `kern.transpile` (see `docs/LIBRARIES.md`). Only `kern.ui` remains from this list.
   Designs are in `docs/spec/kern.en.md` rounds 13–21 and `docs/LIBRARIES.md`; the old attempt is in `reference/libs/` (read-only).
2. **UI** (own, not tied to Avalonia): desktop/mobile/web, React-like routing, widget hierarchy (`button/label/…` with a common base — native inheritance exists), Compose-style `state<T>` recomposition, images, grid, dialogs. Avalonia may be one backend. Needs a design round with the owner. **Owner (2026-12-01): defer UI until after WASM.**
   - Compose-style components, state and recomposition.
   - React-style browser navigation without full-page reloads. Preserve browser history, support direct URLs, and keep the shared layout mounted when navigating.
   - Use eQuantic.UI as a reference for route declarations, typed route parameters, links and programmatic navigation. See [eQuantic.UI architecture](https://ui.equantic.tech/docs/Architecture). The browser integration and rendering backend are design choices for the UI milestone.
3. **Architecture examples**: mvvm, mvc, mvp, mvi, viper, state-machine — as `examples/arch_*`. **Implemented 2026-11-03** (golden examples).
4. **Tooling**: debugger hooks — **implemented 2026-11-03** (`kernc debug`, `docs/DEBUGGER.md`). Package fetching + `kernw` wrapper (M13) implemented 2026-11-03. LSP MVP is implemented 2026-11-02 (`docs/LSP.md`). (`kernc test` is implemented 2026-11-01; `kernc wasm`, `kernc new`, `kernc doc`, `kernc run --watch` are M14, not stage 2.) `kernc wasm` is decided (2026-11-03) to target WASI P2 via **NetWasm**.
5. **Language**: `in`/`ref` implemented 2026-11-03; `unit` identity (`===`/`!==`) implemented 2026-11-03; inlining and dead-function elimination implemented at `-O2`; exact `MaxStack` implemented 2026-11-03. (Generic unions are answered in round 27 / M14.)

## Future language and compiler proposals

Recorded at the owner's request on 2026-12-02. Examples describe the proposed behavior.

### Bindings in or-patterns — **implemented 2026-12-02**

Allow every alternative in a `|` pattern to bind the same names with the same types. The selected alternative supplies the values to the shared guard and arm body. Different bindings or types produce a diagnostic.

```kern
unit width(i32 value)
unit height(i32 value)
type dimension = [width, height]

fun size(dimension d) -> i32 {
	match d {
		width(var n) | height(var n) => n
	}
}
```

Implemented as proposed: the first alternative declares the shared slots, later alternatives reuse them, and a mismatch reports `KRN2115`. Or-patterns also work after `is`. See `OrPatternBindingTests`.

### Named tuple literals — **implemented 2026-12-02**

Infer member names directly from a literal such as `var bounds = (lo = 1, hi = 10)` and allow access through `bounds.hi`. Require a comma to distinguish the literal from a parenthesized assignment. Keep the existing interpretation of `(x = 1)` and named call arguments. A single-member literal `(x = 1,)` is an open design question.

Implemented as proposed: names come from the literal (they must match a named expected type, `KRN2102`; duplicates are `KRN2101`), and a single member requires the trailing comma (`(x = 1)` is `PAR021`). See `NamedArgumentsAndTuplesTests`.

### Structured concurrency

Start with an API in `kern.tasks`. A scope owns the tasks started inside it and waits for them to finish before it exits. Parent cancellation propagates to its children. The exact API and how child failures propagate remain design questions.

```kern
await tasks.scope(fun(task_group group) {
	group.start(load_profile)
	group.start(load_settings)
})
```

### Match semantics and lexer diagnostics

- Allow immutable values known at compile time as range-pattern endpoints. For example, after `i32! max_retries = 3`, a match arm may use `1..=max_retries => retry()`.
- Report an unreachable match arm when an earlier unguarded range fully covers it. For example, flag `3 => ...` after `1..=5 => ...`. An earlier guard can fail, so that arm cannot establish coverage.
- ~~Make `LEX005` point to the offending part of a malformed number and explain the rule. In `0b102`, highlight `2` and list the valid binary digits. For `1e+`, report that a digit is required after the exponent sign.~~ — **implemented 2026-12-02**: the span covers the bad character (or the prefix/sign), and messages name the rule and the allowed digits. See `NumericDiagnosticTests`.

Suggested implementation order: range coverage diagnostics next; numeric diagnostics are done (2026-12-02).

### Named argument shorthand — **implemented 2026-12-02**

Allow `connect(host:, port:)` as shorthand for `connect(host: host, port: port)`. Resolve each value as an unqualified name at the call site. Apply the usual named-argument ordering, duplicate-name and type checks. If the value name is unresolved, point the diagnostic at the shorthand.

Implemented as proposed; an unresolved name reports `KRN2103` with the span of `host:`. See `NamedArgumentsAndTuplesTests`.

### Match editor actions and shadowing diagnostics

- `KRN2110` already names missing variants for unions, nullable types and booleans. Add an editor quick fix that inserts arm stubs for those missing cases. Where coverage analysis can only suggest a wildcard, offer a wildcard arm. Preserve the existing arms and their formatting.
- Warn when a local declaration hides an imported module's short name, such as `var config = ...` after importing `kern.config`. Highlight the local declaration and identify the hidden module. Keep local-name precedence.

## Extensions to existing standard modules

- **`kern.config`.** The module already loads flat key-value configuration and offers typed scalar getters and manual merging. Add binding to a declared Kern type, layered defaults, file values and environment overrides, and diagnostics that name the invalid field. Possible API: `config.load<app_settings>("app.json", env_prefix: "APP_")`. Apply values in that order so the environment has highest priority.
- **`kern.test`.** Assertions and the test runner already exist. Add property-based testing with generators, a reproducible seed and shrinking of failing inputs. A first property could verify that `decode(encode(value))` returns the original value.
- **`kern.path`.** `join`, `dir_name`, `file_name`, `ext`, `is_absolute`, `absolute` and `normalize` already exist. Add lexical `relative(base, target)` and `with_extension(path, ext)`. Define the result for paths on different roots and follow platform path conventions. Keep `ext` as the existing extension getter.
