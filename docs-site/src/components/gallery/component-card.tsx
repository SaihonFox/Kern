import { ArrowUpRight } from "lucide-react";
import { Link } from "react-router-dom";
import type { ComponentEntry } from "../../gallery/types";
import { Badge } from "../ui/badge";
import { SpotlightCard } from "../motion/spotlight-card";

export function ComponentCard({ entry }: { entry: ComponentEntry }) {
	const preview = entry.examples[0];

	return (
		<div className="group relative h-full">
			<SpotlightCard className="flex h-full flex-col rounded-2xl border border-line bg-surface transition-all duration-300 group-hover:-translate-y-0.5 group-hover:border-line-strong group-hover:shadow-[0_30px_70px_-40px_rgba(0,0,0,0.7)]">
				<div className="pointer-events-none relative h-40 shrink-0 overflow-hidden border-b border-line preview-surface">
					<div className="absolute inset-0 flex items-center justify-center p-5 [&_*]:transition-none" inert>
						<div className="max-h-full w-full max-w-[280px] scale-90 overflow-hidden">{preview?.render()}</div>
					</div>
					<div className="absolute inset-x-0 bottom-0 h-10 bg-gradient-to-t from-surface to-transparent" />
				</div>
				<div className="flex flex-1 flex-col p-4">
					<div className="flex items-start justify-between gap-2">
						<p className="text-[13px] font-semibold text-ink">{entry.name}</p>
						<ArrowUpRight className="size-4 text-muted transition-all duration-300 group-hover:-translate-y-0.5 group-hover:translate-x-0.5 group-hover:text-brand" />
					</div>
					<p className="mt-1 line-clamp-2 text-[11.5px] leading-relaxed text-muted">{entry.description}</p>
					<div className="mt-auto flex flex-wrap items-center gap-1.5 pt-3">
						<Badge size="sm" variant="outline">
							{entry.category}
						</Badge>
						<Badge size="sm" variant="neutral">
							{entry.examples.length} examples
						</Badge>
						{entry.status === "new" && (
							<Badge size="sm" variant="violet">
								new
							</Badge>
						)}
					</div>
				</div>
			</SpotlightCard>
			<Link
				to={`/components/${entry.slug}`}
				aria-label={`Open ${entry.name}`}
				className="absolute inset-0 rounded-2xl focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand"
			/>
		</div>
	);
}
