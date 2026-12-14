import { Link } from "react-router-dom";
import { cn } from "../../lib/cn";

export function Logo({ className, compact = false }: { className?: string; compact?: boolean }) {
	return (
		<Link to="/" className={cn("group flex items-center gap-2.5", className)} aria-label="Kern home">
			<span className="relative inline-flex size-8 items-center justify-center rounded-lg border border-line bg-surface-2">
				<svg viewBox="0 0 32 32" className="size-5" fill="none" aria-hidden>
					<path d="M9 6v20" stroke="var(--brand)" strokeWidth="3.4" strokeLinecap="round" />
					<path
						d="M24 6 12.5 16.5 24 26"
						stroke="var(--brand)"
						strokeWidth="3.4"
						strokeLinecap="round"
						strokeLinejoin="round"
					/>
				</svg>
				<span className="absolute inset-0 -z-10 rounded-lg bg-brand/20 opacity-0 blur-md transition-opacity group-hover:opacity-100" />
			</span>
			{!compact && (
				<span className="flex items-baseline gap-1.5">
					<span className="text-[15px] font-semibold tracking-tight text-ink">kern</span>
					<span className="rounded border border-line bg-surface-2 px-1 font-mono text-[9px] uppercase tracking-wider text-muted">
						lang
					</span>
				</span>
			)}
		</Link>
	);
}
