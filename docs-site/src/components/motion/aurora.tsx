import { cn } from "../../lib/cn";

/** Soft animated aurora background. Purely decorative. */
export function Aurora({ className, intensity = "md" }: { className?: string; intensity?: "sm" | "md" | "lg" }) {
	return (
		<div aria-hidden className={cn("pointer-events-none absolute inset-0 overflow-hidden", className)}>
			<div
				className="aurora-blob animate-aurora left-[6%] top-[-12%] h-[420px] w-[420px]"
				style={{
					background: "radial-gradient(circle, var(--brand) 0%, transparent 66%)",
					opacity: intensity === "sm" ? 0.22 : intensity === "lg" ? 0.5 : 0.34,
				}}
			/>
			<div
				className="aurora-blob animate-aurora right-[2%] top-[4%] h-[360px] w-[360px] [animation-delay:-6s]"
				style={{
					background: "radial-gradient(circle, var(--accent) 0%, transparent 66%)",
					opacity: intensity === "sm" ? 0.16 : 0.26,
				}}
			/>
			<div
				className="aurora-blob animate-aurora-slow bottom-[-30%] left-[38%] h-[380px] w-[520px] [animation-delay:-11s]"
				style={{
					background: "radial-gradient(circle, var(--violet) 0%, transparent 68%)",
					opacity: intensity === "sm" ? 0.12 : 0.2,
				}}
			/>
		</div>
	);
}
