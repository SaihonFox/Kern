import { useReducedMotion } from "motion/react";
import { useEffect, useState } from "react";

export type TypingCodeProps = {
	lines: string[];
	speed?: number;
	startDelay?: number;
	className?: string;
};

/**
 * Types the given snippet line by line. Used in the landing hero so the code
 * window feels alive without shipping a large animation dependency.
 */
export function TypingCode({ lines, speed = 18, startDelay = 450, className }: TypingCodeProps) {
	const reduce = useReducedMotion();
	const full = lines.join("\n");
	const [length, setLength] = useState(reduce ? full.length : 0);

	useEffect(() => {
		if (reduce) {
			setLength(full.length);
			return;
		}
		let index = 0;
		let timer = 0;
		const start = window.setTimeout(() => {
			timer = window.setInterval(() => {
				index += 1;
				setLength(index);
				if (index >= full.length) window.clearInterval(timer);
			}, speed);
		}, startDelay);

		return () => {
			window.clearTimeout(start);
			window.clearInterval(timer);
		};
	}, [full, speed, startDelay, reduce]);

	const visible = full.slice(0, length);
	const visibleLines = visible.split("\n");
	const done = length >= full.length;

	return (
		<span className={className}>
			{visibleLines.map((line, index) => (
				<span key={index} className="block min-h-[1.5rem]">
					{line || " "}
					{index === visibleLines.length - 1 && (
						<span
							className={done ? "animate-blink text-brand" : "text-brand"}
							aria-hidden
						>
							▍
						</span>
					)}
				</span>
			))}
		</span>
	);
}
