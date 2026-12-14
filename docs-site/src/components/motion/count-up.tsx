import { useEffect, useRef, useState } from "react";

export type CountUpProps = {
	to: number;
	suffix?: string;
	duration?: number;
	decimals?: number;
	className?: string;
};

export function CountUp({ to, suffix = "", duration = 1400, decimals = 0, className }: CountUpProps) {
	const [value, setValue] = useState(0);
	const ref = useRef<HTMLSpanElement>(null);
	const started = useRef(false);

	useEffect(() => {
		const node = ref.current;
		if (!node) return;

		const observer = new IntersectionObserver(
			(entries) => {
				if (!entries[0]?.isIntersecting || started.current) return;
				started.current = true;
				const start = performance.now();
				const tick = (now: number) => {
					const progress = Math.min(1, (now - start) / duration);
					const eased = 1 - Math.pow(1 - progress, 3);
					setValue(to * eased);
					if (progress < 1) requestAnimationFrame(tick);
				};
				requestAnimationFrame(tick);
			},
			{ threshold: 0.4 },
		);

		observer.observe(node);
		return () => observer.disconnect();
	}, [to, duration]);

	return (
		<span ref={ref} className={className}>
			{value.toLocaleString("en-US", { minimumFractionDigits: decimals, maximumFractionDigits: decimals })}
			{suffix}
		</span>
	);
}
