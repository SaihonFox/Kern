# Kern docs site

A Vite + React + TypeScript + Tailwind CSS 4 documentation site for Kern.
It ships the component gallery, the language guides, the standard library, CLI
and debugger reference, and the changelog. Every UI surface used by the site is
rendered, documented and shipped with copyable examples.

## Run

```bash
cd docs-site
npm install
npm run dev      # http://localhost:5173
npm run build    # type-check + production build into dist/
npm run preview  # serve the production build
```

## Source documents and checks

Run the npm scripts from this directory in a full Kern checkout. Before dev, typecheck
and build, `generate.mjs` reads the API catalog, specification, language changelog,
manuals and example projects. Restart dev after editing these inputs. Generated JSON
in `src/generated/` is ignored. Add new API files to the route list in the generator.
For project listings the generator appends the contents of `expected.out` as
Kern comments to the entry point. For projects without a golden file, maintain
verified runs or environment-dependent output templates in `sample-output.json`.
Keys are project names or paths relative to `examples/` for secondary programs.
Only include public sample code in the numbered and architecture example directories.

Production builds also render every documentation page in memory with
`check-links.mjs`. Missing local files, internal routes, section anchors or sidebar
targets fail the build. External HTTP availability is outside this check.

## Layout

```
src/
  components/ui/       primitives (button, input, dialog, …) — one file each
  components/layout/   header, footer, command palette, theme toggle
  components/motion/   reveal, aurora, spotlight, count-up, typing
  components/gallery/  example preview, card, props table
  components/docs/     documentation layout and table of contents
  gallery/entries/     gallery data: examples + props per component
  content/docs/        documentation, one page per file
    types.ts           DocMeta / DocPage shapes
    shared.tsx         shared snippets and the CardLink helper
    meta.ts            page metadata, table of contents and sidebar order
    index.ts           lazy body registry + docsBySlug
    getting-started/   introduction, installation, quick start
    language/          syntax, types, functions, units, generics, patterns,
                       modules, attributes, async, concurrency, reflection,
                       interop, testing
    project/           project model, libraries, WebAssembly, distribution,
                       capabilities
    reference/         standard library, CLI, debugger, language server,
                       performance
    ui/                component system guide
  content/changelog.tsx      curated changelog rendering
  content/changelog-data.ts  changelog entries and month helpers
  pages/               route components
  styles/index.css     design tokens, keyframes, code theme
  lib/                 cn(), theme, i18n, highlighter, dismiss hooks
```

Documentation pages are code-split: `meta.ts` holds only titles, descriptions and the table of contents, while each page body is loaded on demand through the registry in `content/docs/index.ts`. The command palette and document titles therefore stay fast without downloading every page.

## Theming

All colours live in `:root` / `.dark` CSS variables in `src/styles/index.css`
and are exposed to Tailwind through `@theme inline`. Change `--brand`, `--canvas`
and friends to restyle the whole site. Components never hard-code colours.

## Adding a docs page

1. Create `src/content/docs/<section>/<slug>.tsx` exporting a `Body` component
   (copy the shape of an existing page; JSX only, `h2`/`h3` ids for anchors).
   Verify every Kern snippet with `kernc` first.
2. Add the page metadata and its table of contents to
   `src/content/docs/meta.ts`, and place it in the sidebar order: the first
   entry with slug `""` is the docs landing page.
3. Register the lazy body in `src/content/docs/index.ts` under the same slug.
4. Run `npm run build`; a missing body registration throws at startup.

## Adding a component

1. Create `src/components/ui/name.tsx` using token utilities only.
2. Add an entry to `src/gallery/entries/<category>.tsx` with live examples and a
   props table. `src/gallery/registry.ts` aggregates the category files, so no
   other registration is needed.
3. Run `npm run build` — it type-checks the project.

## Notes

- The palette is dark-first; the toggle stores the choice in `localStorage`.
- `⌘K` / `Ctrl+K` opens the search palette.
- Motion respects `prefers-reduced-motion`.
- The Kern tokenizer is local (`src/lib/highlight.ts`); no heavy highlighter is
  bundled.
- Routing is client-side. On a static host, rewrite unknown paths to
  `index.html` (SPA fallback), otherwise a hard refresh on `/docs/types` returns
  404. GitHub Pages needs a `404.html` copy of `index.html`; Netlify and Vercel
  do this with a single rewrite rule.
