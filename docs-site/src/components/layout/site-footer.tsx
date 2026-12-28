import { Link } from "react-router-dom";
import { Logo } from "./logo";

const groups = [
	{
		title: "Documentation",
		links: [
			{ label: "Introduction", to: "/docs" },
			{ label: "Installation", to: "/docs/installation" },
			{ label: "Quick start", to: "/docs/quickstart" },
			{ label: "Project model", to: "/docs/project-model" },
		],
	},
	{
		title: "Components",
		links: [
			{ label: "Gallery", to: "/components" },
			{ label: "Buttons and badges", to: "/components/button" },
			{ label: "Forms", to: "/components/input" },
			{ label: "Overlays", to: "/components/dialog" },
		],
	},
	{
		title: "Reference",
		links: [
			{ label: "Language spec", to: "/docs/spec" },
			{ label: "Standard library", to: "/docs/stdlib" },
			{ label: "API index", to: "/docs/api" },
			{ label: "Examples", to: "/docs/examples" },
			{ label: "CLI", to: "/docs/cli" },
			{ label: "Changelog", to: "/docs/changelog" },
		],
	},
];

export function SiteFooter() {
	return (
		<footer className="relative mt-24 border-t border-line">
			<div className="container-page py-12">
				<div className="grid gap-10 md:grid-cols-[1.4fr_repeat(3,1fr)]">
					<div>
						<Logo />
						<p className="mt-3 max-w-xs text-[13px] leading-relaxed text-muted">
							A statically typed, expression-oriented language with a compact bytecode and a small VM.
						</p>
						<p className="mt-4 inline-flex items-center gap-2 rounded-full border border-line bg-surface px-2.5 py-1 text-[11px] text-muted">
							<span className="size-1.5 animate-pulse rounded-full bg-brand" />
							v0.1.0 · docs preview
						</p>
					</div>
					{groups.map((group) => (
						<div key={group.title}>
							<p className="text-[11px] font-semibold uppercase tracking-wider text-muted">{group.title}</p>
							<ul className="mt-3 space-y-2">
								{group.links.map((link) => (
									<li key={`${group.title}-${link.label}`}>
										<Link to={link.to} className="text-[13px] text-ink-soft transition-colors hover:text-brand">
											{link.label}
										</Link>
									</li>
								))}
							</ul>
						</div>
					))}
				</div>
				<div className="mt-10 flex flex-col items-start justify-between gap-3 border-t border-line pt-5 text-[11px] text-muted sm:flex-row sm:items-center">
					<p>MIT licensed. Built from the Kern specification.</p>
					<p className="flex items-center gap-1.5">
						<span>Vite · React · Tailwind CSS 4</span>
						<span className="opacity-40">·</span>
						<span className="font-mono">snake_case approved</span>
					</p>
				</div>
			</div>
		</footer>
	);
}
