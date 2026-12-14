import { ArrowDown, ArrowUp } from "lucide-react";
import { useMemo, useState, type ReactNode } from "react";
import { cn } from "../../lib/cn";

export type Column<T> = {
	key: string;
	header: string;
	align?: "left" | "right" | "center";
	sortable?: boolean;
	render?: (row: T) => ReactNode;
	className?: string;
};

export type DataTableProps<T extends Record<string, unknown>> = {
	columns: Column<T>[];
	rows: T[];
	caption?: string;
	striped?: boolean;
	className?: string;
};

export function DataTable<T extends Record<string, unknown>>({ columns, rows, caption, striped = false, className }: DataTableProps<T>) {
	const [sort, setSort] = useState<{ key: string; dir: "asc" | "desc" } | null>(null);

	const sorted = useMemo(() => {
		if (!sort) return rows;
		const factor = sort.dir === "asc" ? 1 : -1;
		return [...rows].sort((a, b) => {
			const left = a[sort.key];
			const right = b[sort.key];
			if (typeof left === "number" && typeof right === "number") return (left - right) * factor;
			return String(left).localeCompare(String(right)) * factor;
		});
	}, [rows, sort]);

	const toggleSort = (key: string) => {
		setSort((prev) => {
			if (prev?.key !== key) return { key, dir: "asc" };
			return { key, dir: prev.dir === "asc" ? "desc" : "asc" };
		});
	};

	return (
		<div className={cn("overflow-x-auto rounded-xl border border-line", className)}>
			<table className="w-full border-collapse text-left text-[13px]">
				{caption && <caption className="px-4 py-3 text-left text-xs text-muted">{caption}</caption>}
				<thead>
					<tr className="border-b border-line bg-surface-2/60">
						{columns.map((column) => (
							<th
								key={column.key}
								scope="col"
								className={cn(
									"px-4 py-2.5 text-[11px] font-semibold uppercase tracking-wider text-muted",
									column.align === "right" && "text-right",
									column.align === "center" && "text-center",
									column.className,
								)}
							>
								{column.sortable ? (
									<button
										type="button"
										onClick={() => toggleSort(column.key)}
										className={cn(
											"inline-flex items-center gap-1 transition-colors hover:text-ink",
											column.align === "right" && "flex-row-reverse",
										)}
									>
										{column.header}
										{sort?.key === column.key ? (
											sort.dir === "asc" ? (
												<ArrowUp className="size-3" />
											) : (
												<ArrowDown className="size-3" />
											)
										) : (
											<ArrowUp className="size-3 opacity-25" />
										)}
									</button>
								) : (
									column.header
								)}
							</th>
						))}
					</tr>
				</thead>
				<tbody>
					{sorted.map((row, rowIndex) => (
						<tr
							key={rowIndex}
							className={cn(
								"border-b border-line/70 transition-colors last:border-0 hover:bg-surface-2/50",
								striped && rowIndex % 2 === 1 && "bg-surface-2/25",
							)}
						>
							{columns.map((column) => (
								<td
									key={column.key}
									className={cn(
										"px-4 py-2.5 text-ink-soft",
										column.align === "right" && "text-right",
										column.align === "center" && "text-center",
										column.className,
									)}
								>
									{column.render ? column.render(row) : String(row[column.key] ?? "")}
								</td>
							))}
						</tr>
					))}
				</tbody>
			</table>
		</div>
	);
}
