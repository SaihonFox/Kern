import { AnimatePresence, motion } from "motion/react";
import { Moon, Sun } from "lucide-react";
import { useTheme } from "../../lib/theme";
import { cn } from "../../lib/cn";

export function ThemeToggle({ className }: { className?: string }) {
	const { theme, toggle } = useTheme();
	const dark = theme === "dark";

	return (
		<button
			type="button"
			onClick={toggle}
			aria-label={dark ? "Switch to light theme" : "Switch to dark theme"}
			title={dark ? "Light theme" : "Dark theme"}
			className={cn(
				"relative inline-flex size-9 items-center justify-center overflow-hidden rounded-lg border border-line bg-surface-2 text-ink-soft transition-colors hover:border-line-strong hover:text-ink",
				className,
			)}
		>
			<AnimatePresence mode="wait" initial={false}>
				<motion.span
					key={theme}
					initial={{ y: 12, opacity: 0, rotate: -30 }}
					animate={{ y: 0, opacity: 1, rotate: 0 }}
					exit={{ y: -12, opacity: 0, rotate: 30 }}
					transition={{ duration: 0.18 }}
					className="absolute inset-0 flex items-center justify-center"
				>
					{dark ? <Moon className="size-4" /> : <Sun className="size-4" />}
				</motion.span>
			</AnimatePresence>
		</button>
	);
}
