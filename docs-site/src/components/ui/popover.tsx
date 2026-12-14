import { AnimatePresence, motion } from "motion/react";
import { useRef, useState, type ReactNode } from "react";
import { cn } from "../../lib/cn";
import { useDismiss, useEscape } from "../../lib/use-dismiss";

export type PopoverProps = {
	trigger: ReactNode;
	children: ReactNode;
	align?: "start" | "center" | "end";
	className?: string;
	panelClassName?: string;
};

export function Popover({ trigger, children, align = "start", className, panelClassName }: PopoverProps) {
	const [open, setOpen] = useState(false);
	const ref = useRef<HTMLDivElement>(null);
	useDismiss(ref, open, () => setOpen(false));
	useEscape(open, () => setOpen(false));

	return (
		<div ref={ref} className={cn("relative inline-flex", className)}>
			<span onClick={() => setOpen((value) => !value)} className="contents">
				{trigger}
			</span>
			<AnimatePresence>
				{open && (
					<motion.div
						initial={{ opacity: 0, y: 6, scale: 0.98 }}
						animate={{ opacity: 1, y: 0, scale: 1 }}
						exit={{ opacity: 0, y: 4, scale: 0.98 }}
						transition={{ duration: 0.16, ease: "easeOut" }}
						role="dialog"
						className={cn(
							"absolute top-full z-50 mt-2 w-64 rounded-xl border border-line bg-canvas-elevated p-3 shadow-[0_24px_70px_-24px_rgba(0,0,0,0.65)]",
							align === "start" && "left-0",
							align === "center" && "left-1/2 -translate-x-1/2",
							align === "end" && "right-0",
							panelClassName,
						)}
					>
						{children}
					</motion.div>
				)}
			</AnimatePresence>
		</div>
	);
}
