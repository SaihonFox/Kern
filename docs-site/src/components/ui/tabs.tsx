import { motion } from "motion/react";
import { useId, type ReactNode } from "react";
import { cn } from "../../lib/cn";

export type TabItem = {
	id: string;
	label: string;
	icon?: ReactNode;
	badge?: ReactNode;
	disabled?: boolean;
};

export type TabsProps = {
	items: TabItem[];
	value: string;
	onChange: (id: string) => void;
	variant?: "underline" | "pills";
	className?: string;
};

export function Tabs({ items, value, onChange, variant = "underline", className }: TabsProps) {
	const layoutId = useId();

	return (
		<div
			role="tablist"
			aria-orientation="horizontal"
			className={cn(
				"relative flex items-center gap-1 overflow-x-auto no-scrollbar",
				variant === "underline" ? "border-b border-line" : "rounded-xl border border-line bg-surface-2 p-1",
				className,
			)}
		>
			{items.map((item) => {
				const selected = item.id === value;
				return (
					<button
						key={item.id}
						role="tab"
						type="button"
						aria-selected={selected}
						aria-controls={`panel-${item.id}`}
						disabled={item.disabled}
						onClick={() => onChange(item.id)}
						className={cn(
							"relative flex shrink-0 items-center gap-2 whitespace-nowrap px-3 py-2 text-[13px] font-medium transition-colors",
							variant === "underline" ? "-mb-px border-b-2 border-transparent" : "rounded-lg",
							selected ? "text-ink" : "text-muted hover:text-ink-soft",
							item.disabled && "pointer-events-none opacity-40",
						)}
					>
						{variant === "underline" && selected && (
							<motion.span
								layoutId={`tab-underline-${layoutId}`}
								className="absolute inset-x-2 -bottom-px h-0.5 rounded-full bg-brand"
								transition={{ type: "spring", stiffness: 420, damping: 34 }}
							/>
						)}
						{variant === "pills" && selected && (
							<motion.span
								layoutId={`tab-pill-${layoutId}`}
								className="absolute inset-0 rounded-lg bg-surface shadow-sm ring-1 ring-line"
								transition={{ type: "spring", stiffness: 420, damping: 34 }}
							/>
						)}
						<span className="relative z-10 flex items-center gap-2">
							{item.icon}
							{item.label}
							{item.badge}
						</span>
					</button>
				);
			})}
		</div>
	);
}
