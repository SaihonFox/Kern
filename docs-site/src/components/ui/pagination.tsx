import { ChevronLeft, ChevronRight, MoreHorizontal } from "lucide-react";
import { cn } from "../../lib/cn";

export type PaginationProps = {
	page: number;
	totalPages: number;
	onChange: (page: number) => void;
	siblingCount?: number;
	className?: string;
};

function range(start: number, end: number) {
	return Array.from({ length: Math.max(0, end - start + 1) }, (_, index) => start + index);
}

function pagesFor(page: number, total: number, sibling: number): (number | "ellipsis")[] {
	const totalNumbers = sibling * 2 + 5;
	if (total <= totalNumbers) return range(1, total);
	const left = Math.max(page - sibling, 1);
	const right = Math.min(page + sibling, total);
	const showLeft = left > 2;
	const showRight = right < total - 1;

	if (!showLeft && showRight) return [...range(1, 3 + sibling * 2), "ellipsis", total];
	if (showLeft && !showRight) return [1, "ellipsis", ...range(total - (2 + sibling * 2), total)];
	return [1, "ellipsis", ...range(left, right), "ellipsis", total];
}

export function Pagination({ page, totalPages, onChange, siblingCount = 1, className }: PaginationProps) {
	const pages = pagesFor(page, totalPages, siblingCount);
	const button =
		"inline-flex h-8 min-w-8 items-center justify-center rounded-lg px-2 text-[13px] font-medium transition-colors";

	return (
		<nav aria-label="Pagination" className={cn("flex items-center gap-1", className)}>
			<button
				type="button"
				aria-label="Previous page"
				disabled={page <= 1}
				onClick={() => onChange(page - 1)}
				className={cn(button, "text-muted hover:bg-surface-2 hover:text-ink disabled:pointer-events-none disabled:opacity-40")}
			>
				<ChevronLeft className="size-4" />
			</button>
			{pages.map((item, index) =>
				item === "ellipsis" ? (
					<span key={`e-${index}`} className={cn(button, "text-muted")}>
						<MoreHorizontal className="size-4" />
					</span>
				) : (
					<button
						key={item}
						type="button"
						aria-current={item === page ? "page" : undefined}
						onClick={() => onChange(item)}
						className={cn(
							button,
							item === page
								? "bg-brand text-brand-ink shadow-sm"
								: "text-ink-soft hover:bg-surface-2 hover:text-ink",
						)}
					>
						{item}
					</button>
				),
			)}
			<button
				type="button"
				aria-label="Next page"
				disabled={page >= totalPages}
				onClick={() => onChange(page + 1)}
				className={cn(button, "text-muted hover:bg-surface-2 hover:text-ink disabled:pointer-events-none disabled:opacity-40")}
			>
				<ChevronRight className="size-4" />
			</button>
		</nav>
	);
}
