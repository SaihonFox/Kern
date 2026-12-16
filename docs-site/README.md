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

## Layout

```
src/
  components/ui/       primitives (button, input, dialog, …) — one file each
  components/layout/   header, footer, command palette, theme toggle
  components/motion/   reveal, aurora, spotlight, count-up, typing
  components/gallery/  example preview, card, props table
  components/docs/     documentation layout and table of contents
  gallery/entries/     gallery data: examples + props per component
  content/docs.tsx     documentation pages
  content/changelog.tsx curated changelog page (data + rendering)
  pages/               route components
  styles/index.css     design tokens, keyframes, code theme
  lib/                 cn(), theme, i18n, highlighter, dismiss hooks
```

## Theming

All colours live in `:root` / `.dark` CSS variables in `src/styles/index.css`
and are exposed to Tailwind through `@theme inline`. Change `--brand`, `--canvas`
and friends to restyle the whole site. Components never hard-code colours.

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
