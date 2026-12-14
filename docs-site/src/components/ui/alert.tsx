import { AlertTriangle, CheckCircle2, Info, X, XCircle } from "lucide-react";
import type { ReactNode } from "react";
import { cn } from "../../lib/cn";

export type AlertVariant = "info" | "success" | "warning" | "danger";

const styles: Record<AlertVariant, { box: string; icon: ReactNode }> = {
	info: {
		box: "border-accent/30 bg-accent/[0.06] text-ink",
		icon: <Info className="size-4 text-accent" />,
	},
	success: {
		box: "border-brand/30 bg-brand-soft/50 text-ink",
		icon: <CheckCircle2 className="size-4 text-brand" />,
	},
	warning: {
		box: "border-warning/30 bg-warning-soft/60 text-ink",
		icon: <AlertTriangle className="size-4 text-warning" />,
	},
	danger: {
		box: "border-danger/30 bg-danger-soft/60 text-ink",
		icon: <XCircle className="size-4 text-danger" />,
	},
};

export type AlertProps = {
	variant?: AlertVariant;
	title: string;
	children?: ReactNode;
	onDismiss?: () => void;
	className?: string;
};

export function Alert({ variant = "info", title, children, onDismiss, className }: AlertProps) {
	const style = styles[variant];
	return (
		<div role="alert" className={cn("flex gap-3 rounded-xl border p-4", style.box, className)}>
			<span className="mt-0.5 shrink-0">{style.icon}</span>
			<div className="min-w-0 flex-1">
				<p className="text-sm font-semibold text-ink">{title}</p>
				{children && <div className="mt-1 text-[13px] leading-relaxed text-ink-soft">{children}</div>}
			</div>
			{onDismiss && (
				<button
					type="button"
					onClick={onDismiss}
					aria-label="Dismiss"
					className="shrink-0 rounded-md p-1 text-muted transition-colors hover:bg-black/5 hover:text-ink dark:hover:bg-white/5"
				>
					<X className="size-4" />
				</button>
			)}
		</div>
	);
}
