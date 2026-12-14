import { AnimatePresence, motion } from "motion/react";
import { AlertTriangle, CheckCircle2, Info, X } from "lucide-react";
import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from "react";
import { createPortal } from "react-dom";
import { cn } from "../../lib/cn";

export type ToastVariant = "default" | "success" | "error" | "info";

export type ToastOptions = {
	title: string;
	description?: string;
	variant?: ToastVariant;
	duration?: number;
};

type ToastItem = ToastOptions & { id: number };

type ToastApi = { push: (toast: ToastOptions) => void };

const ToastContext = createContext<ToastApi | null>(null);

const variantStyles: Record<ToastVariant, { icon: ReactNode; accent: string }> = {
	default: { icon: null, accent: "bg-line-strong" },
	success: { icon: <CheckCircle2 className="size-4 text-brand" />, accent: "bg-brand" },
	error: { icon: <AlertTriangle className="size-4 text-danger" />, accent: "bg-danger" },
	info: { icon: <Info className="size-4 text-accent" />, accent: "bg-accent" },
};

function ToastCard({ toast, onDismiss }: { toast: ToastItem; onDismiss: (id: number) => void }) {
	const variant = toast.variant ?? "default";
	const style = variantStyles[variant];
	const duration = toast.duration ?? 4200;

	return (
		<motion.div
			layout
			initial={{ opacity: 0, x: 40, scale: 0.96 }}
			animate={{ opacity: 1, x: 0, scale: 1 }}
			exit={{ opacity: 0, x: 32, scale: 0.96 }}
			transition={{ type: "spring", stiffness: 420, damping: 32 }}
			className="pointer-events-auto relative w-80 overflow-hidden rounded-xl border border-line bg-canvas-elevated p-3.5 shadow-[0_24px_70px_-20px_rgba(0,0,0,0.7)]"
		>
			<div className="flex items-start gap-2.5">
				{style.icon && <span className="mt-0.5 shrink-0">{style.icon}</span>}
				<div className="min-w-0 flex-1">
					<p className="text-[13px] font-semibold text-ink">{toast.title}</p>
					{toast.description && <p className="mt-0.5 text-xs leading-relaxed text-muted">{toast.description}</p>}
				</div>
				<button
					type="button"
					onClick={() => onDismiss(toast.id)}
					aria-label="Dismiss notification"
					className="rounded p-0.5 text-muted transition-colors hover:text-ink"
				>
					<X className="size-3.5" />
				</button>
			</div>
			<motion.span
				initial={{ width: "100%" }}
				animate={{ width: 0 }}
				transition={{ duration: duration / 1000, ease: "linear" }}
				className={cn("absolute bottom-0 left-0 h-0.5", style.accent)}
			/>
		</motion.div>
	);
}

export function ToastProvider({ children }: { children: ReactNode }) {
	const [toasts, setToasts] = useState<ToastItem[]>([]);
	const nextId = useMemo(() => ({ value: 0 }), []);

	const dismiss = useCallback((id: number) => {
		setToasts((prev) => prev.filter((toast) => toast.id !== id));
	}, []);

	const push = useCallback(
		(options: ToastOptions) => {
			const id = ++nextId.value;
			setToasts((prev) => [...prev.slice(-3), { ...options, id }]);
			window.setTimeout(() => dismiss(id), options.duration ?? 4200);
		},
		[dismiss, nextId],
	);

	return (
		<ToastContext.Provider value={{ push }}>
			{children}
			{typeof document !== "undefined" &&
				createPortal(
					<div className="pointer-events-none fixed bottom-4 right-4 z-[100] flex flex-col items-end gap-2">
						<AnimatePresence initial={false}>
							{toasts.map((toast) => (
								<ToastCard key={toast.id} toast={toast} onDismiss={dismiss} />
							))}
						</AnimatePresence>
					</div>,
					document.body,
				)}
		</ToastContext.Provider>
	);
}

export function useToast() {
	const context = useContext(ToastContext);
	if (!context) throw new Error("useToast must be used inside <ToastProvider>");
	return context;
}
