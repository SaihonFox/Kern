import { ArrowLeft, Compass } from "lucide-react";
import { Aurora } from "../components/motion/aurora";
import { ButtonLink } from "../components/ui/button-link";

export function NotFoundPage() {
	return (
		<div className="relative flex min-h-[70vh] items-center overflow-hidden">
			<Aurora intensity="sm" />
			<div className="absolute inset-0 grid-bg opacity-60" />
			<div className="container-page relative py-20 text-center">
				<p className="font-mono text-[11px] uppercase tracking-[0.3em] text-brand">Error 404</p>
				<h1 className="mt-4 text-6xl font-semibold tracking-tight text-ink sm:text-7xl">
					<span className="text-gradient">lost</span> in the bytecode
				</h1>
				<p className="mx-auto mt-4 max-w-md text-[14px] leading-relaxed text-muted">
					This page is not in the symbol table. It may have moved, or the link may have a typo.
				</p>
				<div className="mt-7 flex flex-wrap items-center justify-center gap-3">
					<ButtonLink to="/" leading={<ArrowLeft className="size-4" />}>
						Back home
					</ButtonLink>
					<ButtonLink to="/components" variant="outline" leading={<Compass className="size-4" />}>
						Browse components
					</ButtonLink>
				</div>
			</div>
		</div>
	);
}
