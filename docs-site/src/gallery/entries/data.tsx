import { CircleCheck, CircleDashed, CircleDot, GitCommitHorizontal, Rocket, TestTube2, Timer, Zap } from "lucide-react";
import { Badge } from "../../components/ui/badge";
import { CodeBlock } from "../../components/ui/code-block";
import { CodeTabs } from "../../components/ui/code-tabs";
import { DataTable, type Column } from "../../components/ui/data-table";
import { StatCard } from "../../components/ui/stat-card";
import { Timeline } from "../../components/ui/timeline";
import type { ComponentEntry } from "../types";

type ModuleRow = {
	name: string;
	kind: string;
	lines: number;
	tests: number;
	status: string;
};

const moduleRows: ModuleRow[] = [
	{ name: "kern.lexer", kind: "Core", lines: 1840, tests: 214, status: "stable" },
	{ name: "kern.parser", kind: "Core", lines: 2630, tests: 302, status: "stable" },
	{ name: "kern.binder", kind: "Core", lines: 3120, tests: 388, status: "stable" },
	{ name: "kern.num", kind: "Library", lines: 940, tests: 91, status: "beta" },
	{ name: "kern.wasm", kind: "Target", lines: 610, tests: 42, status: "new" },
];

const moduleColumns: Column<ModuleRow>[] = [
	{ key: "name", header: "Module", sortable: true, render: (row) => <span className="font-mono text-xs text-ink">{row.name}</span> },
	{ key: "kind", header: "Kind", sortable: true, render: (row) => <span className="text-muted">{row.kind}</span> },
	{ key: "lines", header: "Lines", sortable: true, align: "right", render: (row) => <span className="font-mono text-xs">{row.lines.toLocaleString("en-US")}</span> },
	{ key: "tests", header: "Tests", sortable: true, align: "right", render: (row) => <span className="font-mono text-xs">{row.tests}</span> },
	{
		key: "status",
		header: "Status",
		align: "right",
		render: (row) => (
			<Badge variant={row.status === "stable" ? "brand" : row.status === "beta" ? "warning" : "info"} size="sm">
				{row.status}
			</Badge>
		),
	},
];

function DataTableDemo() {
	return (
		<div className="w-full">
			<DataTable columns={moduleColumns} rows={moduleRows} caption="Click a column header to sort." />
		</div>
	);
}

function DataTableStripedDemo() {
	return (
		<div className="w-full">
			<DataTable
				striped
				columns={moduleColumns.slice(0, 3)}
				rows={moduleRows}
				caption="Striped rows emphasise density."
			/>
		</div>
	);
}

const kernSample = `unit Point(f64 x, f64 y) {
	f64 len => ($x ** 2 + $y ** 2) ** 0.5

	op +(Point other) -> Point
		Point($x + other.x, $y + other.y)
}

fun main {
	Point a(3.0, 4.0)
	Point b(1.0, 2.0)
	Point c = a + b
	println(f"len = \${c.len:.2f}") // len = 7.21
}`;

function CodeBlockDemo() {
	return (
		<div className="w-full max-w-lg">
			<CodeBlock code={kernSample} filename="point.kern" maxHeight={280} />
		</div>
	);
}

function CodeTabsDemo() {
	return (
		<div className="w-full max-w-lg">
			<CodeTabs
				tabs={[
					{ label: "point.kern", code: kernSample },
					{
						label: "shell",
						language: "bash",
						code: `kernc check examples/03_units\nkernc run examples/03_units/src/main.kern`,
					},
					{
						label: "output",
						language: "text",
						code: "len = 5.00",
					},
				]}
			/>
		</div>
	);
}

function StatDemo() {
	return (
		<div className="grid w-full max-w-2xl gap-3 sm:grid-cols-3">
			<StatCard label="Test suite" value="1,171" delta="+68" icon={TestTube2} spark={[820, 840, 870, 910, 960, 1010, 1090, 1171]} footer="since v0.1.0" />
			<StatCard label="Build time" value="8.4s" delta="-1.2s" trend="down" icon={Timer} spark={[14, 13, 12, 12.5, 11, 10, 9, 8.4]} footer="clean build" />
			<StatCard label="Signatures" value="1,667" delta="+214" icon={Zap} spark={[980, 1040, 1120, 1210, 1330, 1450, 1560, 1667]} footer="API reference" />
		</div>
	);
}

function TimelineDemo() {
	return (
		<div className="w-full max-w-md rounded-xl border border-line bg-surface p-5">
			<Timeline
				items={[
					{ title: "Commit pushed", description: "feat: webassembly output", time: "12:04", done: true, icon: <GitCommitHorizontal className="size-3" /> },
					{ title: "Build", description: "42 modules compiled in 8.4s", time: "12:04", done: true, icon: <Rocket className="size-3" /> },
					{ title: "Tests", description: "1,171 passed · 0 failed", time: "12:06", done: true, icon: <CircleCheck className="size-3" /> },
					{ title: "Publish", description: "Uploading artifacts to the edge", time: "12:07", active: true, icon: <CircleDot className="size-3" /> },
					{ title: "Verify", time: "—", icon: <CircleDashed className="size-3" /> },
				]}
			/>
		</div>
	);
}

export const dataEntries: ComponentEntry[] = [
	{
		slug: "data-table",
		name: "Data table",
		description: "A compact sortable table with alignment, custom cells and a striped option.",
		category: "Data display",
		tags: ["table", "sort", "grid"],
		examples: [
			{
				id: "sortable",
				title: "Sortable columns",
				description: "Click headers marked sortable to cycle ascending, descending and back.",
				code: `const columns: Column<ModuleRow>[] = [
	{ key: "name", header: "Module", sortable: true },
	{ key: "lines", header: "Lines", align: "right", sortable: true },
	{ key: "status", header: "Status", render: (row) => <Badge>{row.status}</Badge> },
]

<DataTable columns={columns} rows={rows} caption="Click a header to sort." />`,
				render: () => <DataTableDemo />,
			},
			{
				id: "striped",
				title: "Striped",
				description: "Alternating rows help when the table is dense.",
				code: `<DataTable striped columns={columns} rows={rows} />`,
				render: () => <DataTableStripedDemo />,
			},
		],
		props: [
			{ name: "columns", type: "Column<T>[]", description: "Key, header, alignment, sortable flag and optional cell renderer." },
			{ name: "rows", type: "T[]", description: "Plain objects keyed by column key." },
			{ name: "caption", type: "string", description: "Short description above the table." },
			{ name: "striped", type: "boolean", default: "false", description: "Alternating row background." },
		],
	},
	{
		slug: "code-block",
		name: "Code block",
		description: "Kern-aware syntax highlighting, optional filename bar, copy button and scroll limits.",
		category: "Data display",
		tags: ["code", "syntax", "snippet"],
		status: "stable",
		examples: [
			{
				id: "kern",
				title: "Kern snippet",
				description: "The built-in tokenizer colours keywords, units, strings, numbers and attributes without a heavy highlighter.",
				code: `<CodeBlock code={source} filename="point.kern" maxHeight={280} />`,
				render: () => <CodeBlockDemo />,
			},
			{
				id: "tabs",
				title: "Tabbed examples",
				description: "Combine source, shell commands and output in one frame.",
				code: `<CodeTabs tabs={[
	{ label: "point.kern", code: source },
	{ label: "shell", language: "bash", code: commands },
	{ label: "output", language: "text", code: "len = 5.00" },
]} />`,
				render: () => <CodeTabsDemo />,
			},
		],
		props: [
			{ name: "code", type: "string", description: "Source text to render." },
			{ name: "language", type: '"kern" | "bash" | "json" | "text"', default: '"kern"', description: "Token set used for highlighting." },
			{ name: "filename", type: "string", description: "Shown in the top bar." },
			{ name: "showLineNumbers", type: "boolean", default: "true", description: "Gutter with line numbers." },
			{ name: "showCopy", type: "boolean", default: "true", description: "Copy-to-clipboard button." },
			{ name: "maxHeight", type: "number | string", description: "Enables vertical scrolling beyond this height." },
		],
	},
	{
		slug: "stat-card",
		name: "Stat card",
		description: "A metric tile with trend delta and an SVG sparkline.",
		category: "Data display",
		tags: ["metric", "kpi", "chart"],
		examples: [
			{
				id: "basic",
				title: "Metrics",
				description: "Sparklines are plain inline SVG, so they inherit the accent colour.",
				code: `<StatCard label="Test suite" value="1,171" delta="+68"
	icon={TestTube2} spark={[820, 840, 960, 1171]} footer="since v0.1.0" />`,
				render: () => <StatDemo />,
			},
		],
		props: [
			{ name: "label", type: "string", description: "Metric name." },
			{ name: "value", type: "string", description: "Formatted value." },
			{ name: "delta", type: "string", description: "Change label, e.g. +12%." },
			{ name: "trend", type: '"up" | "down"', default: '"up"', description: "Colour of the delta badge." },
			{ name: "spark", type: "number[]", description: "Optional series for the sparkline." },
		],
	},
	{
		slug: "timeline",
		name: "Timeline",
		description: "A vertical event list with done, active and pending states.",
		category: "Data display",
		tags: ["steps", "history", "pipeline"],
		examples: [
			{
				id: "pipeline",
				title: "Pipeline",
				description: "Completed steps show a check; the active step pulses in the brand tone.",
				code: `<Timeline items={[
	{ title: "Commit pushed", time: "12:04", done: true },
	{ title: "Build", description: "42 modules in 8.4s", done: true },
	{ title: "Publish", time: "12:07", active: true },
	{ title: "Verify", time: "—" },
]} />`,
				render: () => <TimelineDemo />,
			},
		],
		props: [
			{ name: "items", type: "TimelineItem[]", description: "Title, description, time, icon and state flags." },
			{ name: "done", type: "boolean", description: "Renders a check mark in a filled circle." },
			{ name: "active", type: "boolean", description: "Highlights the current step." },
		],
	},
];
