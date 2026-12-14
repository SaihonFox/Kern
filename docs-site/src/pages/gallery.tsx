import { AnimatePresence, motion } from "motion/react";
import { Boxes, Search, SlidersHorizontal, X } from "lucide-react";
import { useMemo, useState } from "react";
import { ComponentCard } from "../components/gallery/component-card";
import { Reveal } from "../components/motion/reveal";
import { Badge } from "../components/ui/badge";
import { Button } from "../components/ui/button";
import { ButtonLink } from "../components/ui/button-link";
import { Input } from "../components/ui/input";
import { registry } from "../gallery/registry";
import { CATEGORIES, type GalleryCategory } from "../gallery/types";
import { cn } from "../lib/cn";

type Filter = GalleryCategory | "All";

export function GalleryPage() {
	const [query, setQuery] = useState("");
	const [category, setCategory] = useState<Filter>("All");

	const counts = useMemo(() => {
		const map = new Map<Filter, number>([["All", registry.length]]);
		for (const item of CATEGORIES) map.set(item, registry.filter((entry) => entry.category === item).length);
		return map;
	}, []);

	const filtered = useMemo(() => {
		const term = query.trim().toLowerCase();
		return registry.filter((entry) => {
			const matchesCategory = category === "All" || entry.category === category;
			const matchesTerm =
				!term ||
				entry.name.toLowerCase().includes(term) ||
				entry.description.toLowerCase().includes(term) ||
				entry.tags.some((tag) => tag.includes(term));
			return matchesCategory && matchesTerm;
		});
	}, [query, category]);

	return (
		<div className="relative">
			<div className="absolute inset-x-0 top-0 h-[420px] grid-bg opacity-60" />
			<div className="container-page relative pb-24 pt-14">
				<Reveal>
					<div className="flex items-center gap-2">
						<Badge variant="brand" dot>
							{registry.length} components
						</Badge>
						<Badge variant="outline">{registry.reduce((sum, entry) => sum + entry.examples.length, 0)} live examples</Badge>
						<Badge variant="outline">dark / light</Badge>
					</div>
					<h1 className="mt-4 text-balance text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
						The component <span className="text-gradient-brand">gallery</span>
					</h1>
					<p className="mt-4 max-w-2xl text-[15px] leading-relaxed text-muted">
						Every surface on this site, documented in place. Each component ships with live examples, the exact source
						shown next to it, and a props table. Tokens are CSS variables, so the whole palette can change in one file.
					</p>
				</Reveal>

				<div className="sticky top-14 z-30 mt-8 -mx-2 rounded-xl border border-line bg-canvas/85 px-2 py-2 backdrop-blur-xl sm:-mx-1">
					<div className="flex flex-col gap-2 sm:flex-row sm:items-center">
						<div className="relative flex-1">
							<Input
								inputSize="sm"
								value={query}
								onChange={(event) => setQuery(event.target.value)}
								placeholder="Search components, tags, props…"
								leading={<Search className="size-3.5" />}
								aria-label="Search components"
							/>
							{query && (
								<button
									type="button"
									onClick={() => setQuery("")}
									aria-label="Clear search"
									className="absolute right-2 top-1/2 -translate-y-1/2 rounded p-1 text-muted hover:text-ink"
								>
									<X className="size-3.5" />
								</button>
							)}
						</div>
						<div className="flex items-center gap-1 overflow-x-auto no-scrollbar">
							<SlidersHorizontal className="mr-1 hidden size-3.5 shrink-0 text-muted sm:block" />
							{(["All", ...CATEGORIES] as Filter[]).map((item) => {
								const active = item === category;
								return (
									<button
										key={item}
										type="button"
										onClick={() => setCategory(item)}
										className={cn(
											"relative flex shrink-0 items-center gap-1.5 rounded-lg px-2.5 py-1.5 text-[12px] font-medium transition-colors",
											active ? "text-brand-ink" : "text-muted hover:text-ink",
										)}
									>
										{active && (
											<motion.span
												layoutId="gallery-filter"
												className="absolute inset-0 rounded-lg bg-brand"
												transition={{ type: "spring", stiffness: 420, damping: 34 }}
											/>
										)}
										<span className="relative z-10">{item}</span>
										<span className={cn("relative z-10 font-mono text-[10px]", active ? "text-brand-ink/70" : "text-muted/60")}>
											{counts.get(item) ?? 0}
										</span>
									</button>
								);
							})}
						</div>
					</div>
				</div>

				<motion.div layout className="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
					<AnimatePresence mode="popLayout">
						{filtered.map((entry) => (
							<motion.div
								key={entry.slug}
								layout
								initial={{ opacity: 0, scale: 0.97 }}
								animate={{ opacity: 1, scale: 1 }}
								exit={{ opacity: 0, scale: 0.97 }}
								transition={{ duration: 0.22, ease: "easeOut" }}
							>
								<ComponentCard entry={entry} />
							</motion.div>
						))}
					</AnimatePresence>
				</motion.div>

				{filtered.length === 0 && (
					<div className="mt-16 flex flex-col items-center gap-3 rounded-2xl border border-dashed border-line py-16 text-center">
						<span className="inline-flex size-11 items-center justify-center rounded-xl border border-line bg-surface text-muted">
							<Boxes className="size-5" />
						</span>
						<p className="text-sm font-medium text-ink">No component matches “{query}”</p>
						<p className="max-w-xs text-xs text-muted">Try a broader word such as “input”, “menu” or “toast”.</p>
						<Button
							size="sm"
							variant="secondary"
							onClick={() => {
								setQuery("");
								setCategory("All");
							}}
						>
							Reset filters
						</Button>
					</div>
				)}

				<div className="mt-16 flex flex-col items-start justify-between gap-4 rounded-2xl border border-line bg-surface p-5 sm:flex-row sm:items-center">
					<div>
						<p className="text-sm font-semibold text-ink">How components are built</p>
						<p className="mt-1 text-[13px] text-muted">
							Design tokens, motion rules and the recipe for adding a new entry.
						</p>
					</div>
					<ButtonLink to="/docs/components" variant="outline" trailing={<Boxes className="size-4" />}>
						Read the guide
					</ButtonLink>
				</div>
			</div>
		</div>
	);
}
