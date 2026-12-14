import { AnimatePresence, motion } from "motion/react";
import { Code2, Eye } from "lucide-react";
import { useState } from "react";
import { CodeBlock } from "../ui/code-block";
import { SegmentedControl } from "../ui/segmented-control";
import type { GalleryExample } from "../../gallery/types";

export function ExamplePreview({ example }: { example: GalleryExample }) {
	const [mode, setMode] = useState<"preview" | "code">("preview");

	return (
		<div className="overflow-hidden rounded-2xl border border-line bg-surface">
			<div className="flex flex-wrap items-center justify-between gap-3 border-b border-line px-4 py-3">
				<div className="min-w-0">
					<p className="text-[13px] font-semibold text-ink">{example.title}</p>
					{example.description && <p className="mt-0.5 text-xs leading-relaxed text-muted">{example.description}</p>}
				</div>
				<SegmentedControl
					size="sm"
					value={mode}
					onChange={(value) => setMode(value as "preview" | "code")}
					options={[
						{
							value: "preview",
							label: (
								<>
									<Eye className="size-3.5" /> Preview
								</>
							),
						},
						{
							value: "code",
							label: (
								<>
									<Code2 className="size-3.5" /> Code
								</>
							),
						},
					]}
				/>
			</div>
			<AnimatePresence mode="wait" initial={false}>
				{mode === "preview" ? (
					<motion.div
						key="preview"
						initial={{ opacity: 0 }}
						animate={{ opacity: 1 }}
						exit={{ opacity: 0 }}
						transition={{ duration: 0.16 }}
						className="preview-surface flex min-h-[210px] items-center justify-center p-6 sm:p-8"
					>
						{example.render()}
					</motion.div>
				) : (
					<motion.div
						key="code"
						initial={{ opacity: 0 }}
						animate={{ opacity: 1 }}
						exit={{ opacity: 0 }}
						transition={{ duration: 0.16 }}
					>
						<CodeBlock code={example.code} showLineNumbers={false} maxHeight={420} className="rounded-none border-0" />
					</motion.div>
				)}
			</AnimatePresence>
		</div>
	);
}
