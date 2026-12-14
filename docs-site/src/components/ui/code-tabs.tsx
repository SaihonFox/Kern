import { useState } from "react";
import { CodeBlock, type CodeLanguage } from "./code-block";

export type CodeTab = {
	label: string;
	code: string;
	language?: CodeLanguage;
};

export function CodeTabs({ tabs }: { tabs: CodeTab[] }) {
	const [active, setActive] = useState(0);
	const current = tabs[active] ?? tabs[0];

	if (!current) return null;

	return (
		<div className="overflow-hidden rounded-xl border border-line bg-code-bg">
			<div className="flex items-center gap-1 border-b border-white/[0.07] px-2 py-1.5">
				{tabs.map((tab, index) => (
					<button
						key={tab.label}
						type="button"
						onClick={() => setActive(index)}
						className={
							index === active
								? "rounded-md bg-white/[0.09] px-2.5 py-1 font-mono text-[11px] text-white/90"
								: "rounded-md px-2.5 py-1 font-mono text-[11px] text-white/40 transition-colors hover:text-white/70"
						}
					>
						{tab.label}
					</button>
				))}
			</div>
			<CodeBlock code={current.code} language={current.language ?? "kern"} showLineNumbers={false} bare showCopy={false} />
		</div>
	);
}
