import { AnimatePresence, motion } from "motion/react";
import { useRef, useState, type ReactNode } from "react";
import { cn } from "../../lib/cn";
import { useDismiss, useEscape } from "../../lib/use-dismiss";

export type MenuItem = {
	label: string;
	icon?: ReactNode;
	shortcut?: string;
	onSelect?: () => void;
	danger?: boolean;
	disabled?: boolean;
	separator?: boolean;
};

export type DropdownMenuProps = {
	trigger: ReactNode;
	items: MenuItem[];
	align?: "start" | "end";
	label?: string;
	className?: string;
};

export function DropdownMenu({ trigger, items, align = "start", label = "Menu", className }: DropdownMenuProps) {
	const [open, setOpen] = useState(false);
	const ref = useRef<HTMLDivElement>(null);
	useDismiss(ref, open, () => setOpen(false));
	useEscape(open, () => setOpen(false));

	return (
		<div ref={ref} className={cn("relative inline-flex", className)}>
			<span
				onClick={() => setOpen((value) => !value)}
				onKeyDown={(event) => {
					if (event.key === "Enter" || event.key === " ") setOpen((value) => !value);
				}}
				role="button"
				tabIndex={0}
				aria-haspopup="menu"
				aria-expanded={open}
				className="contents"
			>
				{trigger}
			</span>
			<AnimatePresence>
				{open && (
					<motion.div
						role="menu"
						aria-label={label}
						initial={{ opacity: 0, y: -4, scale: 0.97 }}
						animate={{ opacity: 1, y: 0, scale: 1 }}
						exit={{ opacity: 0, scale: 0.97 }}
						transition={{ duration: 0.15, ease: "easeOut" }}
						className={cn(
							"absolute top-full z-50 mt-2 min-w-52 rounded-xl border border-line bg-canvas-elevated p-1 shadow-[0_24px_70px_-24px_rgba(0,0,0,0.65)]",
							align === "start" ? "left-0" : "right-0",
						)}
					>
						{items.map((item, index) =>
							item.separator ? (
								<div key={`sep-${index}`} className="my-1 h-px bg-line" />
							) : (
								<button
									key={item.label}
									type="button"
									role="menuitem"
									disabled={item.disabled}
									onClick={() => {
										item.onSelect?.();
										setOpen(false);
									}}
									className={cn(
										"flex w-full items-center gap-2.5 rounded-lg px-2.5 py-1.5 text-left text-[13px] transition-colors disabled:opacity-40",
										item.danger
											? "text-danger hover:bg-danger-soft"
											: "text-ink-soft hover:bg-surface-2 hover:text-ink",
									)}
								>
									{item.icon && <span className="text-muted">{item.icon}</span>}
									<span className="flex-1">{item.label}</span>
									{item.shortcut && <span className="font-mono text-[10px] text-muted">{item.shortcut}</span>}
								</button>
							),
						)}
					</motion.div>
				)}
			</AnimatePresence>
		</div>
	);
}
