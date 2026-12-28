import { ArrowRight } from "lucide-react";
import { Link } from "react-router-dom";
import type { ReactNode } from "react";

export const helloCode = `fun main {
	str name = "world"
	println(f"hello, \${name}!")  // hello, world!
}`;

export const projectCode = `use kern.build[workspace, target]

fun build(workspace w) {
	w.name = "hello"
	w.target("hello", fun(target t) {
		t.kind = "app"
		t.src = ["src"]
		t.entry = "main"
	})
}`;

export function CardLink({ to, title, description, icon }: { to: string; title: string; description: string; icon: ReactNode }) {
	return (
		<Link
			to={to}
			className="group flex items-start gap-3 rounded-xl border border-line bg-surface p-4 transition-all hover:-translate-y-0.5 hover:border-line-strong"
		>
			<span className="inline-flex size-9 shrink-0 items-center justify-center rounded-lg border border-line bg-surface-2 text-brand">
				{icon}
			</span>
			<span className="min-w-0">
				<span className="flex items-center gap-1.5 text-[13px] font-semibold text-ink">
					{title}
					<ArrowRight className="size-3.5 -translate-x-1 opacity-0 transition-all group-hover:translate-x-0 group-hover:opacity-100" />
				</span>
				<span className="mt-0.5 block text-xs leading-relaxed text-muted">{description}</span>
			</span>
		</Link>
	);
}
