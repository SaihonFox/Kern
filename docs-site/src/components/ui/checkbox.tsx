import { Check, Minus } from "lucide-react";
import { useId, type InputHTMLAttributes } from "react";
import { cn } from "../../lib/cn";

export type CheckboxProps = Omit<InputHTMLAttributes<HTMLInputElement>, "type"> & {
	label?: string;
	description?: string;
	indeterminate?: boolean;
};

export function Checkbox({ className, label, description, indeterminate = false, id, ...props }: CheckboxProps) {
	const autoId = useId();
	const boxId = id ?? autoId;
	return (
		<label htmlFor={boxId} className={cn("group flex cursor-pointer items-start gap-3", className)}>
			<span className="relative mt-0.5 inline-flex">
				<input
					id={boxId}
					type="checkbox"
					className="peer size-5 cursor-pointer appearance-none rounded-[6px] border border-line-strong bg-surface transition-colors checked:border-brand checked:bg-brand indeterminate:border-brand indeterminate:bg-brand"
					{...props}
				/>
				<Check
					strokeWidth={3}
					className="pointer-events-none absolute inset-0 m-auto size-3.5 text-brand-ink opacity-0 transition-opacity peer-checked:opacity-100"
				/>
				{indeterminate && <Minus strokeWidth={3} className="pointer-events-none absolute inset-0 m-auto size-3.5 text-brand-ink" />}
			</span>
			{(label || description) && (
				<span className="select-none">
					{label && <span className="block text-sm text-ink">{label}</span>}
					{description && <span className="mt-0.5 block text-xs text-muted">{description}</span>}
				</span>
			)}
		</label>
	);
}
