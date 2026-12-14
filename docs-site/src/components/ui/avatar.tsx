import { useState } from "react";
import { cn } from "../../lib/cn";

export type AvatarProps = {
	src?: string;
	alt?: string;
	fallback: string;
	size?: "xs" | "sm" | "md" | "lg" | "xl";
	status?: "online" | "busy" | "away" | "offline";
	ring?: boolean;
	className?: string;
};

const sizes = {
	xs: "size-6 text-[10px]",
	sm: "size-8 text-xs",
	md: "size-10 text-sm",
	lg: "size-12 text-base",
	xl: "size-16 text-lg",
};

const statusColors = {
	online: "bg-brand",
	busy: "bg-danger",
	away: "bg-warning",
	offline: "bg-muted",
};

export function Avatar({ src, alt, fallback, size = "md", status, ring = false, className }: AvatarProps) {
	const [failed, setFailed] = useState(false);
	const showImage = src && !failed;

	return (
		<span className={cn("relative inline-flex shrink-0", className)}>
			<span
				className={cn(
					"inline-flex items-center justify-center overflow-hidden rounded-full bg-brand-soft font-semibold text-brand",
					ring && "ring-2 ring-canvas ring-offset-2 ring-offset-brand/60",
					sizes[size],
				)}
			>
				{showImage ? (
					<img src={src} alt={alt ?? fallback} className="size-full object-cover" onError={() => setFailed(true)} />
				) : (
					<span aria-hidden>{fallback.slice(0, 2).toUpperCase()}</span>
				)}
			</span>
			{status && (
				<span
					aria-label={status}
					className={cn(
						"absolute bottom-0 right-0 size-2.5 rounded-full border-2 border-canvas",
						statusColors[status],
					)}
				/>
			)}
		</span>
	);
}
