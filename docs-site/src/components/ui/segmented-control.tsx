import { motion } from "motion/react";
import { useId, type ReactNode } from "react";
import { cn } from "../../lib/cn";

export type SegmentedOption = {
	value: string;
	label: ReactNode;
};

export type SegmentedControlProps = {
	options: SegmentedOption[];
	value: string;
	onChange: (value: string) => void;
	size?: "sm" | "md";
	fullWidth?: boolean;
	className?: string;
};

export function SegmentedControl({ options, value, onChange, size = "md", fullWidth = false, className }: SegmentedControlProps) {
	const layoutId = useId();
	return (
		<div
			role="tablist"
			className={cn(
				"relative inline-flex items-center gap-0.5 rounded-lg border border-line bg-surface-2 p-0.5",
				fullWidth && "flex w-full",
				className,
			)}
		>
			{options.map((option) => {
				const selected = option.value === value;
				return (
					<button
						key={option.value}
						type="button"
						role="tab"
						aria-selected={selected}
						onClick={() => onChange(option.value)}
						className={cn(
							"relative flex-1 whitespace-nowrap rounded-md px-2.5 font-medium transition-colors",
							size === "sm" ? "h-7 text-[12px]" : "h-8 text-[13px]",
							selected ? "text-ink" : "text-muted hover:text-ink-soft",
						)}
					>
						{selected && (
							<motion.span
								layoutId={`segmented-${layoutId}`}
								className="absolute inset-0 rounded-md bg-surface shadow-sm ring-1 ring-line"
								transition={{ type: "spring", stiffness: 500, damping: 38 }}
							/>
						)}
						<span className="relative z-10 flex items-center justify-center gap-1.5">{option.label}</span>
					</button>
				);
			})}
		</div>
	);
}
