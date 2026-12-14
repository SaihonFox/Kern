import { useId, type TextareaHTMLAttributes } from "react";
import { cn } from "../../lib/cn";

export type TextareaProps = TextareaHTMLAttributes<HTMLTextAreaElement> & {
	label?: string;
	hint?: string;
	error?: string;
};

export function Textarea({ className, label, hint, error, id, ...props }: TextareaProps) {
	const autoId = useId();
	const areaId = id ?? autoId;
	return (
		<div className="w-full">
			{label && (
				<label htmlFor={areaId} className="mb-1.5 block text-[13px] font-medium text-ink-soft">
					{label}
				</label>
			)}
			<textarea
				id={areaId}
				aria-invalid={error ? true : undefined}
				className={cn(
					"w-full resize-y rounded-lg border bg-surface px-3 py-2.5 text-sm text-ink outline-none transition-all duration-200",
					"placeholder:text-muted/70 focus:border-brand/60 focus:ring-4 focus:ring-brand/10",
					error ? "border-danger/60" : "border-line hover:border-line-strong",
					className,
				)}
				{...props}
			/>
			{(hint || error) && <p className={cn("mt-1.5 text-xs", error ? "text-danger" : "text-muted")}>{error ?? hint}</p>}
		</div>
	);
}
