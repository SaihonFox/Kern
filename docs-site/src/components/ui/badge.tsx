import type { HTMLAttributes } from "react";
import { cn } from "../../lib/cn";

export type BadgeVariant = "neutral" | "brand" | "outline" | "success" | "warning" | "danger" | "info" | "violet";

const variants: Record<BadgeVariant, string> = {
	neutral: "border-transparent bg-surface-2 text-ink-soft",
	brand: "border-brand/30 bg-brand-soft text-brand",
	outline: "border-line-strong bg-transparent text-ink-soft",
	success: "border-brand/30 bg-brand-soft text-brand",
	warning: "border-warning/30 bg-warning-soft text-warning",
	danger: "border-danger/30 bg-danger-soft text-danger",
	info: "border-accent/30 bg-accent/10 text-accent",
	violet: "border-violet/30 bg-violet/10 text-violet",
};

export type BadgeProps = HTMLAttributes<HTMLSpanElement> & {
	variant?: BadgeVariant;
	dot?: boolean;
	size?: "sm" | "md";
};

export function Badge({ className, variant = "neutral", dot = false, size = "md", children, ...props }: BadgeProps) {
	return (
		<span
			className={cn(
				"inline-flex items-center gap-1.5 rounded-full border font-medium",
				size === "sm" ? "px-2 py-0.5 text-[11px]" : "px-2.5 py-0.5 text-xs",
				variants[variant],
				className,
			)}
			{...props}
		>
			{dot && <span className={cn("size-1.5 rounded-full bg-current", variant === "brand" && "animate-pulse")} />}
			{children}
		</span>
	);
}
