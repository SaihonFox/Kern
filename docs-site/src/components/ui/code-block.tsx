import { Check, Copy } from "lucide-react";
import { useMemo, useState } from "react";
import { cn } from "../../lib/cn";
import { highlightGeneric, highlightKern, type Token } from "../../lib/highlight";

export type CodeLanguage = "kern" | "bash" | "json" | "text";

export type CodeBlockProps = {
	code: string;
	language?: CodeLanguage;
	filename?: string;
	showLineNumbers?: boolean;
	showCopy?: boolean;
	maxHeight?: number | string;
	bare?: boolean;
	className?: string;
};

function renderLine(line: Token[], key: number) {
	return (
		<div key={key} className="flex min-h-[1.5rem]">
			{line.length === 0 ? (
				<span>{" "}</span>
			) : (
				line.map((token, index) => (
					<span key={index} className={`tk-${token.kind}`}>
						{token.text}
					</span>
				))
			)}
		</div>
	);
}

export function CodeBlock({
	code,
	language = "kern",
	filename,
	showLineNumbers = true,
	showCopy = true,
	maxHeight,
	bare = false,
	className,
}: CodeBlockProps) {
	const [copied, setCopied] = useState(false);
	const lines = useMemo(
		() => (language === "kern" ? highlightKern(code) : highlightGeneric(code, language)),
		[code, language],
	);

	const copy = async () => {
		try {
			await navigator.clipboard.writeText(code);
			setCopied(true);
			window.setTimeout(() => setCopied(false), 1600);
		} catch {
			setCopied(false);
		}
	};

	return (
		<div
			className={cn(
				"overflow-hidden bg-code-bg",
				!bare && "rounded-xl border border-line",
				className,
			)}
		>
			{(filename || showCopy) && (
				<div className="flex items-center justify-between gap-3 border-b border-white/[0.07] px-4 py-2">
					<span className="truncate font-mono text-[11px] text-white/45">
						{filename ?? (language === "kern" ? "kern" : language)}
					</span>
					{showCopy && (
						<button
							type="button"
							onClick={copy}
							className="inline-flex items-center gap-1.5 rounded-md px-1.5 py-1 text-[11px] font-medium text-white/50 transition-colors hover:bg-white/5 hover:text-white/90"
							aria-label={copied ? "Copied" : "Copy code"}
						>
							{copied ? <Check className="size-3.5 text-brand" /> : <Copy className="size-3.5" />}
							{copied ? "Copied" : "Copy"}
						</button>
					)}
				</div>
			)}
			<div className="overflow-auto" style={maxHeight ? { maxHeight } : undefined}>
				<pre className="code-kern min-w-max px-4 py-4 font-mono text-[12.5px] leading-6">
					<code>
						{lines.map((line, index) => (
							<div key={index} className="flex">
								{showLineNumbers && (
									<span className="mr-4 w-6 shrink-0 select-none text-right text-white/20">{index + 1}</span>
								)}
								<span className="flex-1">{renderLine(line, index)}</span>
							</div>
						))}
					</code>
				</pre>
			</div>
		</div>
	);
}
