import { ChevronDown } from "lucide-react";
import { useId, type SelectHTMLAttributes } from "react";
import { cn } from "../../lib/cn";

export type SelectProps = SelectHTMLAttributes<HTMLSelectElement> & {
	label?: string;
	hint?: string;
	options: { value: string; label: string }[];
	selectSize?: "sm" | "md";
};

export function Select({ className, label, hint, options, selectSize = "md", id, ...props }: SelectProps) {
	const autoId = useId();
	const selectId = id ?? autoId;
	return (
		<div className="w-full">
			{label && (
				<label htmlFor={selectId} className="mb-1.5 block text-[13px] font-medium text-ink-soft">
					{label}
				</label>
			)}
			<div className="relative">
				<select
					id={selectId}
					className={cn(
						"w-full appearance-none rounded-lg border border-line bg-surface pl-3 pr-9 text-sm text-ink outline-none transition-all",
						"hover:border-line-strong focus:border-brand/60 focus:ring-4 focus:ring-brand/10",
						selectSize === "sm" ? "h-8 text-[13px]" : "h-10",
						className,
					)}
					{...props}
				>
					{options.map((option) => (
						<option key={option.value} value={option.value}>
							{option.label}
						</option>
					))}
				</select>
				<ChevronDown className="pointer-events-none absolute right-3 top-1/2 size-4 -translate-y-1/2 text-muted" />
			</div>
			{hint && <p className="mt-1.5 text-xs text-muted">{hint}</p>}
		</div>
	);
}
