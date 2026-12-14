import type { ReactNode } from "react";
import { cn } from "../../lib/cn";

export function Kbd({ children, className }: { children: ReactNode; className?: string }) {
	return (
		<kbd
			className={cn(
				"inline-flex h-5 min-w-5 items-center justify-center rounded-[5px] border border-line bg-surface-2 px-1.5 font-mono text-[11px] font-medium text-ink-soft shadow-[0_1px_0_0_var(--line)]",
				className,
			)}
		>
			{children}
		</kbd>
	);
}

export function KbdGroup({ keys, className }: { keys: string[]; className?: string }) {
	return (
		<span className={cn("inline-flex items-center gap-1", className)}>
			{keys.map((key) => (
				<Kbd key={key}>{key}</Kbd>
			))}
		</span>
	);
}
