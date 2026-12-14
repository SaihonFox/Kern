import { Loader2 } from "lucide-react";
import { cn } from "../../lib/cn";

export function Spinner({ className, size = "md" }: { className?: string; size?: "sm" | "md" | "lg" }) {
	return (
		<Loader2
			aria-label="Loading"
			className={cn(
				"animate-spin text-brand",
				size === "sm" ? "size-4" : size === "lg" ? "size-7" : "size-5",
				className,
			)}
		/>
	);
}
