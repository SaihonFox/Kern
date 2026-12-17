import { lazy } from "react";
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

export const docPages: DocPage[] = docMeta.map((meta) => {
	const Body = bodies[meta.slug];
	if (!Body) throw new Error(`no body registered for docs page "${meta.slug}"`);
	return { ...meta, Body };
});

export const docsBySlug = new Map(docPages.map((page) => [page.slug, page]));
