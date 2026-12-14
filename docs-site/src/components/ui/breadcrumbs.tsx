import { ChevronRight } from "lucide-react";
import { Link } from "react-router-dom";
import { cn } from "../../lib/cn";

export type Crumb = {
	label: string;
	href?: string;
};

export function Breadcrumbs({ items, className }: { items: Crumb[]; className?: string }) {
	return (
		<nav aria-label="Breadcrumb" className={cn("flex items-center gap-1 text-[13px]", className)}>
			{items.map((item, index) => {
				const last = index === items.length - 1;
				return (
					<span key={`${item.label}-${index}`} className="flex items-center gap-1">
						{index > 0 && <ChevronRight className="size-3.5 text-muted/60" />}
						{last || !item.href ? (
							<span className={last ? "font-medium text-ink" : "text-muted"} aria-current={last ? "page" : undefined}>
								{item.label}
							</span>
						) : (
							<Link to={item.href} className="text-muted transition-colors hover:text-ink">
								{item.label}
							</Link>
						)}
					</span>
				);
			})}
		</nav>
	);
}
