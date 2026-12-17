import { Boxes, Compass } from "lucide-react";
import { Badge } from "../../../components/ui/badge";
import { CodeBlock } from "../../../components/ui/code-block";
import { Kbd } from "../../../components/ui/kbd";
import { registry } from "../../../gallery/registry";
import { CardLink } from "../shared";

export function Body() {
	return (
		<>
			<h2 id="tokens">Design tokens</h2>
			<p>
				Every colour, radius and font comes from CSS custom properties declared in{" "}
				<code>src/styles/index.css</code> and exposed to Tailwind through <code>@theme inline</code>. The{" "}
				<code>.dark</code> class on <code>&lt;html&gt;</code> switches the palette; no component hard-codes a colour.
			</p>
			<ul>
				<li>
					<code>canvas / surface / surface-2</code> — page and layer backgrounds.
				</li>
				<li>
					<code>ink / ink-soft / muted</code> — text hierarchy.
				</li>
				<li>
					<code>brand / accent / violet</code> — accents; <code>danger</code> and <code>warning</code> for states.
				</li>
				<li>
					<code>line / line-strong</code> — borders and dividers.
				</li>
			</ul>
			<CodeBlock
				filename="src/styles/index.css"
				code={`.dark {
\t--canvas: #07080a;
\t--surface: #0d1013;
\t--ink: #f1f4f5;
\t--brand: #3ecf8e;
\t--line: #1c2226;
}`}
			/>

			<h2 id="theming">Theming</h2>
			<p>
				Restyling the site means editing tokens, not components. Change <code>--brand</code> in{" "}
				<code>:root</code> for the light theme and again in <code>.dark</code> for the dark one; every{" "}
				<code>bg-brand</code>, <code>text-brand</code> and <code>border-brand</code> utility follows.
			</p>
			<CodeBlock
				filename="src/styles/index.css"
				code={`:root {
\t--brand: #0fa968;
\t--brand-soft: #e4f7ee;
}

.dark {
\t--brand: #3ecf8e;
\t--brand-soft: #0c2a1c;
}`}
			/>
			<p>
				To add a token, declare it in both palettes and map it in <code>@theme inline</code> so Tailwind can see
				it:
			</p>
			<CodeBlock
				filename="src/styles/index.css"
				code={`:root { --ocean: #0284c7; }
.dark { --ocean: #38bdf8; }

@theme inline {
\t--color-ocean: var(--ocean);
}`}
			/>
			<p>
				After that <code>text-ocean</code>, <code>bg-ocean/10</code> and <code>ring-ocean</code> exist. Derived
				surfaces use <code>color-mix(in oklab, …)</code>, so a new accent blends correctly in both themes.
			</p>

			<h2 id="motion">Motion</h2>
			<p>
				Animations are deliberately short: 150–300 ms for interactions, 500–700 ms for reveals. Layouts use spring
				transitions from <code>motion/react</code>; ambient effects (aurora, marquee, typing) are CSS or a single
				interval. All of them respect <code>prefers-reduced-motion</code>.
			</p>
			<ul>
				<li>
					<strong>Tabs and segmented controls</strong> share a <code>layoutId</code> indicator.
				</li>
				<li>
					<strong>Dialogs and toasts</strong> enter with a spring and leave with a short fade.
				</li>
				<li>
					<strong>Scroll reveals</strong> use <code>whileInView</code> with a negative margin so content appears just
					before it reaches the viewport.
				</li>
			</ul>

			<h2 id="gallery">Gallery</h2>
			<p>
				The gallery is data-driven. Each entry lists examples (live render + the source shown next to it) and a props
				table. Open it to browse all {registry.length} components:
			</p>
			<div className="mt-4 grid gap-3 sm:grid-cols-2">
				<CardLink to="/components" title="Component gallery" description="Filter by category, search by name, open live examples." icon={<Boxes className="size-4" />} />
				<CardLink to="/components/button" title="Start with Button" description="Variants, sizes, icons and loading states." icon={<Compass className="size-4" />} />
			</div>

			<h2 id="adding">Adding a component</h2>
			<ol>
				<li>
					Create <code>src/components/ui/name.tsx</code> and use only token utilities.
				</li>
				<li>
					Add an entry in <code>src/gallery/entries/&lt;category&gt;.tsx</code> with at least two examples and a props
					table.
				</li>
				<li>
					Check both themes and the 360 px layout. Run <code>npm run build</code> — it type-checks as well.
				</li>
			</ol>
			<p className="flex items-center gap-2">
				<Badge variant="brand">Tip</Badge> Press <Kbd>⌘</Kbd> <Kbd>K</Kbd> anywhere to jump to a component.
			</p>
		</>
	);
}
