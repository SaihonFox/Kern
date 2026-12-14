import { forwardRef, type ButtonHTMLAttributes, type ReactNode } from "react";
import { Loader2 } from "lucide-react";
import { cn } from "../../lib/cn";

export type ButtonVariant = "primary" | "secondary" | "outline" | "ghost" | "danger" | "link";
export type ButtonSize = "sm" | "md" | "lg" | "icon";

const variantStyles: Record<ButtonVariant, string> = {
	primary:
		"bg-brand text-brand-ink shadow-[inset_0_1px_0_rgba(255,255,255,0.22),0_10px_30px_-12px_var(--glow)] hover:brightness-110",
	secondary: "border border-line bg-surface-2 text-ink hover:border-line-strong hover:bg-surface",
	outline: "border border-line-strong bg-transparent text-ink hover:bg-surface-2",
	ghost: "bg-transparent text-ink-soft hover:bg-surface-2 hover:text-ink",
	danger: "bg-danger text-white hover:brightness-110",
	link: "bg-transparent text-brand underline-offset-4 hover:underline px-0",
};

const sizeStyles: Record<ButtonSize, string> = {
	sm: "h-8 gap-1.5 px-3 text-[13px]",
	md: "h-10 gap-2 px-4 text-sm",
	lg: "h-12 gap-2.5 px-6 text-[15px]",
	icon: "h-9 w-9",
};

/** Shared classes so anchors can look exactly like buttons. */
export function buttonClasses(variant: ButtonVariant = "primary", size: ButtonSize = "md", className?: string) {
	return cn(
		"inline-flex select-none items-center justify-center whitespace-nowrap rounded-lg font-medium transition-[background,color,border-color,box-shadow,filter,transform] duration-200",
		"active:scale-[0.98] disabled:pointer-events-none disabled:opacity-50",
		"focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand",
		variantStyles[variant],
		sizeStyles[size],
		className,
	);
}

export type ButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
	variant?: ButtonVariant;
	size?: ButtonSize;
	loading?: boolean;
	leading?: ReactNode;
	trailing?: ReactNode;
};

export const Button = forwardRef<HTMLButtonElement, ButtonProps>(function Button(
	{ className, variant = "primary", size = "md", loading = false, leading, trailing, children, disabled, ...props },
	ref,
) {
	return (
		<button
			ref={ref}
			className={buttonClasses(variant, size, className)}
			disabled={disabled || loading}
			aria-busy={loading || undefined}
			{...props}
		>
			{loading ? <Loader2 className="size-4 animate-spin" aria-hidden /> : leading}
			{children}
			{!loading && trailing}
		</button>
	);
});
