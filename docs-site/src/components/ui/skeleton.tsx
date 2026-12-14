import { cn } from "../../lib/cn";

export function Skeleton({ className }: { className?: string }) {
	return (
		<div
			aria-hidden
			className={cn(
				"relative overflow-hidden rounded-md bg-surface-2",
				"after:absolute after:inset-0 after:animate-shimmer after:bg-[linear-gradient(90deg,transparent,rgba(255,255,255,0.08),transparent)] after:bg-[length:200%_100%]",
				className,
			)}
		/>
	);
}

export function SkeletonText({ lines = 3, className }: { lines?: number; className?: string }) {
	return (
		<div className={cn("space-y-2", className)}>
			{Array.from({ length: lines }).map((_, index) => (
				<Skeleton key={index} className={cn("h-3", index === lines - 1 ? "w-2/3" : "w-full")} />
			))}
		</div>
	);
}
