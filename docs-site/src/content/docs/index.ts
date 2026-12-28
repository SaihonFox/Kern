import { lazy } from "react";
import manifest from "../../generated/manifest.json";
import { docMeta, docsNav } from "./meta";
import type { DocPage } from "./types";

export type { DocPage, DocMeta, DocToc } from "./types";
export { docsNav };

const bodies: Record<string, DocPage["Body"]> = {
	"": lazy(() => import("./getting-started/introduction").then((module) => ({ default: module.Body }))),
	"installation": lazy(() => import("./getting-started/installation").then((module) => ({ default: module.Body }))),
	"quickstart": lazy(() => import("./getting-started/quickstart").then((module) => ({ default: module.Body }))),
	"project-model": lazy(() => import("./project/project-model").then((module) => ({ default: module.Body }))),
	"types": lazy(() => import("./language/types").then((module) => ({ default: module.Body }))),
	"units": lazy(() => import("./language/units").then((module) => ({ default: module.Body }))),
	"patterns": lazy(() => import("./language/patterns").then((module) => ({ default: module.Body }))),
	"async": lazy(() => import("./language/async").then((module) => ({ default: module.Body }))),
	"components": lazy(() => import("./ui/components").then((module) => ({ default: module.Body }))),
	"stdlib": lazy(() => import("./reference/stdlib").then((module) => ({ default: module.Body }))),
	"cli": lazy(() => import("./reference/cli").then((module) => ({ default: module.Body }))),
	"debugger": lazy(() => import("./reference/debugger").then((module) => ({ default: module.Body }))),
	"lsp": lazy(() => import("./reference/lsp").then((module) => ({ default: module.Body }))),
	changelog: lazy(() => import("../changelog").then((module) => ({ default: module.Body }))),
};

for (const group of ["Manuals", "API"]) {
	docsNav.push({
		title: group,
		items: manifest.filter(page => page.eyebrow === group).map(({ slug, title }) => ({ slug, label: title })),
	});
}

const articles = import.meta.glob<string>(["../../generated/*.json", "!../../generated/manifest.json", "!../../generated/search.json"], { import: "default" });
for (const page of manifest) {
	docMeta.push({ ...page, toc: page.toc.map(item => ({ ...item, level: item.level === 3 ? 3 : 2 })) });
	bodies[page.slug] = lazy(async () => {
		const [{ article }, html] = await Promise.all([
			import("./article"),
			articles[`../../generated/${page.slug}.json`](),
		]);
		return { default: article(html) };
	});
}

export const docPages: DocPage[] = docMeta.map((meta) => {
	const Body = bodies[meta.slug];
	if (!Body) throw new Error(`no body registered for docs page "${meta.slug}"`);
	return { ...meta, Body };
});

export const docsBySlug = new Map(docPages.map((page) => [page.slug, page]));
