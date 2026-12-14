import { motion, useReducedMotion } from "motion/react";
import type { ReactNode } from "react";

export type RevealProps = {
	children: ReactNode;
	delay?: number;
	y?: number;
	className?: string;
	once?: boolean;
};

export function Reveal({ children, delay = 0, y = 20, className, once = true }: RevealProps) {
	const reduce = useReducedMotion();
	return (
		<motion.div
			className={className}
			initial={reduce ? false : { opacity: 0, y }}
			whileInView={{ opacity: 1, y: 0 }}
			viewport={{ once, margin: "-70px" }}
			transition={{ duration: 0.6, delay, ease: [0.2, 0.7, 0.2, 1] }}
		>
			{children}
		</motion.div>
	);
}

export function Stagger({ children, className, delay = 0 }: { children: ReactNode; className?: string; delay?: number }) {
	return (
		<motion.div
			className={className}
			initial="hidden"
			whileInView="show"
			viewport={{ once: true, margin: "-60px" }}
			variants={{
				hidden: {},
				show: { transition: { staggerChildren: 0.08, delayChildren: delay } },
			}}
		>
			{children}
		</motion.div>
	);
}

export function StaggerItem({ children, className }: { children: ReactNode; className?: string }) {
	return (
		<motion.div
			className={className}
			variants={{
				hidden: { opacity: 0, y: 18 },
				show: { opacity: 1, y: 0, transition: { duration: 0.5, ease: [0.2, 0.7, 0.2, 1] } },
			}}
		>
			{children}
		</motion.div>
	);
}
