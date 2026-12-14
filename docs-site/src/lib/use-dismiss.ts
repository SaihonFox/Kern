import { useEffect, type RefObject } from "react";

/** Close a floating surface on outside pointer-down. */
export function useDismiss<T extends HTMLElement>(
	ref: RefObject<T | null>,
	enabled: boolean,
	onDismiss: () => void,
) {
	useEffect(() => {
		if (!enabled) return;
		const onPointer = (event: PointerEvent) => {
			const node = ref.current;
			if (node && !node.contains(event.target as Node)) onDismiss();
		};
		document.addEventListener("pointerdown", onPointer);
		return () => document.removeEventListener("pointerdown", onPointer);
	}, [ref, enabled, onDismiss]);
}

/** Escape closes a floating surface. */
export function useEscape(enabled: boolean, onEscape: () => void) {
	useEffect(() => {
		if (!enabled) return;
		const onKey = (event: KeyboardEvent) => {
			if (event.key === "Escape") onEscape();
		};
		document.addEventListener("keydown", onKey);
		return () => document.removeEventListener("keydown", onKey);
	}, [enabled, onEscape]);
}
