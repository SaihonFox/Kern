import { cn } from "../../lib/cn";

export type ProgressProps = {
	value?: number;
	max?: number;
	indeterminate?: boolean;
	label?: string;
	showValue?: boolean;
	size?: "sm" | "md";
	className?: string;
};

export function Progress({ value = 0, max = 100, indeterminate = false, label, showValue = false, size = "md", className }: ProgressProps) {
	const percent = Math.min(100, Math.max(0, (value / max) * 100));

	return (
		<div className={cn("w-full", className)}>
			{(label || showValue) && (
				<div className="mb-2 flex items-center justify-between text-[13px]">
					{label && <span className="font-medium text-ink-soft">{label}</span>}
					{showValue && <span className="font-mono text-xs text-muted">{Math.round(percent)}%</span>}
				</div>
			)}
			<div
				role="progressbar"
				aria-valuemin={0}
				aria-valuemax={max}
				aria-valuenow={indeterminate ? undefined : value}
				className={cn("w-full overflow-hidden rounded-full bg-surface-2 ring-1 ring-line", size === "sm" ? "h-1.5" : "h-2.5")}
			>
				{indeterminate ? (
					<div className="h-full w-1/3 animate-shimmer rounded-full bg-[linear-gradient(90deg,transparent,var(--brand),transparent)] bg-[length:200%_100%]" />
				) : (
					<div
						className="relative h-full rounded-full bg-brand transition-[width] duration-500 ease-out"
						style={{ width: `${percent}%` }}
					>
						<span className="absolute inset-0 rounded-full bg-[linear-gradient(90deg,transparent,rgba(255,255,255,0.35))]" />
					</div>
				)}
			</div>
		</div>
	);
}
