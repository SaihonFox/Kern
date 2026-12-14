import { ArrowRight, Heart, MoreHorizontal, Plus, Rocket, Search, Settings, Trash2 } from "lucide-react";
import { useState } from "react";
import { Avatar } from "../../components/ui/avatar";
import { Badge } from "../../components/ui/badge";
import { Button } from "../../components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardIcon, CardTitle } from "../../components/ui/card";
import { Kbd, KbdGroup } from "../../components/ui/kbd";
import type { ComponentEntry } from "../types";

function VariantsDemo() {
	return (
		<div className="flex flex-wrap items-center justify-center gap-2">
			<Button>Get started</Button>
			<Button variant="secondary">Secondary</Button>
			<Button variant="outline">Outline</Button>
			<Button variant="ghost">Ghost</Button>
			<Button variant="danger">Delete</Button>
			<Button variant="link">Learn more</Button>
		</div>
	);
}

function SizesDemo() {
	return (
		<div className="flex flex-wrap items-center justify-center gap-3">
			<Button size="sm" variant="secondary" leading={<Plus className="size-3.5" />}>
				Small
			</Button>
			<Button variant="secondary" leading={<Plus className="size-4" />}>
				Medium
			</Button>
			<Button size="lg" leading={<Rocket className="size-4" />} trailing={<ArrowRight className="size-4" />}>
				Large
			</Button>
		</div>
	);
}

function LoadingDemo() {
	const [loading, setLoading] = useState(false);

	return (
		<div className="flex flex-wrap items-center justify-center gap-3">
			<Button
				loading={loading}
				onClick={() => {
					setLoading(true);
					window.setTimeout(() => setLoading(false), 1600);
				}}
			>
				{loading ? "Deploying…" : "Deploy project"}
			</Button>
			<Button variant="outline" loading>
				Saving
			</Button>
			<Button variant="secondary" disabled>
				Disabled
			</Button>
		</div>
	);
}

function IconButtonsDemo() {
	return (
		<div className="flex items-center justify-center gap-2">
			<Button size="icon" variant="outline" aria-label="Search" title="Search">
				<Search className="size-4" />
			</Button>
			<Button size="icon" variant="secondary" aria-label="Settings" title="Settings">
				<Settings className="size-4" />
			</Button>
			<Button size="icon" variant="ghost" aria-label="More" title="More">
				<MoreHorizontal className="size-4" />
			</Button>
			<Button size="icon" variant="danger" aria-label="Delete" title="Delete">
				<Trash2 className="size-4" />
			</Button>
		</div>
	);
}

function BadgeVariantsDemo() {
	return (
		<div className="flex flex-wrap items-center justify-center gap-2">
			<Badge>Default</Badge>
			<Badge variant="brand" dot>
				Stable
			</Badge>
			<Badge variant="info">New</Badge>
			<Badge variant="violet">Beta</Badge>
			<Badge variant="success">Passing</Badge>
			<Badge variant="warning">Deprecated</Badge>
			<Badge variant="danger">Failing</Badge>
			<Badge variant="outline">v0.1.0</Badge>
		</div>
	);
}

function BadgeCountsDemo() {
	return (
		<div className="flex flex-wrap items-center justify-center gap-4 text-sm text-ink-soft">
			<span className="inline-flex items-center gap-2">
				Inbox <Badge variant="brand">12</Badge>
			</span>
			<span className="inline-flex items-center gap-2">
				Mentions <Badge variant="neutral">3</Badge>
			</span>
			<span className="inline-flex items-center gap-2">
				Errors <Badge variant="danger">99+</Badge>
			</span>
		</div>
	);
}

function BadgeStatusDemo() {
	return (
		<div className="flex flex-wrap items-center justify-center gap-2">
			<Badge variant="brand" dot>
				Online
			</Badge>
			<Badge variant="warning" dot>
				Away
			</Badge>
			<Badge variant="danger" dot>
				Offline
			</Badge>
			<Badge variant="neutral" dot>
				Unknown
			</Badge>
		</div>
	);
}

function CardBasicDemo() {
	return (
		<Card className="w-full max-w-sm">
			<CardHeader>
				<div>
					<CardTitle>Weekly digest</CardTitle>
					<CardDescription>A summary of everything that happened in your workspace.</CardDescription>
				</div>
				<Badge variant="brand">New</Badge>
			</CardHeader>
			<CardContent className="text-[13px] leading-relaxed text-muted">
				14 commits, 3 releases and 2 new contributors. Your team is moving fast.
			</CardContent>
			<CardFooter>
				<Button size="sm" variant="secondary">
					Open report
				</Button>
				<Button size="sm" variant="ghost">
					Dismiss
				</Button>
			</CardFooter>
		</Card>
	);
}

function CardInteractiveDemo() {
	return (
		<Card interactive className="w-full max-w-sm">
			<CardHeader>
				<CardIcon>
					<Rocket className="size-4" />
				</CardIcon>
				<Badge variant="outline">Guide</Badge>
			</CardHeader>
			<CardContent>
				<CardTitle>Ship your first project</CardTitle>
				<CardDescription>From `kernc new` to a running release in under five minutes.</CardDescription>
			</CardContent>
			<div className="mt-4 flex items-center gap-1 text-[13px] font-medium text-brand">
				Read the guide <ArrowRight className="size-3.5" />
			</div>
		</Card>
	);
}

function CardProfileDemo() {
	return (
		<Card className="w-full max-w-sm" glow>
			<div className="flex items-center gap-3">
				<Avatar fallback="SK" status="online" size="lg" />
				<div className="min-w-0">
					<p className="text-sm font-semibold text-ink">Saihon K.</p>
					<p className="text-xs text-muted">Language author · 42 contributions</p>
				</div>
				<Button size="sm" variant="outline" className="ml-auto" leading={<Heart className="size-3.5" />}>
					Follow
				</Button>
			</div>
			<div className="mt-4 grid grid-cols-3 gap-2 rounded-xl border border-line bg-surface-2/60 p-3 text-center">
				<div>
					<p className="font-mono text-sm text-ink">1.6k</p>
					<p className="text-[10px] uppercase tracking-wider text-muted">Tests</p>
				</div>
				<div className="border-x border-line">
					<p className="font-mono text-sm text-ink">46</p>
					<p className="text-[10px] uppercase tracking-wider text-muted">Examples</p>
				</div>
				<div>
					<p className="font-mono text-sm text-ink">4</p>
					<p className="text-[10px] uppercase tracking-wider text-muted">Targets</p>
				</div>
			</div>
		</Card>
	);
}

function AvatarSizesDemo() {
	return (
		<div className="flex flex-wrap items-end justify-center gap-4">
			<Avatar fallback="XS" size="xs" />
			<Avatar fallback="SM" size="sm" />
			<Avatar fallback="MD" size="md" />
			<Avatar fallback="LG" size="lg" />
			<Avatar fallback="XL" size="xl" />
		</div>
	);
}

function AvatarStatusDemo() {
	return (
		<div className="flex flex-wrap items-center justify-center gap-5">
			<Avatar fallback="ON" status="online" />
			<Avatar fallback="AW" status="away" />
			<Avatar fallback="BU" status="busy" />
			<Avatar fallback="OF" status="offline" />
			<Avatar fallback="IMG" src="https://i.pravatar.cc/80?img=12" alt="Portrait" ring />
		</div>
	);
}

function AvatarGroupDemo() {
	return (
		<div className="flex flex-col items-center gap-4">
			<div className="flex -space-x-3">
				<Avatar fallback="AK" className="ring-2 ring-canvas" />
				<Avatar fallback="MR" className="ring-2 ring-canvas" />
				<Avatar fallback="JD" className="ring-2 ring-canvas" />
				<span className="inline-flex size-10 items-center justify-center rounded-full border border-line bg-surface-2 text-xs font-medium text-muted ring-2 ring-canvas">
					+7
				</span>
			</div>
			<p className="text-xs text-muted">Everyone from the compiler team</p>
		</div>
	);
}

function KbdDemo() {
	return (
		<div className="flex flex-col items-center gap-3">
			<div className="flex items-center gap-2 text-[13px] text-muted">
				Command palette <KbdGroup keys={["Ctrl", "K"]} />
			</div>
			<div className="flex items-center gap-2 text-[13px] text-muted">
				Search <KbdGroup keys={["⌘", "Shift", "F"]} />
			</div>
			<div className="flex items-center gap-2 text-[13px] text-muted">
				Run tests <KbdGroup keys={["F5"]} />
			</div>
		</div>
	);
}

function KbdInlineDemo() {
	return (
		<div className="w-full max-w-sm rounded-xl border border-line bg-surface p-3">
			<div className="flex items-center justify-between text-[13px] text-ink-soft">
				<span className="flex items-center gap-2">
					<Search className="size-4 text-muted" /> Search components
				</span>
				<Kbd>⌘K</Kbd>
			</div>
		</div>
	);
}

export const foundationEntries: ComponentEntry[] = [
	{
		slug: "button",
		name: "Button",
		description: "Primary actions with six variants, four sizes, icon slots and a built-in loading state.",
		category: "Foundation",
		tags: ["action", "cta", "loading"],
		status: "stable",
		examples: [
			{
				id: "variants",
				title: "Variants",
				description: "One primary action per view; everything else is secondary, outline, ghost or link.",
				code: `<Button>Get started</Button>
<Button variant="secondary">Secondary</Button>
<Button variant="outline">Outline</Button>
<Button variant="ghost">Ghost</Button>
<Button variant="danger">Delete</Button>
<Button variant="link">Learn more</Button>`,
				render: () => <VariantsDemo />,
			},
			{
				id: "sizes",
				title: "Sizes and icons",
				description: "`leading` and `trailing` accept any node; icons scale with the size.",
				code: `<Button size="sm" leading={<Plus />}>Small</Button>
<Button leading={<Plus />}>Medium</Button>
<Button size="lg" leading={<Rocket />} trailing={<ArrowRight />}>
	Large
</Button>`,
				render: () => <SizesDemo />,
			},
			{
				id: "loading",
				title: "Loading and disabled",
				description: "`loading` swaps the leading slot for a spinner and sets `aria-busy`.",
				code: `<Button loading={loading} onClick={deploy}>Deploy project</Button>
<Button variant="outline" loading>Saving</Button>`,
				render: () => <LoadingDemo />,
			},
			{
				id: "icon",
				title: "Icon buttons",
				description: "Use `size=\"icon\"` for square buttons. Always pass an accessible label.",
				code: `<Button size="icon" variant="outline" aria-label="Search">
	<Search />
</Button>`,
				render: () => <IconButtonsDemo />,
			},
		],
		props: [
			{ name: "variant", type: '"primary" | "secondary" | "outline" | "ghost" | "danger" | "link"', default: '"primary"', description: "Visual style of the button." },
			{ name: "size", type: '"sm" | "md" | "lg" | "icon"', default: '"md"', description: "Height and horizontal padding." },
			{ name: "loading", type: "boolean", default: "false", description: "Shows a spinner, disables the button and sets aria-busy." },
			{ name: "leading", type: "ReactNode", description: "Content rendered before the label." },
			{ name: "trailing", type: "ReactNode", description: "Content rendered after the label." },
		],
	},
	{
		slug: "badge",
		name: "Badge",
		description: "Compact status labels and counters with eight tones and an optional pulsing dot.",
		category: "Foundation",
		tags: ["status", "label", "count"],
		examples: [
			{
				id: "variants",
				title: "Variants",
				description: "Tones follow the semantic tokens, so they adapt to the active theme.",
				code: `<Badge>Default</Badge>
<Badge variant="brand" dot>Stable</Badge>
<Badge variant="info">New</Badge>
<Badge variant="violet">Beta</Badge>
<Badge variant="warning">Deprecated</Badge>
<Badge variant="danger">Failing</Badge>`,
				render: () => <BadgeVariantsDemo />,
			},
			{
				id: "counts",
				title: "Counters",
				description: "Pair a badge with a label to show unread counts.",
				code: `<span>Inbox <Badge variant="brand">12</Badge></span>
<span>Mentions <Badge>3</Badge></span>`,
				render: () => <BadgeCountsDemo />,
			},
			{
				id: "status",
				title: "Status",
				description: "The dot inherits the badge colour; brand dots pulse.",
				code: `<Badge variant="brand" dot>Online</Badge>
<Badge variant="warning" dot>Away</Badge>
<Badge variant="danger" dot>Offline</Badge>`,
				render: () => <BadgeStatusDemo />,
			},
		],
		props: [
			{ name: "variant", type: '"neutral" | "brand" | "outline" | "success" | "warning" | "danger" | "info" | "violet"', default: '"neutral"', description: "Colour tone." },
			{ name: "dot", type: "boolean", default: "false", description: "Shows a leading status dot." },
			{ name: "size", type: '"sm" | "md"', default: '"md"', description: "Text size and padding." },
		],
	},
	{
		slug: "card",
		name: "Card",
		description: "A surface for grouping content, with composable header, content and footer parts.",
		category: "Foundation",
		tags: ["surface", "container", "shadow"],
		examples: [
			{
				id: "basic",
				title: "Composition",
				description: "Header, content and footer are optional building blocks.",
				code: `<Card>
	<CardHeader>
		<CardTitle>Weekly digest</CardTitle>
		<CardDescription>Summary of your workspace.</CardDescription>
	</CardHeader>
	<CardContent>14 commits, 3 releases…</CardContent>
	<CardFooter>
		<Button size="sm" variant="secondary">Open report</Button>
	</CardFooter>
</Card>`,
				render: () => <CardBasicDemo />,
			},
			{
				id: "interactive",
				title: "Interactive",
				description: "`interactive` adds a lift and a stronger border on hover.",
				code: `<Card interactive>
	<CardIcon><Rocket /></CardIcon>
	<CardTitle>Ship your first project</CardTitle>
	<CardDescription>From zero to release in five minutes.</CardDescription>
</Card>`,
				render: () => <CardInteractiveDemo />,
			},
			{
				id: "profile",
				title: "Rich content",
				description: "Cards work well with avatars, stats and inline actions.",
				code: `<Card glow>
	<Avatar fallback="SK" status="online" />
	<p>Saihon K.</p>
	<Button size="sm" variant="outline">Follow</Button>
</Card>`,
				render: () => <CardProfileDemo />,
			},
		],
		props: [
			{ name: "interactive", type: "boolean", default: "false", description: "Hover lift and border highlight." },
			{ name: "glow", type: "boolean", default: "false", description: "Adds a soft brand-coloured outer glow." },
			{ name: "padding", type: '"none" | "sm" | "md" | "lg"', default: '"md"', description: "Inner padding of the root card." },
		],
	},
	{
		slug: "avatar",
		name: "Avatar",
		description: "Profile images with initials fallback, size scale and presence indicators.",
		category: "Foundation",
		tags: ["user", "profile", "image"],
		examples: [
			{
				id: "sizes",
				title: "Sizes",
				description: "Five sizes from 24px to 64px.",
				code: `<Avatar fallback="XS" size="xs" />
<Avatar fallback="SM" size="sm" />
<Avatar fallback="MD" size="md" />
<Avatar fallback="LG" size="lg" />
<Avatar fallback="XL" size="xl" />`,
				render: () => <AvatarSizesDemo />,
			},
			{
				id: "status",
				title: "Image and status",
				description: "If the image fails to load, the initials fallback is shown instead.",
				code: `<Avatar fallback="ON" status="online" />
<Avatar fallback="SK" src="/avatar.png" alt="Portrait" ring />`,
				render: () => <AvatarStatusDemo />,
			},
			{
				id: "group",
				title: "Stack",
				description: "Overlap avatars with negative margin and a ring matching the canvas.",
				code: `<div className="flex -space-x-3">
	<Avatar fallback="AK" className="ring-2 ring-canvas" />
	<Avatar fallback="MR" className="ring-2 ring-canvas" />
	<span className="…">+7</span>
</div>`,
				render: () => <AvatarGroupDemo />,
			},
		],
		props: [
			{ name: "fallback", type: "string", description: "Initials shown when there is no image (max two characters)." },
			{ name: "src", type: "string", description: "Image URL. Falls back to initials on error." },
			{ name: "size", type: '"xs" | "sm" | "md" | "lg" | "xl"', default: '"md"', description: "Diameter and text size." },
			{ name: "status", type: '"online" | "busy" | "away" | "offline"', description: "Presence dot in the bottom-right corner." },
			{ name: "ring", type: "boolean", default: "false", description: "Adds a brand ring around the avatar." },
		],
	},
	{
		slug: "kbd",
		name: "Keyboard key",
		description: "Tiny keycaps for shortcuts, inline hints and command palettes.",
		category: "Foundation",
		tags: ["shortcut", "keyboard", "hint"],
		examples: [
			{
				id: "groups",
				title: "Shortcut groups",
				description: "Compose several keys with `KbdGroup`.",
				code: `<KbdGroup keys={["Ctrl", "K"]} />
<KbdGroup keys={["⌘", "Shift", "F"]} />
<KbdGroup keys={["F5"]} />`,
				render: () => <KbdDemo />,
			},
			{
				id: "inline",
				title: "Inline hint",
				description: "The classic search field with a shortcut hint.",
				code: `<div className="flex items-center justify-between">
	<span>Search components</span>
	<Kbd>⌘K</Kbd>
</div>`,
				render: () => <KbdInlineDemo />,
			},
		],
		props: [
			{ name: "children", type: "ReactNode", description: "Key label, e.g. `K` or `⌘`." },
			{ name: "keys", type: "string[]", description: "KbdGroup only: renders one keycap per entry." },
		],
	},
];
