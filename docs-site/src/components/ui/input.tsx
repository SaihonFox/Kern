import { useId, type InputHTMLAttributes, type ReactNode } from "react";
import { cn } from "../../lib/cn";

export type InputProps = Omit<InputHTMLAttributes<HTMLInputElement>, "size"> & {
	label?: string;
	hint?: string;
	error?: string;
	leading?: ReactNode;
	trailing?: ReactNode;
	inputSize?: "sm" | "md" | "lg";
};

export function Input({
	className,
	label,
	hint,
	error,
	leading,
	trailing,
	inputSize = "md",
	id,
	...props
}: InputProps) {
	const autoId = useId();
	const inputId = id ?? autoId;
	const describedBy = hint || error ? `${inputId}-hint` : undefined;

	return (
		<div className="w-full">
			{label && (
				<label htmlFor={inputId} className="mb-1.5 block text-[13px] font-medium text-ink-soft">
					{label}
				</label>
			)}
			<div
				className={cn(
					"group flex w-full items-center gap-2 rounded-lg border bg-surface px-3 transition-all duration-200",
					"focus-within:border-brand/60 focus-within:ring-4 focus-within:ring-brand/10",
					error ? "border-danger/60" : "border-line hover:border-line-strong",
					inputSize === "sm" ? "h-8 text-[13px]" : inputSize === "lg" ? "h-12 text-[15px]" : "h-10 text-sm",
				)}
			>
				{leading && <span className="shrink-0 text-muted">{leading}</span>}
				<input
					id={inputId}
					aria-invalid={error ? true : undefined}
					aria-describedby={describedBy}
					className={cn(
						"peer h-full w-full bg-transparent text-ink outline-none placeholder:text-muted/70 disabled:cursor-not-allowed disabled:opacity-60",
						className,
					)}
					{...props}
				/>
				{trailing && <span className="shrink-0 text-muted">{trailing}</span>}
			</div>
			{(hint || error) && (
				<p id={describedBy} className={cn("mt-1.5 text-xs", error ? "text-danger" : "text-muted")}>
					{error ?? hint}
				</p>
			)}
		</div>
	);
}
