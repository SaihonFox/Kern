import { ArrowDownRight, ArrowUpRight, type LucideIcon } from "lucide-react";
import type { ReactNode } from "react";
import { cn } from "../../lib/cn";

export type StatCardProps = {
	label: string;
	value: string;
	delta?: string;
	trend?: "up" | "down";
	icon?: LucideIcon;
	spark?: number[];
	footer?: ReactNode;
	className?: string;
};

function sparkline(values: number[], width = 120, height = 32) {
	if (values.length < 2) return "";
	const min = Math.min(...values);
	const max = Math.max(...values);
	const span = max - min || 1;
	return values
		.map((value, index) => {
			const x = (index / (values.length - 1)) * width;
			const y = height - ((value - min) / span) * height;
			return `${index === 0 ? "M" : "L"}${x.toFixed(1)},${y.toFixed(1)}`;
		})
		.join(" ");
}

export function StatCard({ label, value, delta, trend = "up", icon: Icon, spark, footer, className }: StatCardProps) {
	const up = trend === "up";
	return (
		<div className={cn("relative overflow-hidden rounded-2xl border border-line bg-surface p-5", className)}>
			<div className="flex items-start justify-between gap-3">
				<div>
					<p className="text-xs font-medium text-muted">{label}</p>
					<p className="mt-1.5 text-2xl font-semibold tracking-tight text-ink">{value}</p>
				</div>
				{Icon && (
					<span className="inline-flex size-9 items-center justify-center rounded-xl border border-line bg-surface-2 text-ink-soft">
						<Icon className="size-4" />
					</span>
				)}
			</div>
			{spark && spark.length > 1 && (
				<svg viewBox="0 0 120 32" className="mt-4 h-8 w-full" preserveAspectRatio="none" aria-hidden>
					<defs>
						<linearGradient id={`spark-${label.replace(/\s+/g, "-")}`} x1="0" y1="0" x2="0" y2="1">
							<stop offset="0%" stopColor="var(--brand)" stopOpacity="0.25" />
							<stop offset="100%" stopColor="var(--brand)" stopOpacity="0" />
						</linearGradient>
					</defs>
					<path
						d={`${sparkline(spark)} L120,32 L0,32 Z`}
						fill={`url(#spark-${label.replace(/\s+/g, "-")})`}
					/>
					<path d={sparkline(spark)} fill="none" stroke="var(--brand)" strokeWidth="1.5" strokeLinecap="round" />
				</svg>
			)}
			<div className="mt-3 flex items-center gap-2">
				{delta && (
					<span
						className={cn(
							"inline-flex items-center gap-0.5 rounded-md px-1.5 py-0.5 text-[11px] font-medium",
							up ? "bg-brand-soft text-brand" : "bg-danger-soft text-danger",
						)}
					>
						{up ? <ArrowUpRight className="size-3" /> : <ArrowDownRight className="size-3" />}
						{delta}
					</span>
				)}
				{footer && <span className="text-[11px] text-muted">{footer}</span>}
			</div>
		</div>
	);
}
