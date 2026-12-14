import { ArrowLeft, ArrowRight, Check, Copy, ExternalLink } from "lucide-react";
import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { ExamplePreview } from "../components/gallery/example-preview";
import { PropsTable } from "../components/gallery/props-table";
import { Reveal } from "../components/motion/reveal";
import { Badge } from "../components/ui/badge";
import { Breadcrumbs } from "../components/ui/breadcrumbs";
import { Button } from "../components/ui/button";
import { ButtonLink } from "../components/ui/button-link";
import { useToast } from "../components/ui/toast";
import { entryNeighbours, getEntry, registry } from "../gallery/registry";
import { NotFoundPage } from "./not-found";

export function ComponentPage() {
	const { slug } = useParams();
	const entry = getEntry(slug);
	const { push } = useToast();
	const [copied, setCopied] = useState(false);

	if (!entry) return <NotFoundPage />;

	const { previous, next } = entryNeighbours(entry.slug);
	const related = registry.filter((item) => item.category === entry.category && item.slug !== entry.slug).slice(0, 3);

	const copyLink = async () => {
		try {
			await navigator.clipboard.writeText(window.location.href);
			setCopied(true);
			push({ title: "Link copied", description: `${entry.name} is on your clipboard.`, variant: "success", duration: 2200 });
			window.setTimeout(() => setCopied(false), 1800);
		} catch {
			push({ title: "Copy failed", description: "Your browser blocked clipboard access.", variant: "error" });
		}
	};

	return (
		<div className="relative">
			<div className="absolute inset-x-0 top-0 h-[320px] grid-bg opacity-50" />
			<div className="container-page relative pb-24 pt-10">
				<Breadcrumbs items={[{ label: "Components", href: "/components" }, { label: entry.name }]} />

				<div className="mt-6 gap-12 xl:grid xl:grid-cols-[minmax(0,1fr)_190px]">
					<main className="min-w-0">
						<Reveal>
							<div className="flex flex-wrap items-center gap-2">
								<Badge variant="brand">{entry.category}</Badge>
								{entry.status === "new" && <Badge variant="violet">new</Badge>}
								<span className="font-mono text-[11px] text-muted">{entry.examples.length} examples</span>
							</div>
							<h1 className="mt-3 text-3xl font-semibold tracking-tight text-ink sm:text-4xl">{entry.name}</h1>
							<p className="mt-3 max-w-2xl text-[15px] leading-relaxed text-muted">{entry.description}</p>
							<div className="mt-4 flex flex-wrap items-center gap-2">
								{entry.tags.map((tag) => (
									<span key={tag} className="rounded-md border border-line bg-surface px-1.5 py-0.5 font-mono text-[10px] text-muted">
										#{tag}
									</span>
								))}
								<span className="mx-1 h-4 w-px bg-line" />
								<Button size="sm" variant="ghost" onClick={copyLink} leading={copied ? <Check className="size-3.5 text-brand" /> : <Copy className="size-3.5" />}>
									{copied ? "Copied" : "Copy link"}
								</Button>
								<ButtonLink to="/components" size="sm" variant="ghost" leading={<ArrowLeft className="size-3.5" />}>
									All components
								</ButtonLink>
							</div>
						</Reveal>

						<div className="mt-10 space-y-5">
							{entry.examples.map((example, index) => (
								<section key={example.id} id={example.id} className="scroll-mt-24">
									<div className="mb-2 flex items-baseline gap-2">
										<span className="font-mono text-[11px] text-muted">{String(index + 1).padStart(2, "0")}</span>
										<h2 className="text-sm font-semibold text-ink">{example.title}</h2>
									</div>
									<ExamplePreview example={example} />
								</section>
							))}
						</div>

						<section id="props" className="mt-14 scroll-mt-24">
							<div className="flex items-end justify-between gap-4">
								<div>
									<h2 className="text-xl font-semibold tracking-tight text-ink">Props</h2>
									<p className="mt-1 text-[13px] text-muted">All props are optional unless noted; native attributes pass through.</p>
								</div>
								<Badge variant="outline">{entry.props.length} props</Badge>
							</div>
							<div className="mt-4">
								<PropsTable props={entry.props} />
							</div>
						</section>

						{related.length > 0 && (
							<section className="mt-14">
								<h2 className="text-sm font-semibold text-ink">More {entry.category.toLowerCase()}</h2>
								<div className="mt-3 grid gap-2 sm:grid-cols-3">
									{related.map((item) => (
										<Link
											key={item.slug}
											to={`/components/${item.slug}`}
											className="group flex items-center justify-between gap-2 rounded-xl border border-line bg-surface px-3 py-2.5 transition-colors hover:border-line-strong"
										>
											<span className="text-[13px] text-ink-soft group-hover:text-ink">{item.name}</span>
											<ExternalLink className="size-3.5 text-muted" />
										</Link>
									))}
								</div>
							</section>
						)}

						<div className="mt-14 grid gap-3 border-t border-line pt-6 sm:grid-cols-2">
							{previous ? (
								<Link
									to={`/components/${previous.slug}`}
									className="group flex items-center gap-3 rounded-xl border border-line bg-surface p-4 transition-colors hover:border-line-strong"
								>
									<ArrowLeft className="size-4 text-muted transition-transform group-hover:-translate-x-0.5" />
									<span>
										<span className="block text-[10px] uppercase tracking-wider text-muted">Previous</span>
										<span className="text-[13px] font-medium text-ink">{previous.name}</span>
									</span>
								</Link>
							) : (
								<span />
							)}
							{next && (
								<Link
									to={`/components/${next.slug}`}
									className="group flex items-center justify-end gap-3 rounded-xl border border-line bg-surface p-4 text-right transition-colors hover:border-line-strong"
								>
									<span>
										<span className="block text-[10px] uppercase tracking-wider text-muted">Next</span>
										<span className="text-[13px] font-medium text-ink">{next.name}</span>
									</span>
									<ArrowRight className="size-4 text-muted transition-transform group-hover:translate-x-0.5" />
								</Link>
							)}
						</div>
					</main>

					<aside className="hidden xl:block">
						<div className="sticky top-20">
							<p className="mb-2 text-[10px] font-semibold uppercase tracking-wider text-muted">On this page</p>
							<ul className="space-y-0.5 border-l border-line">
								{entry.examples.map((example) => (
									<li key={example.id}>
										<a
											href={`#${example.id}`}
											className="-ml-px block border-l-2 border-transparent py-1 pl-3 text-[12px] text-muted transition-colors hover:border-line-strong hover:text-ink"
										>
											{example.title}
										</a>
									</li>
								))}
								<li>
									<a
										href="#props"
										className="-ml-px block border-l-2 border-transparent py-1 pl-3 text-[12px] text-muted transition-colors hover:border-line-strong hover:text-ink"
									>
										Props
									</a>
								</li>
							</ul>
							<div className="mt-6 rounded-xl border border-line bg-surface p-3">
								<p className="text-[10px] uppercase tracking-wider text-muted">Source</p>
								<p className="mt-1 break-all font-mono text-[10px] leading-relaxed text-ink-soft">
									src/components/ui/{entry.slug}.tsx
								</p>
							</div>
						</div>
					</aside>
				</div>
			</div>
		</div>
	);
}
