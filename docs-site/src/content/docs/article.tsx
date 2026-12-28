import { memo, useEffect, useRef } from "react";
import { useNavigate } from "react-router-dom";

// HTML собирается из файлов репозитория в generate.mjs. Встроенный HTML экранируется.
export function article(html: string) {
	return memo(function Article() {
		const root = useRef<HTMLDivElement>(null);
		const navigate = useNavigate();
		useEffect(() => {
			const container = root.current!;
			const buttons = Array.from(container.querySelectorAll("pre"), pre => {
				const button = document.createElement("button");
				button.type = "button";
				button.textContent = "Copy";
				const code = pre.textContent;
				button.onclick = async () => {
					try {
						await navigator.clipboard.writeText(code);
						button.textContent = "Copied";
					} catch {
						button.textContent = "Copy failed";
					}
					window.setTimeout(() => { button.textContent = "Copy"; }, 1800);
				};
				pre.prepend(button);
				return button;
			});
			return () => buttons.forEach(button => button.remove());
		}, []);
		return (
			<div
				className="manual"
				ref={root}
				onClick={event => {
					if (event.button || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
					const href = (event.target as Element).closest("a")?.getAttribute("href");
					if (href?.startsWith("/docs/")) {
						event.preventDefault();
						navigate(href);
					}
				}}
				dangerouslySetInnerHTML={{ __html: html }}
			/>
		);
	});
}
