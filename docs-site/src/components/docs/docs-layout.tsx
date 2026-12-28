import { ArrowLeft, ArrowRight, ChevronDown } from "lucide-react";
import { motion, useReducedMotion } from "motion/react";
import { Suspense, useEffect, useRef, useState } from "react";
import { Link, useLocation } from "react-router-dom";
import { cn } from "../../lib/cn";
import { docPages, docsNav, type DocPage } from "../../content/docs";
import { Badge } from "../ui/badge";
import { Breadcrumbs } from "../ui/breadcrumbs";

function useActiveHeading(ids: string[]) {
	const [active, setActive] = useState(ids[0] ?? "");
	const key = ids.join(",");

	useEffect(() => {
		let frame = 0;
		const update = () => {
			frame = 0;
			let current = ids[0] ?? "";
			for (const id of ids) {
				const element = document.getElementById(id);
				if (!element) continue;
				if (element.getBoundingClientRect().top <= 130) current = id;
				else break;
			}
			setActive(current);
		};
		const schedule = () => {
			if (frame === 0) frame = window.requestAnimationFrame(update);
		};
		update();
		window.addEventListener("scroll", schedule, { passive: true });
		window.addEventListener("resize", schedule);
		return () => {
			window.removeEventListener("scroll", schedule);
			window.removeEventListener("resize", schedule);
			if (frame !== 0) window.cancelAnimationFrame(frame);
		};
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [key]);

	return active;
}

function Sidebar({ activeSlug }: { activeSlug: string }) {
	return (
		<nav aria-label="Documentation" className="space-y-6">
			{docsNav.map((group) => (
				<div key={group.title}>
					<p className="mb-2 px-2 text-[10px] font-semibold uppercase tracking-wider text-muted">{group.title}</p>
					<ul className="space-y-0.5 border-l border-line">
						{group.items.map((item) => {
							if (item.soon || item.slug === undefined) {
								return (
									<li key={item.label} className="flex items-center justify-between gap-2 py-1.5 pl-3 pr-1 text-[13px] text-muted/60">
										{item.label}
										<Badge size="sm" className="bg-transparent text-[9px] text-muted/70">
											soon
										</Badge>
									</li>
								);
							}
							const active = item.slug === activeSlug;
							return (
								<li key={item.label}>
									<Link
										to={item.slug ? `/docs/${item.slug}` : "/docs"}
										aria-current={active ? "page" : undefined}
										className={cn(
											"-ml-px flex border-l-2 py-1.5 pl-3 pr-1 text-[13px] transition-colors",
											active
												? "border-brand font-medium text-ink"
												: "border-transparent text-muted hover:border-line-strong hover:text-ink",
										)}
									>
										{item.label}
									</Link>
								</li>
							);
						})}
					</ul>
				</div>
			))}
		</nav>
	);
}

function Toc({ page, active }: { page: DocPage; active: string }) {
	const containerRef = useRef<HTMLDivElement>(null);
	const linkRefs = useRef<Record<string, HTMLAnchorElement | null>>({});
	const reduceMotion = useReducedMotion();
	const [marker, setMarker] = useState<{ top: number; height: number } | null>(null);
	const [settled, setSettled] = useState(false);

	useEffect(() => {
		const measure = () => {
			const link = linkRefs.current[active];
			if (!link) {
				setMarker(null);
				return;
			}
			const top = link.offsetTop;
			const panel = containerRef.current?.parentElement;
			if (panel && (top < panel.scrollTop || top > panel.scrollTop + panel.clientHeight - 65)) {
				panel.scrollTop = top - panel.clientHeight / 2;
			}
			const height = link.offsetHeight;
			setMarker((previous) =>
				previous && previous.top === top && previous.height === height ? previous : { top, height },
			);
		};
		measure();
		window.addEventListener("resize", measure);
		const container = containerRef.current;
		if (!container || typeof ResizeObserver === "undefined") {
			return () => window.removeEventListener("resize", measure);
		}
		const observer = new ResizeObserver(measure);
		observer.observe(container);
		return () => {
			window.removeEventListener("resize", measure);
			observer.disconnect();
		};
	}, [active, page.slug]);

	useEffect(() => {
		if (settled || !marker) return;
		const frame = window.requestAnimationFrame(() => setSettled(true));
		return () => window.cancelAnimationFrame(frame);
	}, [settled, marker]);

	useEffect(() => {
		setSettled(false);
	}, [page.slug]);

	const transition =
		!settled || reduceMotion ? { duration: 0 } : { type: "spring" as const, stiffness: 380, damping: 38, mass: 0.6 };

	return (
		<div className="sticky top-20 max-h-[calc(100vh-7rem)] overflow-y-auto pb-6">
			<p className="mb-3 text-[10px] font-semibold uppercase tracking-wider text-muted">On this page</p>
			<div ref={containerRef} className="relative border-l border-line">
				<motion.span
					aria-hidden
					initial={false}
					animate={marker ? { y: marker.top, height: marker.height, opacity: 1 } : { opacity: 0 }}
					transition={transition}
					className="absolute -left-px top-0 w-[2px] rounded-full bg-ink shadow-[0_0_8px_rgba(11,16,21,0.45)] dark:bg-white dark:shadow-[0_0_10px_rgba(255,255,255,0.7)]"
				/>
				<ul className="py-0.5">
					{page.toc.map((item) => {
						const isActive = active === item.id;
						const nested = item.level === 3;
						return (
							<li key={item.id}>
								<a
									ref={(node) => {
										linkRefs.current[item.id] = node;
									}}
									href={`#${item.id}`}
									aria-current={isActive ? "location" : undefined}
									className={cn(
										"block leading-snug transition-colors",
										nested ? "py-0.5 pl-6 text-[11.5px]" : "py-1 pl-3 text-[12px]",
										isActive
											? nested
												? "text-brand"
												: "font-medium text-brand [text-shadow:0_0_10px_color-mix(in_oklab,var(--brand)_45%,transparent)]"
											: "text-muted hover:text-ink",
									)}
								>
									{item.label}
								</a>
							</li>
						);
					})}
				</ul>
			</div>
		</div>
	);
}

function ArticleAnchor() {
	const { pathname, hash } = useLocation();
	useEffect(() => {
		if (hash) {
			let id = hash.slice(1);
			try { id = decodeURIComponent(id); } catch { /* Сохраняем исходный фрагмент. */ }
			document.getElementById(id)?.scrollIntoView();
		}
	}, [pathname, hash]);
	return null;
}

export function DocsLayout({ page }: { page: DocPage }) {
	const sidebar = useRef<HTMLDivElement>(null);
	useEffect(() => {
		const panel = sidebar.current;
		const link = panel?.querySelector("a[aria-current]");
		if (!panel || !link || !panel.clientHeight) return;
		const offset = link.getBoundingClientRect().top - panel.getBoundingClientRect().top;
		if (offset > panel.clientHeight - 40) panel.scrollTop = offset - panel.clientHeight / 2;
	}, [page.slug]);
	const active = useActiveHeading(page.toc.map((item) => item.id));
	const index = docPages.findIndex((item) => item.slug === page.slug);
	const previous = index > 0 ? docPages[index - 1] : undefined;
	const next = index >= 0 && index < docPages.length - 1 ? docPages[index + 1] : undefined;

	return (
		<div className="container-page">
			<div className="gap-10 py-10 lg:grid lg:grid-cols-[210px_minmax(0,1fr)] xl:grid-cols-[210px_minmax(0,1fr)_190px]">
				<aside className="hidden lg:block">
					<div ref={sidebar} className="sticky top-20 max-h-[calc(100vh-6rem)] overflow-y-auto pb-10 pr-2">
						<Sidebar activeSlug={page.eyebrow === "Examples" ? "examples" : page.slug} />
					</div>
				</aside>

				<article className="min-w-0">
					<details className="group mb-6 rounded-xl border border-line bg-surface lg:hidden">
						<summary className="flex cursor-pointer list-none items-center justify-between px-4 py-3 text-sm font-medium text-ink">
							Documentation menu
							<ChevronDown className="size-4 text-muted transition-transform group-open:rotate-180" />
						</summary>
						<div className="border-t border-line p-3">
							<Sidebar activeSlug={page.eyebrow === "Examples" ? "examples" : page.slug} />
						</div>
					</details>

					<Breadcrumbs items={[{ label: "Docs", href: "/docs" }, { label: page.eyebrow }, { label: page.title }]} />
					<p className="mt-6 text-[11px] font-semibold uppercase tracking-[0.14em] text-brand">{page.eyebrow}</p>
					<h1 className="mt-2 text-3xl font-semibold tracking-tight text-ink sm:text-4xl">{page.title}</h1>
					<p className="mt-3 max-w-2xl text-[15px] leading-relaxed text-muted">{page.description}</p>

					<div className="prose-kern mt-8 min-w-0">
						<Suspense fallback={<p className="text-sm text-muted">Loading…</p>}>
							<page.Body />
							<ArticleAnchor />
						</Suspense>
					</div>

					<div className="mt-14 grid gap-3 border-t border-line pt-6 sm:grid-cols-2">
						{previous ? (
							<Link
								to={previous.slug ? `/docs/${previous.slug}` : "/docs"}
								className="group rounded-xl border border-line bg-surface p-4 transition-colors hover:border-line-strong"
							>
								<span className="flex items-center gap-1.5 text-[11px] text-muted">
									<ArrowLeft className="size-3.5" /> Previous
								</span>
								<span className="mt-1 block text-[13px] font-medium text-ink group-hover:text-brand">{previous.title}</span>
							</Link>
						) : (
							<span />
						)}
						{next && (
							<Link
								to={next.slug ? `/docs/${next.slug}` : "/docs"}
								className="group rounded-xl border border-line bg-surface p-4 text-right transition-colors hover:border-line-strong sm:text-right"
							>
								<span className="flex items-center justify-end gap-1.5 text-[11px] text-muted">
									Next <ArrowRight className="size-3.5" />
								</span>
								<span className="mt-1 block text-[13px] font-medium text-ink group-hover:text-brand">{next.title}</span>
							</Link>
						)}
					</div>
				</article>

				<aside className="hidden xl:block">
					<Toc page={page} active={active} />
				</aside>
			</div>
		</div>
	);
}
