import { useId } from "react";
import { cn } from "../../lib/cn";

export type RadioOption = {
	value: string;
	label: string;
	description?: string;
	disabled?: boolean;
};

export type RadioGroupProps = {
	options: RadioOption[];
	value: string;
	onChange: (value: string) => void;
	name?: string;
	orientation?: "vertical" | "horizontal";
	className?: string;
};

export function RadioGroup({ options, value, onChange, name, orientation = "vertical", className }: RadioGroupProps) {
	const autoName = useId();
	const groupName = name ?? autoName;

	return (
		<div
			role="radiogroup"
			className={cn("flex gap-3", orientation === "vertical" ? "flex-col" : "flex-row flex-wrap", className)}
		>
			{options.map((option) => {
				const selected = option.value === value;
				return (
					<label
						key={option.value}
						className={cn(
							"group flex cursor-pointer items-start gap-3 rounded-lg border p-3 transition-all",
							selected ? "border-brand/50 bg-brand-soft/40" : "border-line hover:border-line-strong",
							option.disabled && "pointer-events-none opacity-50",
						)}
					>
						<span className="relative mt-0.5 inline-flex size-5 shrink-0 items-center justify-center">
							<input
								type="radio"
								name={groupName}
								value={option.value}
								checked={selected}
								disabled={option.disabled}
								onChange={() => onChange(option.value)}
								className="peer size-5 cursor-pointer appearance-none rounded-full border border-line-strong bg-surface transition-colors checked:border-brand"
							/>
							<span className="pointer-events-none absolute inset-0 m-auto size-2.5 scale-0 rounded-full bg-brand transition-transform peer-checked:scale-100" />
						</span>
						<span className="select-none">
							<span className="block text-sm font-medium text-ink">{option.label}</span>
							{option.description && <span className="mt-0.5 block text-xs text-muted">{option.description}</span>}
						</span>
					</label>
				);
			})}
		</div>
	);
}
