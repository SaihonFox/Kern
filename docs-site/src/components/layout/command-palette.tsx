import { AnimatePresence, motion } from "motion/react";
import { ArrowUpRight, Boxes, CornerDownLeft, FileText, Search } from "lucide-react";
import { useEffect, useMemo, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { cn } from "../../lib/cn";
import { docPages } from "../../content/docs";
import { registry } from "../../gallery/registry";
import { Kbd } from "../ui/kbd";

type Result = {
	id: string;
	label: string;
	description: string;
	href: string;
	group: "Components" | "Documentation";
	icon: "component" | "doc";
};

const guides: Result[] = docPages.filter(page => !["Manuals", "Examples", "API"].includes(page.eyebrow))
	.flatMap(page => page.toc.map(({ id, label }) => ({
		id: page.slug + "#" + id, label, description: page.title,
		href: (page.slug ? "/docs/" + page.slug : "/docs") + "#" + id,
		group: "Documentation" as const, icon: "doc" as const,
	})));

const results: Result[] = [
	...registry.map((entry) => ({
		id: `component-${entry.slug}`,
		label: entry.name,
		description: entry.description,
		href: `/components/${entry.slug}`,
		group: "Components" as const,
		icon: "component" as const,
	})),
	...docPages.map((page) => ({
		id: `doc-${page.slug || "introduction"}`,
		label: page.title,
		description: page.description,
		href: page.slug ? `/docs/${page.slug}` : "/docs",
		group: "Documentation" as const,
		icon: "doc" as const,
	})),
];

export function CommandPalette({ open, onClose }: { open: boolean; onClose: () => void }) {
	const [sections, setSections] = useState<Result[]>([]);
	const [query, setQuery] = useState("");
	const [active, setActive] = useState(0);
	const inputRef = useRef<HTMLInputElement>(null);
	const listRef = useRef<HTMLDivElement>(null);
	const navigate = useNavigate();

	useEffect(() => {
		if (!open || sections.length) return;
		void import("../../generated/search.json").then(({ default: items }) => {
			setSections(items.map(item => ({
				...item, id: item.href, group: "Documentation", icon: "doc",
			})));
		});
	}, [open, sections.length]);

	const filtered = useMemo(() => {
		const term = query.trim().toLowerCase();
		if (!term) return results.slice(0, 12);
		return [...results, ...guides, ...sections]
			.filter(
				(item) =>
					item.label.toLowerCase().includes(term) ||
					item.description.toLowerCase().includes(term) ||
					item.group.toLowerCase().includes(term),
			)
			.sort((a, b) => {
				const rank = (item: Result) => {
					const label = item.label.toLowerCase();
					if (label === term) return 0;
					if (label.startsWith(term)) return 1;
					return label.includes(term) ? 2 : 3;
				};
				return rank(a) - rank(b);
			})
			.slice(0, 14);
	}, [query, sections]);

	useEffect(() => {
		if (!open) return;
		setQuery("");
		setActive(0);
		const timer = window.setTimeout(() => inputRef.current?.focus(), 40);
		return () => window.clearTimeout(timer);
	}, [open]);

	useEffect(() => {
		setActive(0);
	}, [query]);

	useEffect(() => {
		if (!open) return;
		const onKey = (event: KeyboardEvent) => {
			if (event.key === "Escape") {
				onClose();
				return;
			}
			if (event.key === "ArrowDown") {
				event.preventDefault();
				setActive((index) => Math.max(0, Math.min(index + 1, filtered.length - 1)));
			}
			if (event.key === "ArrowUp") {
				event.preventDefault();
				setActive((index) => Math.max(index - 1, 0));
			}
			if (event.key === "Enter") {
				const item = filtered[active];
				if (item) {
					navigate(item.href);
					onClose();
				}
			}
		};
		window.addEventListener("keydown", onKey);
		return () => window.removeEventListener("keydown", onKey);
	}, [open, filtered, active, navigate, onClose]);

	useEffect(() => {
		if (!open) return;
		const previous = document.body.style.overflow;
		document.body.style.overflow = "hidden";
		return () => {
			document.body.style.overflow = previous;
		};
	}, [open]);

	return (
		<AnimatePresence>
			{open && (
				<div className="fixed inset-0 z-[90] flex items-start justify-center p-4 pt-[10vh]">
					<motion.div
						initial={{ opacity: 0 }}
						animate={{ opacity: 1 }}
						exit={{ opacity: 0 }}
						transition={{ duration: 0.15 }}
						onClick={onClose}
						className="absolute inset-0 bg-black/50 backdrop-blur-sm"
					/>
					<motion.div
						initial={{ opacity: 0, y: -12, scale: 0.98 }}
						animate={{ opacity: 1, y: 0, scale: 1 }}
						exit={{ opacity: 0, y: -8, scale: 0.98 }}
						transition={{ type: "spring", stiffness: 420, damping: 34 }}
						className="relative z-10 w-full max-w-xl overflow-hidden rounded-2xl border border-line bg-canvas-elevated shadow-[0_40px_120px_-30px_rgba(0,0,0,0.8)]"
						role="dialog"
						aria-modal="true"
						aria-label="Search"
					>
						<div className="flex items-center gap-3 border-b border-line px-4">
							<Search className="size-4 shrink-0 text-muted" />
							<input
								ref={inputRef}
								value={query}
								onChange={(event) => setQuery(event.target.value)}
								placeholder="Search docs and components…"
								className="h-12 w-full bg-transparent text-sm text-ink outline-none placeholder:text-muted/70"
							/>
							<Kbd>Esc</Kbd>
						</div>
						<div ref={listRef} className="max-h-[52vh] overflow-y-auto p-2">
							{filtered.length === 0 && (
								<p className="px-3 py-8 text-center text-sm text-muted">
									Nothing found. Try “button”, “toast” or “quick start”.
								</p>
							)}
							{filtered.map((item, index) => {
								const groupStart = index === 0 || filtered[index - 1]?.group !== item.group;
								const isActive = index === active;
								return (
									<div key={item.id}>
										{groupStart && (
											<p className="px-3 pb-1 pt-3 text-[10px] font-semibold uppercase tracking-wider text-muted">
												{item.group}
											</p>
										)}
										<button
											type="button"
											onMouseEnter={() => setActive(index)}
											onClick={() => {
												navigate(item.href);
												onClose();
											}}
											className={cn(
												"flex w-full items-center gap-3 rounded-lg px-3 py-2 text-left transition-colors",
												isActive ? "bg-surface-2" : "hover:bg-surface-2/60",
											)}
										>
											<span className="inline-flex size-7 shrink-0 items-center justify-center rounded-md border border-line bg-canvas text-muted">
												{item.icon === "component" ? <Boxes className="size-3.5" /> : <FileText className="size-3.5" />}
											</span>
											<span className="min-w-0 flex-1">
												<span className="block truncate text-[13px] font-medium text-ink">{item.label}</span>
												<span className="block truncate text-[11px] text-muted">{item.description}</span>
											</span>
											{isActive ? (
												<CornerDownLeft className="size-3.5 shrink-0 text-muted" />
											) : (
												<ArrowUpRight className="size-3.5 shrink-0 text-muted opacity-0" />
											)}
										</button>
									</div>
								);
							})}
						</div>
						<div className="flex items-center justify-between border-t border-line bg-surface-2/40 px-4 py-2 text-[10px] text-muted">
							<span className="flex items-center gap-2">
								<Kbd>↑</Kbd>
								<Kbd>↓</Kbd>
								navigate
							</span>
							<span className="flex items-center gap-2">
								<Kbd>↵</Kbd>
								open
								<span className="mx-1 opacity-40">·</span>
								<Kbd>Esc</Kbd>
								close
							</span>
						</div>
					</motion.div>
				</div>
			)}
		</AnimatePresence>
	);
}
