import { AnimatePresence, motion } from "motion/react";
import { useRef, useState, type ReactNode } from "react";
import { cn } from "../../lib/cn";

export type TooltipProps = {
	content: ReactNode;
	children: ReactNode;
	side?: "top" | "bottom" | "left" | "right";
	delay?: number;
	className?: string;
};

const sides = {
	top: "bottom-full left-1/2 -translate-x-1/2 mb-2",
	bottom: "top-full left-1/2 -translate-x-1/2 mt-2",
	left: "right-full top-1/2 -translate-y-1/2 mr-2",
	right: "left-full top-1/2 -translate-y-1/2 ml-2",
};

export function Tooltip({ content, children, side = "top", delay = 120, className }: TooltipProps) {
	const [open, setOpen] = useState(false);
	const timer = useRef<number | null>(null);

	const show = () => {
		if (timer.current) window.clearTimeout(timer.current);
		timer.current = window.setTimeout(() => setOpen(true), delay);
	};

	const hide = () => {
		if (timer.current) window.clearTimeout(timer.current);
		setOpen(false);
	};

	return (
		<span
			className={cn("relative inline-flex", className)}
			onMouseEnter={show}
			onMouseLeave={hide}
			onFocus={show}
			onBlur={hide}
		>
			{children}
			<AnimatePresence>
				{open && (
					<motion.span
						role="tooltip"
						initial={{ opacity: 0, y: side === "top" ? 4 : -4, scale: 0.96 }}
						animate={{ opacity: 1, y: 0, scale: 1 }}
						exit={{ opacity: 0, scale: 0.96 }}
						transition={{ duration: 0.14, ease: "easeOut" }}
						className={cn(
							"pointer-events-none absolute z-[70] whitespace-nowrap rounded-md border border-line bg-ink px-2 py-1 text-[11px] font-medium text-canvas shadow-lg",
							sides[side],
						)}
					>
						{content}
					</motion.span>
				)}
			</AnimatePresence>
		</span>
	);
}
