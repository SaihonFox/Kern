import { AnimatePresence, motion } from "motion/react";
import { X } from "lucide-react";
import { useEffect, useId, useRef, type ReactNode } from "react";
import { createPortal } from "react-dom";
import { cn } from "../../lib/cn";
import { useEscape } from "../../lib/use-dismiss";

export type DialogProps = {
	open: boolean;
	onClose: () => void;
	title: string;
	description?: string;
	children?: ReactNode;
	footer?: ReactNode;
	size?: "sm" | "md" | "lg";
	className?: string;
};

const widths = {
	sm: "max-w-sm",
	md: "max-w-md",
	lg: "max-w-xl",
};

export function Dialog({ open, onClose, title, description, children, footer, size = "md", className }: DialogProps) {
	const titleId = useId();
	const panelRef = useRef<HTMLDivElement>(null);
	useEscape(open, onClose);

	useEffect(() => {
		if (!open) return;
		const previous = document.body.style.overflow;
		document.body.style.overflow = "hidden";
		const timeout = window.setTimeout(() => panelRef.current?.focus(), 30);
		return () => {
			document.body.style.overflow = previous;
			window.clearTimeout(timeout);
		};
	}, [open]);

	if (typeof document === "undefined") return null;

	return createPortal(
		<AnimatePresence>
			{open && (
				<div className="fixed inset-0 z-[80] flex items-center justify-center p-4">
					<motion.div
						initial={{ opacity: 0 }}
						animate={{ opacity: 1 }}
						exit={{ opacity: 0 }}
						transition={{ duration: 0.18 }}
						onClick={onClose}
						className="absolute inset-0 bg-black/55 backdrop-blur-sm"
					/>
					<motion.div
						ref={panelRef}
						role="dialog"
						aria-modal="true"
						aria-labelledby={titleId}
						tabIndex={-1}
						initial={{ opacity: 0, y: 18, scale: 0.97 }}
						animate={{ opacity: 1, y: 0, scale: 1 }}
						exit={{ opacity: 0, y: 10, scale: 0.98 }}
						transition={{ type: "spring", stiffness: 380, damping: 30 }}
						className={cn(
							"relative z-10 w-full overflow-hidden rounded-2xl border border-line bg-canvas-elevated shadow-[0_40px_120px_-40px_rgba(0,0,0,0.8)]",
							widths[size],
							className,
						)}
					>
						<div className="flex items-start justify-between gap-4 p-5 pb-0">
							<div>
								<h2 id={titleId} className="text-base font-semibold tracking-tight text-ink">
									{title}
								</h2>
								{description && <p className="mt-1 text-[13px] leading-relaxed text-muted">{description}</p>}
							</div>
							<button
								type="button"
								onClick={onClose}
								aria-label="Close dialog"
								className="rounded-md p-1 text-muted transition-colors hover:bg-surface-2 hover:text-ink"
							>
								<X className="size-4" />
							</button>
						</div>
						{children && <div className="px-5 py-4">{children}</div>}
						{footer && <div className="flex justify-end gap-2 border-t border-line bg-surface-2/50 px-5 py-3">{footer}</div>}
					</motion.div>
				</div>
			)}
		</AnimatePresence>,
		document.body,
	);
}
