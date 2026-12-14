import { cn } from "../../lib/cn";

export type SwitchProps = {
	checked: boolean;
	onCheckedChange: (checked: boolean) => void;
	label?: string;
	description?: string;
	disabled?: boolean;
	size?: "sm" | "md";
	className?: string;
};

export function Switch({
	checked,
	onCheckedChange,
	label,
	description,
	disabled = false,
	size = "md",
	className,
}: SwitchProps) {
	const control = (
		<button
			type="button"
			role="switch"
			aria-checked={checked}
			aria-label={label}
			disabled={disabled}
			onClick={() => onCheckedChange(!checked)}
			className={cn(
				"relative inline-flex shrink-0 items-center rounded-full border transition-colors duration-300",
				"focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand disabled:opacity-50",
				size === "sm" ? "h-5 w-9" : "h-6 w-11",
				checked ? "border-brand bg-brand" : "border-line-strong bg-surface-2",
			)}
		>
			<span
				className={cn(
					"absolute left-0.5 rounded-full bg-white shadow-sm transition-transform duration-300 ease-[cubic-bezier(0.34,1.56,0.64,1)]",
					size === "sm" ? "size-4" : "size-5",
					checked ? (size === "sm" ? "translate-x-4" : "translate-x-5") : "translate-x-0",
					!checked && "bg-muted dark:bg-ink-soft",
				)}
			/>
		</button>
	);

	if (!label && !description) return control;

	return (
		<div className={cn("flex items-start justify-between gap-4", className)}>
			<span className="select-none">
				{label && <span className="block text-sm font-medium text-ink">{label}</span>}
				{description && <span className="mt-0.5 block text-xs text-muted">{description}</span>}
			</span>
			{control}
		</div>
	);
}
