import { Info, Rocket, XCircle } from "lucide-react";
import { useEffect, useState } from "react";
import { Alert } from "../../components/ui/alert";
import { Button } from "../../components/ui/button";
import { Progress } from "../../components/ui/progress";
import { Skeleton, SkeletonText } from "../../components/ui/skeleton";
import { Spinner } from "../../components/ui/spinner";
import { useToast } from "../../components/ui/toast";
import type { ComponentEntry } from "../types";

function AlertVariantsDemo() {
	return (
		<div className="w-full max-w-md space-y-3">
			<Alert variant="info" title="New release available">
				Kern 0.2 adds WebAssembly output. Run `kernw upgrade` to try it.
			</Alert>
			<Alert variant="success" title="Build finished">
				Compiled 42 files, 1,171 tests passed in 18.4s.
			</Alert>
			<Alert variant="warning" title="Deprecated attribute">
				`#[obsolete]` is replaced by `#[deprecated]` and will be removed.
			</Alert>
			<Alert variant="danger" title="Deployment failed">
				The target refused the connection after three retries.
			</Alert>
		</div>
	);
}

function AlertDismissDemo() {
	const [visible, setVisible] = useState(true);
	return (
		<div className="w-full max-w-md">
			{visible ? (
				<Alert variant="info" title="Invite sent" onDismiss={() => setVisible(false)}>
					Your teammate will receive an email in a few seconds.
				</Alert>
			) : (
				<Button variant="secondary" onClick={() => setVisible(true)}>
					Show alert again
				</Button>
			)}
		</div>
	);
}

function ProgressDemo() {
	const [value, setValue] = useState(18);

	useEffect(() => {
		const timer = window.setInterval(() => setValue((prev) => (prev >= 100 ? 18 : prev + 3)), 700);
		return () => window.clearInterval(timer);
	}, []);

	return (
		<div className="w-full max-w-sm space-y-6">
			<Progress label="Compiling" value={value} showValue />
			<Progress label="Uploading" value={value * 0.7} size="sm" showValue />
		</div>
	);
}

function ProgressIndeterminateDemo() {
	return (
		<div className="w-full max-w-sm space-y-6">
			<Progress label="Resolving packages" indeterminate />
			<Progress indeterminate size="sm" />
		</div>
	);
}

function SpinnerDemo() {
	return (
		<div className="flex flex-wrap items-center justify-center gap-6">
			<div className="flex items-center gap-4">
				<Spinner size="sm" />
				<Spinner />
				<Spinner size="lg" />
			</div>
			<div className="h-5 w-px bg-line" />
			<Button variant="secondary" loading>
				Deploying
			</Button>
			<span className="flex items-center gap-2 text-[13px] text-muted">
				<Spinner size="sm" /> Saving changes
			</span>
		</div>
	);
}

function SkeletonCardDemo() {
	return (
		<div className="w-full max-w-sm rounded-xl border border-line bg-surface p-4">
			<div className="flex items-center gap-3">
				<Skeleton className="size-10 rounded-full" />
				<div className="flex-1 space-y-2">
					<Skeleton className="h-3 w-1/2" />
					<Skeleton className="h-3 w-1/3" />
				</div>
			</div>
			<div className="mt-4 space-y-2">
				<Skeleton className="h-3 w-full" />
				<Skeleton className="h-3 w-11/12" />
				<Skeleton className="h-3 w-3/4" />
			</div>
			<div className="mt-4 flex gap-2">
				<Skeleton className="h-8 w-24 rounded-lg" />
				<Skeleton className="h-8 w-16 rounded-lg" />
			</div>
		</div>
	);
}

function SkeletonTextDemo() {
	return (
		<div className="w-full max-w-sm space-y-5">
			<SkeletonText lines={3} />
			<Skeleton className="h-24 w-full rounded-xl" />
			<SkeletonText lines={2} />
		</div>
	);
}

function ToastDemo() {
	const { push } = useToast();
	return (
		<div className="flex max-w-sm flex-wrap items-center justify-center gap-2">
			<Button
				variant="secondary"
				leading={<Rocket className="size-4" />}
				onClick={() =>
					push({
						title: "Deployed to production",
						description: "Release v0.2.0 is live on the edge.",
						variant: "success",
					})
				}
			>
				Success
			</Button>
			<Button
				variant="secondary"
				leading={<Info className="size-4" />}
				onClick={() => push({ title: "Index rebuilt", description: "1,310 symbols refreshed.", variant: "info" })}
			>
				Info
			</Button>
			<Button
				variant="secondary"
				leading={<XCircle className="size-4" />}
				onClick={() => push({ title: "Build failed", description: "3 diagnostics in binder.kern.", variant: "error" })}
			>
				Error
			</Button>
			<Button variant="ghost" onClick={() => push({ title: "Saved", description: "Everything is up to date." })}>
				Default
			</Button>
		</div>
	);
}

function ToastStackDemo() {
	const { push } = useToast();
	return (
		<div className="flex flex-col items-center gap-3">
			<Button
				variant="danger"
				onClick={() => {
					push({ title: "Upload started", description: "Bundle 1 of 3", variant: "info", duration: 4000 });
					window.setTimeout(() => push({ title: "Bundle 2 of 3", variant: "info", duration: 4000 }), 350);
					window.setTimeout(() => push({ title: "All bundles uploaded", variant: "success", duration: 4000 }), 700);
				}}
			>
				Trigger three toasts
			</Button>
			<p className="text-xs text-muted">Only the latest four toasts stay on screen.</p>
		</div>
	);
}

export const feedbackEntries: ComponentEntry[] = [
	{
		slug: "alert",
		name: "Alert",
		description: "Inline messages for success, info, warnings and failures, with an optional dismiss action.",
		category: "Feedback",
		tags: ["message", "banner", "notification"],
		examples: [
			{
				id: "variants",
				title: "Variants",
				description: "Each variant carries its own icon and tone.",
				code: `<Alert variant="info" title="New release available">
	Kern 0.2 adds WebAssembly output.
</Alert>
<Alert variant="success" title="Build finished">…</Alert>
<Alert variant="warning" title="Deprecated attribute">…</Alert>
<Alert variant="danger" title="Deployment failed">…</Alert>`,
				render: () => <AlertVariantsDemo />,
			},
			{
				id: "dismiss",
				title: "Dismissible",
				description: "`onDismiss` adds a close button; visibility is controlled by the caller.",
				code: `{visible && (
	<Alert variant="info" title="Invite sent" onDismiss={() => setVisible(false)}>
		Your teammate will receive an email soon.
	</Alert>
)}`,
				render: () => <AlertDismissDemo />,
			},
		],
		props: [
			{ name: "variant", type: '"info" | "success" | "warning" | "danger"', default: '"info"', description: "Message tone and icon." },
			{ name: "title", type: "string", description: "Bold headline." },
			{ name: "children", type: "ReactNode", description: "Supporting text below the title." },
			{ name: "onDismiss", type: "() => void", description: "Renders a close button when provided." },
		],
	},
	{
		slug: "progress",
		name: "Progress",
		description: "A determinate bar with smooth width transitions or an indeterminate sweep.",
		category: "Feedback",
		tags: ["loading", "bar", "status"],
		examples: [
			{
				id: "determinate",
				title: "Determinate",
				description: "Rounded track with a soft highlight on the fill.",
				code: `<Progress label="Compiling" value={62} showValue />
<Progress label="Uploading" value={43} size="sm" showValue />`,
				render: () => <ProgressDemo />,
			},
			{
				id: "indeterminate",
				title: "Indeterminate",
				description: "Use when the duration is unknown.",
				code: `<Progress label="Resolving packages" indeterminate />`,
				render: () => <ProgressIndeterminateDemo />,
			},
		],
		props: [
			{ name: "value", type: "number", default: "0", description: "Progress amount." },
			{ name: "max", type: "number", default: "100", description: "Upper bound of value." },
			{ name: "indeterminate", type: "boolean", default: "false", description: "Runs the sweep animation instead of a fill." },
			{ name: "label", type: "string", description: "Row label above the track." },
			{ name: "showValue", type: "boolean", default: "false", description: "Shows the rounded percentage." },
		],
	},
	{
		slug: "spinner",
		name: "Spinner",
		description: "A small, always-visible loading indicator in three sizes.",
		category: "Feedback",
		tags: ["loading", "indicator"],
		examples: [
			{
				id: "sizes",
				title: "Sizes and contexts",
				description: "Buttons already render their own spinner via `loading`.",
				code: `<Spinner size="sm" />
<Spinner />
<Spinner size="lg" />
<Button variant="secondary" loading>Deploying</Button>`,
				render: () => <SpinnerDemo />,
			},
		],
		props: [
			{ name: "size", type: '"sm" | "md" | "lg"', default: '"md"', description: "Icon dimensions." },
			{ name: "className", type: "string", description: "Extra classes, e.g. to change the colour." },
		],
	},
	{
		slug: "skeleton",
		name: "Skeleton",
		description: "Shimmering placeholders that keep layout stable while content loads.",
		category: "Feedback",
		tags: ["loading", "placeholder", "shimmer"],
		examples: [
			{
				id: "card",
				title: "Card placeholder",
				description: "Mirror the final layout so the content does not jump when it arrives.",
				code: `<div className="flex items-center gap-3">
	<Skeleton className="size-10 rounded-full" />
	<div className="flex-1 space-y-2">
		<Skeleton className="h-3 w-1/2" />
		<Skeleton className="h-3 w-1/3" />
	</div>
</div>`,
				render: () => <SkeletonCardDemo />,
			},
			{
				id: "text",
				title: "Text lines",
				description: "`SkeletonText` renders a paragraph with a short final line.",
				code: `<SkeletonText lines={3} />
<Skeleton className="h-24 w-full rounded-xl" />`,
				render: () => <SkeletonTextDemo />,
			},
		],
		props: [
			{ name: "lines", type: "number", default: "3", description: "SkeletonText only: number of lines." },
			{ name: "className", type: "string", description: "Width, height and radius are set with utilities." },
		],
	},
	{
		slug: "toast",
		name: "Toast",
		description: "Stacked, auto-dismissing notifications driven by a hook and an app-level provider.",
		category: "Feedback",
		tags: ["notification", "snackbar", "overlay"],
		examples: [
			{
				id: "variants",
				title: "Variants",
				description: "Wrap the app in `ToastProvider` once, then call `push` from any component.",
				code: `const { push } = useToast()

push({
	title: "Deployed to production",
	description: "Release v0.2.0 is live.",
	variant: "success",
})`,
				render: () => <ToastDemo />,
			},
			{
				id: "stack",
				title: "Stacking",
				description: "Toasts stack from the bottom-right, keep at most four items and expose a progress bar.",
				code: `push({ title: "Upload started", variant: "info", duration: 4000 })
push({ title: "All bundles uploaded", variant: "success" })`,
				render: () => <ToastStackDemo />,
			},
		],
		props: [
			{ name: "title", type: "string", description: "Bold first line." },
			{ name: "description", type: "string", description: "Optional supporting line." },
			{ name: "variant", type: '"default" | "success" | "error" | "info"', default: '"default"', description: "Icon and progress colour." },
			{ name: "duration", type: "number", default: "4200", description: "Auto-dismiss delay in milliseconds." },
		],
	},
];
