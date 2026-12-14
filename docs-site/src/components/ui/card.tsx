import type { HTMLAttributes, ReactNode } from "react";
import { cn } from "../../lib/cn";

export type CardProps = HTMLAttributes<HTMLDivElement> & {
	interactive?: boolean;
	glow?: boolean;
	padding?: "none" | "sm" | "md" | "lg";
};

const paddings = {
	none: "",
	sm: "p-4",
	md: "p-5",
	lg: "p-7",
};

export function Card({ className, interactive = false, glow = false, padding = "md", children, ...props }: CardProps) {
	return (
		<div
			className={cn(
				"relative rounded-2xl border border-line bg-surface",
				paddings[padding],
				interactive &&
					"group transition-all duration-300 hover:-translate-y-0.5 hover:border-line-strong hover:shadow-[0_24px_60px_-32px_rgba(0,0,0,0.55)]",
				glow && "glow-ring",
				className,
			)}
			{...props}
		>
			{children}
		</div>
	);
}

export function CardHeader({ className, children, ...props }: HTMLAttributes<HTMLDivElement>) {
	return (
		<div className={cn("flex items-start justify-between gap-3", className)} {...props}>
			{children}
		</div>
	);
}

export function CardTitle({ className, children, ...props }: HTMLAttributes<HTMLHeadingElement>) {
	return (
		<h3 className={cn("text-[15px] font-semibold tracking-tight text-ink", className)} {...props}>
			{children}
		</h3>
	);
}

export function CardDescription({ className, children, ...props }: HTMLAttributes<HTMLParagraphElement>) {
	return (
		<p className={cn("mt-1 text-[13px] leading-relaxed text-muted", className)} {...props}>
			{children}
		</p>
	);
}

export function CardContent({ className, children, ...props }: HTMLAttributes<HTMLDivElement>) {
	return (
		<div className={cn("mt-4", className)} {...props}>
			{children}
		</div>
	);
}

export function CardFooter({ className, children, ...props }: HTMLAttributes<HTMLDivElement>) {
	return (
		<div className={cn("mt-5 flex items-center gap-2", className)} {...props}>
			{children}
		</div>
	);
}

export function CardIcon({ children, className }: { children: ReactNode; className?: string }) {
	return (
		<span
			className={cn(
				"inline-flex size-9 shrink-0 items-center justify-center rounded-xl border border-line bg-surface-2 text-ink-soft",
				className,
			)}
		>
			{children}
		</span>
	);
}
