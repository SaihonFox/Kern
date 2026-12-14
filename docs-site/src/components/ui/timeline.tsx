import { Check } from "lucide-react";
import type { ReactNode } from "react";
import { cn } from "../../lib/cn";

export type TimelineItem = {
	title: string;
	description?: string;
	time?: string;
	icon?: ReactNode;
	done?: boolean;
	active?: boolean;
};

export function Timeline({ items, className }: { items: TimelineItem[]; className?: string }) {
	return (
		<ol className={cn("relative space-y-1", className)}>
			{items.map((item, index) => {
				const last = index === items.length - 1;
				return (
					<li key={item.title} className="relative flex gap-3.5 pb-5 last:pb-0">
						{!last && <span className="absolute left-[11px] top-7 h-[calc(100%-1.75rem)] w-px bg-line" />}
						<span
							className={cn(
								"relative z-10 mt-0.5 inline-flex size-6 shrink-0 items-center justify-center rounded-full border text-[10px]",
								item.done
									? "border-brand bg-brand text-brand-ink"
									: item.active
										? "border-brand bg-brand-soft text-brand"
										: "border-line bg-surface-2 text-muted",
							)}
						>
							{item.done ? <Check className="size-3" strokeWidth={3} /> : (item.icon ?? index + 1)}
						</span>
						<div className="min-w-0 flex-1">
							<div className="flex items-baseline justify-between gap-3">
								<p className={cn("text-[13px] font-medium", item.active || item.done ? "text-ink" : "text-ink-soft")}>
									{item.title}
								</p>
								{item.time && <span className="shrink-0 font-mono text-[10px] text-muted">{item.time}</span>}
							</div>
							{item.description && <p className="mt-0.5 text-xs leading-relaxed text-muted">{item.description}</p>}
						</div>
					</li>
				);
			})}
		</ol>
	);
}
