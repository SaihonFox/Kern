import { useId } from "react";
import { cn } from "../../lib/cn";

export type SliderProps = {
	value: number;
	onChange: (value: number) => void;
	min?: number;
	max?: number;
	step?: number;
	label?: string;
	suffix?: string;
	disabled?: boolean;
	className?: string;
};

export function Slider({
	value,
	onChange,
	min = 0,
	max = 100,
	step = 1,
	label,
	suffix = "",
	disabled = false,
	className,
}: SliderProps) {
	const id = useId();
	const percent = ((value - min) / (max - min)) * 100;

	return (
		<div className={cn("w-full", className)}>
			{label && (
				<div className="mb-2 flex items-center justify-between text-[13px]">
					<label htmlFor={id} className="font-medium text-ink-soft">
						{label}
					</label>
					<span className="font-mono text-xs text-muted">
						{value}
						{suffix}
					</span>
				</div>
			)}
			<input
				id={id}
				type="range"
				min={min}
				max={max}
				step={step}
				value={value}
				disabled={disabled}
				onChange={(event) => onChange(Number(event.target.value))}
				style={{
					background: `linear-gradient(to right, var(--brand) ${percent}%, var(--line) ${percent}%)`,
				}}
				className="range-brand"
			/>
		</div>
	);
}
