import {
	BookOpen,
	ChevronDown,
	Copy,
	Download,
	ExternalLink,
	GitBranch,
	Grid2x2,
	LayoutList,
	Pencil,
	Settings,
	Share2,
	Trash2,
	User,
} from "lucide-react";
import { useState, type ReactNode } from "react";
import { Badge } from "../../components/ui/badge";
import { Breadcrumbs } from "../../components/ui/breadcrumbs";
import { Button } from "../../components/ui/button";
import { DropdownMenu } from "../../components/ui/dropdown-menu";
import { Pagination } from "../../components/ui/pagination";
import { SegmentedControl } from "../../components/ui/segmented-control";
import { Tabs } from "../../components/ui/tabs";
import type { ComponentEntry } from "../types";

function TabsUnderlineDemo() {
	const [tab, setTab] = useState("overview");
	const panels: Record<string, ReactNode> = {
		overview: (
			<p className="text-[13px] leading-relaxed text-muted">
				Kern compiles to a compact bytecode and runs on a small VM. The same program can target a desktop
				runtime, WebAssembly or Native AOT.
			</p>
		),
		grammar: (
			<p className="text-[13px] leading-relaxed text-muted">
				The grammar is expression-oriented: blocks, matches and if-branches all produce values.
			</p>
		),
		changelog: (
			<div className="space-y-1.5 text-[13px] text-muted">
				<p className="text-ink">0.2.0 — WebAssembly output, rectangular QR, parser combinators.</p>
				<p className="text-ink">0.1.3 — LSP rename, debugger attach by PID.</p>
			</div>
		),
	};

	return (
		<div className="w-full max-w-lg">
			<Tabs
				value={tab}
				onChange={setTab}
				items={[
					{ id: "overview", label: "Overview" },
					{ id: "grammar", label: "Grammar" },
					{ id: "changelog", label: "Changelog", badge: <Badge size="sm" variant="brand">3</Badge> },
				]}
			/>
			<div className="pt-4">{panels[tab]}</div>
		</div>
	);
}

function TabsPillsDemo() {
	const [tab, setTab] = useState("code");
	return (
		<div className="w-full max-w-lg">
			<Tabs
				variant="pills"
				value={tab}
				onChange={setTab}
				items={[
					{ id: "code", label: "Code", icon: <BookOpen className="size-3.5" /> },
					{ id: "preview", label: "Preview", icon: <LayoutList className="size-3.5" /> },
					{ id: "history", label: "History", icon: <GitBranch className="size-3.5" />, disabled: true },
				]}
			/>
			<div className="mt-4 rounded-lg border border-line bg-surface-2/60 p-4 font-mono text-xs text-muted">
				{tab === "code" ? "fun main { println(\"hello, kern\") } // hello, kern" : "Rendered output: hello, kern"}
			</div>
		</div>
	);
}

function BreadcrumbsDemo() {
	return (
		<div className="flex flex-col items-center gap-4">
			<Breadcrumbs items={[{ label: "Docs", href: "/docs" }, { label: "Patterns", href: "/docs/patterns" }, { label: "Guards" }]} />
			<Breadcrumbs items={[{ label: "Components", href: "/components" }, { label: "Button" }]} />
		</div>
	);
}

function PaginationDemo() {
	const [page, setPage] = useState(4);
	return (
		<div className="flex flex-col items-center gap-4">
			<Pagination page={page} totalPages={12} onChange={setPage} />
			<p className="font-mono text-[11px] text-muted">page = {page}</p>
		</div>
	);
}

function PaginationShortDemo() {
	const [page, setPage] = useState(2);
	return (
		<div className="flex flex-col items-center gap-4">
			<Pagination page={page} totalPages={5} onChange={setPage} siblingCount={0} />
			<p className="text-xs text-muted">With `siblingCount={0}` for narrow layouts.</p>
		</div>
	);
}

function DropdownDemo() {
	return (
		<div className="flex flex-wrap items-center justify-center gap-3">
			<DropdownMenu
				trigger={
					<Button variant="secondary" trailing={<ChevronDown className="size-4" />}>
						Actions
					</Button>
				}
				items={[
					{ label: "Edit project", icon: <Pencil className="size-3.5" />, shortcut: "E" },
					{ label: "Duplicate", icon: <Copy className="size-3.5" />, shortcut: "D" },
					{ label: "Download", icon: <Download className="size-3.5" /> },
					{ label: "Share", icon: <Share2 className="size-3.5" />, disabled: true },
					{ label: "", separator: true },
					{ label: "Delete project", icon: <Trash2 className="size-3.5" />, danger: true, shortcut: "⌫" },
				]}
			/>
			<DropdownMenu
				align="end"
				trigger={
					<Button size="icon" variant="outline" aria-label="Account menu">
						<User className="size-4" />
					</Button>
				}
				items={[
					{ label: "Profile", icon: <User className="size-3.5" /> },
					{ label: "Settings", icon: <Settings className="size-3.5" /> },
					{ label: "", separator: true },
					{ label: "Sign out", icon: <ExternalLink className="size-3.5" /> },
				]}
			/>
		</div>
	);
}

function SegmentedDemo() {
	const [view, setView] = useState("grid");
	return (
		<div className="flex flex-col items-center gap-3">
			<SegmentedControl
				value={view}
				onChange={setView}
				options={[
					{ value: "grid", label: <span className="flex items-center gap-1.5"><Grid2x2 className="size-3.5" /> Grid</span> },
					{ value: "list", label: <span className="flex items-center gap-1.5"><LayoutList className="size-3.5" /> List</span> },
				]}
			/>
			<p className="text-xs text-muted">View: {view}</p>
		</div>
	);
}

function SegmentedSizesDemo() {
	const [range, setRange] = useState("7d");
	return (
		<div className="flex flex-col items-center gap-4">
			<SegmentedControl
				size="sm"
				value={range}
				onChange={setRange}
				options={[
					{ value: "24h", label: "24h" },
					{ value: "7d", label: "7d" },
					{ value: "30d", label: "30d" },
					{ value: "all", label: "All" },
				]}
			/>
			<SegmentedControl
				fullWidth
				className="w-64"
				value={range}
				onChange={setRange}
				options={[
					{ value: "24h", label: "24h" },
					{ value: "7d", label: "7d" },
					{ value: "30d", label: "30d" },
				]}
			/>
		</div>
	);
}

export const navigationEntries: ComponentEntry[] = [
	{
		slug: "tabs",
		name: "Tabs",
		description: "Underline and pill tabs with a spring-animated indicator, badges and disabled items.",
		category: "Navigation",
		tags: ["navigation", "switch", "panels"],
		status: "stable",
		examples: [
			{
				id: "underline",
				title: "Underline",
				description: "The indicator slides between items with a shared layout animation.",
				code: `<Tabs value={tab} onChange={setTab}
	items={[
		{ id: "overview", label: "Overview" },
		{ id: "grammar", label: "Grammar" },
		{ id: "changelog", label: "Changelog", badge: <Badge>3</Badge> },
	]} />`,
				render: () => <TabsUnderlineDemo />,
			},
			{
				id: "pills",
				title: "Pills",
				description: "Pills work well on surfaces where a border would add noise.",
				code: `<Tabs variant="pills" value={tab} onChange={setTab}
	items={[
		{ id: "code", label: "Code", icon: <BookOpen /> },
		{ id: "history", label: "History", disabled: true },
	]} />`,
				render: () => <TabsPillsDemo />,
			},
		],
		props: [
			{ name: "items", type: "TabItem[]", description: "Id, label, optional icon, badge and disabled flag." },
			{ name: "value", type: "string", description: "Active tab id." },
			{ name: "onChange", type: "(id: string) => void", description: "Called when a tab is selected." },
			{ name: "variant", type: '"underline" | "pills"', default: '"underline"', description: "Visual style." },
		],
	},
	{
		slug: "breadcrumbs",
		name: "Breadcrumbs",
		description: "A compact path trail with links for every level except the current page.",
		category: "Navigation",
		tags: ["path", "location", "hierarchy"],
		examples: [
			{
				id: "basic",
				title: "Path trail",
				description: "The last item is rendered as plain text with `aria-current=\"page\"`.",
				code: `<Breadcrumbs items={[
	{ label: "Docs", href: "/docs" },
	{ label: "Patterns", href: "/docs/patterns" },
	{ label: "Guards" },
]} />`,
				render: () => <BreadcrumbsDemo />,
			},
		],
		props: [
			{ name: "items", type: "{ label: string; href?: string }[]", description: "Ordered trail; the last item is current." },
		],
	},
	{
		slug: "pagination",
		name: "Pagination",
		description: "Page navigation with ellipsis compression and accessible current-page state.",
		category: "Navigation",
		tags: ["pages", "table", "list"],
		examples: [
			{
				id: "basic",
				title: "Full pagination",
				description: "The middle window moves with the current page.",
				code: `<Pagination page={page} totalPages={12} onChange={setPage} />`,
				render: () => <PaginationDemo />,
			},
			{
				id: "short",
				title: "Compact",
				description: "`siblingCount` controls how many pages surround the current one.",
				code: `<Pagination page={page} totalPages={5} onChange={setPage}
	siblingCount={0} />`,
				render: () => <PaginationShortDemo />,
			},
		],
		props: [
			{ name: "page", type: "number", description: "1-based current page." },
			{ name: "totalPages", type: "number", description: "Number of pages." },
			{ name: "onChange", type: "(page: number) => void", description: "Called with the next page." },
			{ name: "siblingCount", type: "number", default: "1", description: "Pages shown on each side of the current one." },
		],
	},
	{
		slug: "dropdown-menu",
		name: "Dropdown menu",
		description: "An action menu anchored to any trigger, with icons, shortcuts and destructive items.",
		category: "Navigation",
		tags: ["menu", "actions", "context"],
		examples: [
			{
				id: "actions",
				title: "Actions",
				description: "Separators are plain `{ separator: true }` entries.",
				code: `<DropdownMenu trigger={<Button>Actions</Button>}
	items={[
		{ label: "Edit", icon: <Pencil />, shortcut: "E" },
		{ label: "Delete", icon: <Trash2 />, danger: true },
		{ label: "", separator: true },
	]} />`,
				render: () => <DropdownDemo />,
			},
		],
		props: [
			{ name: "trigger", type: "ReactNode", description: "Element that opens the menu." },
			{ name: "items", type: "MenuItem[]", description: "Label, icon, shortcut, onSelect, danger, disabled or separator." },
			{ name: "align", type: '"start" | "end"', default: '"start"', description: "Horizontal alignment to the trigger." },
		],
	},
	{
		slug: "segmented-control",
		name: "Segmented control",
		description: "A compact exclusive switch for views and ranges, with a sliding selection pill.",
		category: "Navigation",
		tags: ["toggle", "view", "range"],
		examples: [
			{
				id: "basic",
				title: "View switch",
				description: "Same role semantics as tabs, without the panel chrome.",
				code: `<SegmentedControl value={view} onChange={setView}
	options={[
		{ value: "grid", label: <><Grid2x2 /> Grid</> },
		{ value: "list", label: <><LayoutList /> List</> },
	]} />`,
				render: () => <SegmentedDemo />,
			},
			{
				id: "sizes",
				title: "Sizes and width",
				description: "`fullWidth` makes every segment share the available space.",
				code: `<SegmentedControl size="sm" value={range} onChange={setRange}
	options={[{ value: "24h", label: "24h" }, …]} />
<SegmentedControl fullWidth className="w-64" … />`,
				render: () => <SegmentedSizesDemo />,
			},
		],
		props: [
			{ name: "options", type: "{ value: string; label: ReactNode }[]", description: "Segments to render." },
			{ name: "value", type: "string", description: "Selected value." },
			{ name: "onChange", type: "(value: string) => void", description: "Called with the next value." },
			{ name: "size", type: '"sm" | "md"', default: '"md"', description: "Height of the control." },
			{ name: "fullWidth", type: "boolean", default: "false", description: "Stretch segments to fill the container." },
		],
	},
];

