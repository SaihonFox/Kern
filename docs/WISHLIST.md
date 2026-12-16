# WISHLIST — stage 2+ (do NOT start without the owner's explicit go-ahead)

**Status 2026-12-16: every item below is closed except `kern.ui`.** Each closed item was checked
against the implementation, tests and `docs/spec/kern.en.md`; the evidence is linked. The open
item needs an explicit owner decision before any work starts.

## Open — needs the owner's go-ahead

1. **`kern.ui`** — the only library from the stage-2 list that is not implemented. It is not tied
   to Avalonia; Avalonia may be one rendering backend. Requirements recorded with the owner:
   - desktop, mobile and web targets; widget hierarchy (`button/label/…` with a common base — native
     inheritance already exists), images, grid, dialogs;
   - Compose-style components, `state<T>` and recomposition;
   - React-style browser navigation without full-page reloads: preserve browser history, support
     direct URLs, and keep the shared layout mounted while navigating;
   - use [eQuantic.UI architecture](https://ui.equantic.tech/docs/Architecture) as a reference for
     route declarations, typed route parameters, links and programmatic navigation;
   - the browser integration and the rendering backend are design choices for this milestone.

   `examples/19_gui` waits for this library; every other example passes `kernc check` (16, 17 and
   `31-mathx` are compile-only by design). WebAssembly was the owner-confirmed prerequisite and
   shipped on 2026-12-12, so the UI is the next stage-2 item.
   Status: deferred until the owner starts a design round.

## Closed — external libraries and examples

- **`kern.db`** (+ `.sqlite/.postgres/.mysql`, mini-ORM `orm.table<T>`, migrations, `belongs_to`/
  `has_many`) — implemented 2026-11-02, live tests for all three engines. [Libraries](LIBRARIES.md)
- **`kern.ffi`** — cdecl, structures, arrays and callbacks, `shared<T>` pointer arguments —
  implemented 2026-11-02, extended 2026-12-09. [FFI reference](api/Kern.Lib.Ffi.md)
- **`kern.transpile`** — Kern → C#/Kotlin with user mapping scripts — implemented 2026-11-02.
  Example 25 runs through `kern.transpile`.
- **`kern.di`** — singleton/transient/scoped, factories, scan/inject, scopes and dispose —
  implemented 2026-11-02. Factories need an explicit lambda result type.
- **`kern.backend`** — router, middleware, controllers, JWT/sessions, WebSocket, SSE, streaming —
  implemented 2026-11-02, extended 2026-12-13. [Backend](api/Kern.Lib.Backend.md)
- **Architecture examples** `arch_mvvm`, `arch_mvc`, `arch_mvp`, `arch_mvi`, `arch_viper`,
  `arch_state_machine` — implemented 2026-11-03 as golden examples.

## Closed — tooling

- **Debugger hooks** — `kernc debug`, DAP server, attach by PID, `--debug-wait`, `print` with
  `match`/lambdas/native calls — implemented 2026-11-03 and extended through 2026-12-10.
  [Debugger](DEBUGGER.md)
- **Package fetching + pinned `kernw` launcher (M13)** — implemented 2026-11-03; the launcher now
  also honours an explicit `tag=` pin and per-platform checksums (2026-12-16).
  [Distribution](DISTRIBUTION.md)
- **LSP** — hover, definition, inlay hints, signature help, references, rename, workspace folders,
  project-aware analysis, match quick fix — MVP 2026-11-02, extended through 2026-12-10.
  [LSP](LSP.md)
- **`kernc test`** (2026-11-01), **`kernc new`**, **`kernc doc`**, **`kernc run --watch`**,
  **`kernc wasm`** (WASI Preview 2 and browser via NetWasm, 2026-12-12) — all shipped.
  [WASM](WASM.md)

## Closed — language

- **`in` / `ref`** (`&T` / `*T`), including fields, statics and captures — implemented 2026-11-03
  (`ReferenceParameterTests`, examples 33/34).
- **`unit` identity** `===` / `!==` — implemented 2026-11-03.
- **Inlining and dead-function elimination at `-O2`** — implemented 2026-11-03.
- **Exact `MaxStack`** — implemented 2026-11-03.
- **Generic unions** — `type Option<T> = [Some<T>, Nothing]` and labelled `result<T[ok], E[error]>`
  from round 27 (M14).

## Closed — language and compiler proposals (2026-12-02)

- **Bindings in or-patterns** — every alternative binds the same names and types; mismatch is
  `KRN2115`; or-patterns also work after `is`. Implemented 2026-12-02
  (`OrPatternBindingTests`).
- **Named tuple literals** — `(lo = 1, hi = 10)` with `bounds.hi`; names must match a named expected
  type (`KRN2102`), duplicates are `KRN2101`, a single member needs the trailing comma (`PAR021`).
  Implemented 2026-12-02 (`NamedArgumentsAndTuplesTests`).
- **Structured concurrency** — `tasks.scope` owns child tasks, signals cooperative cancellation on
  the first failure and rethrows it after cleanup. Implemented 2026-12-09.
- **Match semantics and lexer diagnostics** — literal-valued constants as range bounds, unreachable
  arm detection, and precise `LEX005` spans with the rule name. Implemented 2026-12-02
  (`NumericDiagnosticTests`).
- **Named argument shorthand** — `connect(host:, port:)`; an unresolved name reports `KRN2103` on
  `host:`. Implemented 2026-12-02 (`NamedArgumentsAndTuplesTests`).
- **Match editor actions and shadowing diagnostics** — the `KRN2110` quick fix inserts missing arms
  (union variants, nullable cases, booleans, wildcard); a local that hides an imported module
  warns. Implemented (`KnownIssues` re-audited 2026-12-05, `LSP.md`).

## Closed — extensions to standard modules

- **`kern.config`** — `config.load<T>(path[, env_prefix])` binds defaults, file values and
  environment overrides to declared fields; errors name the field. Implemented 2026-12-09.
- **`kern.test`** — `for_all` runs properties with built-in generators, a reproducible seed and
  shrinking of failing inputs. Implemented 2026-12-09.
  [Property-based testing](TESTING.md)
- **`kern.path`** — `relative(base, target)` and `with_extension(path, extension)` (plus `ext`)
  implemented 2026-12-05. [API reference](api/Kern.Runtime.md)

See also `docs/REMAINING.md` for current limitations and the root `DECISIONS_NEEDED.md` for
questions that are still open.
