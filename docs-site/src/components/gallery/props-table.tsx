import type { PropDoc } from "../../gallery/types";

export function PropsTable({ props }: { props: PropDoc[] }) {
	return (
		<div className="overflow-x-auto rounded-2xl border border-line">
			<table className="w-full border-collapse text-left text-[13px]">
				<thead>
					<tr className="border-b border-line bg-surface-2/60">
						<th className="px-4 py-2.5 text-[10px] font-semibold uppercase tracking-wider text-muted">Prop</th>
						<th className="px-4 py-2.5 text-[10px] font-semibold uppercase tracking-wider text-muted">Type</th>
						<th className="hidden px-4 py-2.5 text-[10px] font-semibold uppercase tracking-wider text-muted sm:table-cell">
							Default
						</th>
						<th className="px-4 py-2.5 text-[10px] font-semibold uppercase tracking-wider text-muted">Description</th>
					</tr>
				</thead>
				<tbody>
					{props.map((prop) => (
						<tr key={prop.name} className="border-b border-line/70 last:border-0 hover:bg-surface-2/40">
							<td className="whitespace-nowrap px-4 py-2.5 font-mono text-xs text-ink">{prop.name}</td>
							<td className="max-w-[240px] px-4 py-2.5 font-mono text-[11px] leading-relaxed text-brand">{prop.type}</td>
							<td className="hidden whitespace-nowrap px-4 py-2.5 font-mono text-[11px] text-muted sm:table-cell">
								{prop.default ?? "—"}
							</td>
							<td className="px-4 py-2.5 text-xs leading-relaxed text-ink-soft">{prop.description}</td>
						</tr>
					))}
				</tbody>
			</table>
		</div>
	);
}
