import { Plus } from "lucide-react";
import { useState, type ReactNode } from "react";
import { cn } from "../../lib/cn";

export type AccordionItem = {
	id: string;
	title: string;
	content: ReactNode;
	icon?: ReactNode;
};

export type AccordionProps = {
	items: AccordionItem[];
	defaultOpen?: string | null;
	allowMultiple?: boolean;
	className?: string;
};

export function Accordion({ items, defaultOpen = null, allowMultiple = false, className }: AccordionProps) {
	const [open, setOpen] = useState<string[]>(defaultOpen ? [defaultOpen] : []);

	const toggle = (id: string) => {
		setOpen((prev) => {
			if (prev.includes(id)) return prev.filter((item) => item !== id);
			return allowMultiple ? [...prev, id] : [id];
		});
	};

	return (
		<div className={cn("divide-y divide-line rounded-xl border border-line bg-surface", className)}>
			{items.map((item) => {
				const expanded = open.includes(item.id);
				return (
					<div key={item.id}>
						<button
							type="button"
							aria-expanded={expanded}
							onClick={() => toggle(item.id)}
							className="flex w-full items-center justify-between gap-4 px-4 py-3.5 text-left text-sm font-medium text-ink transition-colors hover:bg-surface-2/60"
						>
							<span className="flex items-center gap-2.5">
								{item.icon && <span className="text-muted">{item.icon}</span>}
								{item.title}
							</span>
							<Plus
								className={cn("size-4 shrink-0 text-muted transition-transform duration-300", expanded && "rotate-45")}
							/>
						</button>
						<div
							className={cn(
								"grid transition-all duration-300 ease-out",
								expanded ? "grid-rows-[1fr] opacity-100" : "grid-rows-[0fr] opacity-0",
							)}
						>
							<div className="overflow-hidden">
								<div className="px-4 pb-4 pt-0 text-[13px] leading-relaxed text-muted">{item.content}</div>
							</div>
						</div>
					</div>
				);
			})}
		</div>
	);
}
