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
