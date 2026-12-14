import { Bell, Bold, Copy, Italic, Link2, Settings2, Share2, Trash2, Underline } from "lucide-react";
import { useState } from "react";
import { Button } from "../../components/ui/button";
import { Dialog } from "../../components/ui/dialog";
import { Input } from "../../components/ui/input";
import { Popover } from "../../components/ui/popover";
import { Switch } from "../../components/ui/switch";
import { Tooltip } from "../../components/ui/tooltip";
import type { ComponentEntry } from "../types";

function DialogBasicDemo() {
	const [open, setOpen] = useState(false);
	return (
		<>
			<Button onClick={() => setOpen(true)}>Delete project</Button>
			<Dialog
				open={open}
				onClose={() => setOpen(false)}
				title="Delete “compiler” project?"
				description="This removes the project, its releases and its cache. This action cannot be undone."
				footer={
					<>
						<Button variant="ghost" onClick={() => setOpen(false)}>
							Cancel
						</Button>
						<Button variant="danger" leading={<Trash2 className="size-4" />} onClick={() => setOpen(false)}>
							Delete
						</Button>
					</>
				}
			/>
		</>
	);
}

function DialogFormDemo() {
	const [open, setOpen] = useState(false);
	return (
		<>
			<Button variant="secondary" leading={<Share2 className="size-4" />} onClick={() => setOpen(true)}>
				Invite teammate
			</Button>
			<Dialog
				open={open}
				onClose={() => setOpen(false)}
				title="Invite to workspace"
				description="They will get access to every project in this workspace."
				footer={
					<>
						<Button variant="ghost" onClick={() => setOpen(false)}>
							Cancel
						</Button>
						<Button onClick={() => setOpen(false)}>Send invite</Button>
					</>
				}
			>
				<div className="space-y-4">
					<Input label="Email" type="email" placeholder="teammate@example.com" autoFocus />
					<Switch checked onCheckedChange={() => undefined} label="Can manage releases" description="Allow publishing and rollbacks." />
				</div>
			</Dialog>
		</>
	);
}

function DialogLargeDemo() {
	const [open, setOpen] = useState(false);
	return (
		<>
			<Button variant="outline" onClick={() => setOpen(true)}>
				Open large dialog
			</Button>
			<Dialog
				size="lg"
				open={open}
				onClose={() => setOpen(false)}
				title="Release v0.2.0"
				description="A quick look at what is included in this build."
			>
				<div className="grid gap-4 sm:grid-cols-3">
					{[
						["42", "modules"],
						["1,171", "tests"],
						["8.4s", "build time"],
					].map(([value, label]) => (
						<div key={label} className="rounded-xl border border-line bg-surface-2/60 p-3 text-center">
							<p className="font-mono text-lg text-ink">{value}</p>
							<p className="text-[10px] uppercase tracking-wider text-muted">{label}</p>
						</div>
					))}
				</div>
				<ul className="mt-4 space-y-2 text-[13px] text-ink-soft">
					<li>· WebAssembly output via `kernc wasm`.</li>
					<li>· Rectangular QR codes and typed parser combinators.</li>
					<li>· Faster native binding resolution.</li>
				</ul>
			</Dialog>
		</>
	);
}

function PopoverDemo() {
	const [notifications, setNotifications] = useState(true);
	return (
		<div className="flex flex-wrap items-center justify-center gap-4">
			<Popover
				trigger={
					<Button variant="secondary" leading={<Bell className="size-4" />}>
						Notifications
					</Button>
				}
			>
				<div className="flex items-start justify-between gap-3">
					<div>
						<p className="text-[13px] font-medium text-ink">Notifications</p>
						<p className="mt-0.5 text-xs text-muted">Release and test updates.</p>
					</div>
					<Switch size="sm" checked={notifications} onCheckedChange={setNotifications} />
				</div>
			</Popover>
			<Popover
				align="end"
				trigger={
					<Button variant="outline" leading={<Settings2 className="size-4" />}>
						Settings
					</Button>
				}
			>
				<div className="space-y-3">
					<Input inputSize="sm" label="Display name" defaultValue="Saihon" />
					<Input inputSize="sm" label="Handle" defaultValue="saihon" />
					<Button size="sm" className="w-full">
						Save changes
					</Button>
				</div>
			</Popover>
		</div>
	);
}

function TooltipSidesDemo() {
	return (
		<div className="flex flex-wrap items-center justify-center gap-6">
			<Tooltip content="Above" side="top">
				<Button variant="secondary">Top</Button>
			</Tooltip>
			<Tooltip content="Below" side="bottom">
				<Button variant="secondary">Bottom</Button>
			</Tooltip>
			<Tooltip content="On the left" side="left">
				<Button variant="secondary">Left</Button>
			</Tooltip>
			<Tooltip content="On the right" side="right">
				<Button variant="secondary">Right</Button>
			</Tooltip>
		</div>
	);
}

function TooltipToolbarDemo() {
	return (
		<div className="flex items-center gap-1 rounded-lg border border-line bg-surface p-1">
			{[
				{ label: "Bold", icon: <Bold className="size-4" /> },
				{ label: "Italic", icon: <Italic className="size-4" /> },
				{ label: "Underline", icon: <Underline className="size-4" /> },
				{ label: "Copy link", icon: <Link2 className="size-4" /> },
				{ label: "Copy", icon: <Copy className="size-4" /> },
			].map((item) => (
				<Tooltip key={item.label} content={item.label}>
					<Button size="icon" variant="ghost" aria-label={item.label}>
						{item.icon}
					</Button>
				</Tooltip>
			))}
		</div>
	);
}

export const overlayEntries: ComponentEntry[] = [
	{
		slug: "dialog",
		name: "Dialog",
		description: "A modal spring-animated surface with backdrop blur, Escape handling and scroll lock.",
		category: "Overlays",
		tags: ["modal", "overlay", "confirm"],
		status: "new",
		examples: [
			{
				id: "basic",
				title: "Confirmation",
				description: "Focus moves into the panel; Escape and the backdrop close it.",
				code: `<Button onClick={() => setOpen(true)}>Delete project</Button>
<Dialog open={open} onClose={close}
	title="Delete “compiler” project?"
	description="This cannot be undone."
	footer={<Button variant="danger">Delete</Button>} />`,
				render: () => <DialogBasicDemo />,
			},
			{
				id: "form",
				title: "With a form",
				description: "Content and footer slots keep the layout predictable.",
				code: `<Dialog open={open} onClose={close} title="Invite to workspace"
	footer={<Button onClick={send}>Send invite</Button>}>
	<Input label="Email" type="email" autoFocus />
	<Switch label="Can manage releases" />
</Dialog>`,
				render: () => <DialogFormDemo />,
			},
			{
				id: "sizes",
				title: "Sizes",
				description: "`sm`, `md` and `lg` map to 384, 448 and 576 pixels.",
				code: `<Dialog size="lg" open={open} onClose={close} title="Release v0.2.0">
	…
</Dialog>`,
				render: () => <DialogLargeDemo />,
			},
		],
		props: [
			{ name: "open", type: "boolean", description: "Controls visibility with a spring transition." },
			{ name: "onClose", type: "() => void", description: "Called by Escape, the backdrop and the close button." },
			{ name: "title", type: "string", description: "Heading, wired to aria-labelledby." },
			{ name: "description", type: "string", description: "Optional supporting line." },
			{ name: "footer", type: "ReactNode", description: "Right-aligned action row." },
			{ name: "size", type: '"sm" | "md" | "lg"', default: '"md"', description: "Maximum panel width." },
		],
	},
	{
		slug: "popover",
		name: "Popover",
		description: "A non-modal floating panel that closes on outside pointer-down or Escape.",
		category: "Overlays",
		tags: ["floating", "panel", "dropdown"],
		examples: [
			{
				id: "basic",
				title: "Anchored panels",
				description: "Any trigger works; panels can start or end at the trigger edge.",
				code: `<Popover trigger={<Button>Notifications</Button>}>
	<Switch label="Notifications" />
</Popover>
<Popover align="end" trigger={<Button>Settings</Button>}>…</Popover>`,
				render: () => <PopoverDemo />,
			},
		],
		props: [
			{ name: "trigger", type: "ReactNode", description: "Element that toggles the panel." },
			{ name: "children", type: "ReactNode", description: "Panel content." },
			{ name: "align", type: '"start" | "center" | "end"', default: '"start"', description: "Horizontal alignment to the trigger." },
		],
	},
	{
		slug: "tooltip",
		name: "Tooltip",
		description: "Delayed hover/focus labels on four sides for icons and truncated text.",
		category: "Overlays",
		tags: ["hint", "hover", "label"],
		examples: [
			{
				id: "sides",
				title: "Sides",
				description: "Shown after a short delay and hidden on blur, so keyboard users get it too.",
				code: `<Tooltip content="Above" side="top">
	<Button>Top</Button>
</Tooltip>
<Tooltip content="On the right" side="right">…</Tooltip>`,
				render: () => <TooltipSidesDemo />,
			},
			{
				id: "toolbar",
				title: "Icon toolbar",
				description: "Tooltips keep icon-only controls understandable.",
				code: `{tools.map((tool) => (
	<Tooltip key={tool.label} content={tool.label}>
		<Button size="icon" variant="ghost" aria-label={tool.label}>
			{tool.icon}
		</Button>
	</Tooltip>
))}`,
				render: () => <TooltipToolbarDemo />,
			},
		],
		props: [
			{ name: "content", type: "ReactNode", description: "Tooltip body." },
			{ name: "side", type: '"top" | "bottom" | "left" | "right"', default: '"top"', description: "Placement around the trigger." },
			{ name: "delay", type: "number", default: "120", description: "Hover delay in milliseconds." },
		],
	},
];
