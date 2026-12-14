import { useRef, type MouseEvent, type ReactNode } from "react";
import { cn } from "../../lib/cn";

export type SpotlightCardProps = {
	children: ReactNode;
	className?: string;
	color?: string;
};

/** Card with a soft spotlight that follows the pointer. */
export function SpotlightCard({ children, className, color = "var(--brand)" }: SpotlightCardProps) {
	const ref = useRef<HTMLDivElement>(null);

	const onMove = (event: MouseEvent<HTMLDivElement>) => {
		const node = ref.current;
		if (!node) return;
		const rect = node.getBoundingClientRect();
		node.style.setProperty("--x", `${event.clientX - rect.left}px`);
		node.style.setProperty("--y", `${event.clientY - rect.top}px`);
	};

	return (
		<div
			ref={ref}
			onMouseMove={onMove}
			className={cn("group/spotlight relative overflow-hidden", className)}
		>
			<div
				aria-hidden
				className="pointer-events-none absolute inset-0 opacity-0 transition-opacity duration-300 group-hover/spotlight:opacity-100"
				style={{
					background: `radial-gradient(320px circle at var(--x, 50%) var(--y, 0%), color-mix(in oklab, ${color} 14%, transparent), transparent 70%)`,
				}}
			/>
			{children}
		</div>
	);
}
