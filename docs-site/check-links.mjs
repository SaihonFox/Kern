import { createServer } from "vite";
import { createElement, Suspense } from "react";
import { renderToReadableStream } from "react-dom/server";
import { MemoryRouter } from "react-router-dom";

const server = await createServer({ server: { middlewareMode: true, hmr: false, watch: null }, appType: "custom" });
try {
	const { docPages, docsNav } = await server.ssrLoadModule("/src/content/docs/index.ts");
	const { registry } = await server.ssrLoadModule("/src/gallery/registry.ts");
	const routes = new Map(["/", "/components", ...registry.map(item => "/components/" + item.slug)].map(url => [url, new Set()]));
	const links = [];
	for (const { slug, Body, toc } of docPages) {
		const url = slug ? "/docs/" + slug : "/docs";
		if (routes.has(url)) throw Error("Duplicate route " + url);
		const stream = await renderToReadableStream(createElement(MemoryRouter, { initialEntries: [url] },
			createElement(Suspense, null, createElement(Body))), { onError(error) { throw error; } });
		await stream.allReady;
		const html = await new Response(stream).text();
		const ids = new Set([...html.matchAll(/ id="([^"]+)"/g)].map(match => match[1]));
		routes.set(url, ids);
		for (const { id } of toc) links.push([url, "#" + id]);
		for (const [, href] of html.matchAll(/ href="([/#][^"]*)"/g)) links.push([url, href]);
	}
	for (const group of docsNav) {
		for (const { slug } of group.items) links.push(["/docs", slug ? "/docs/" + slug : "/docs"]);
	}
	const broken = [];
	for (const [from, href] of links) {
		const { pathname, hash } = new URL(href, "https://kern.local" + from);
		const ids = routes.get(pathname);
		if (!ids || (hash && !ids.has(decodeURIComponent(hash.slice(1))))) broken.push(from + " → " + href);
	}
	if (broken.length) throw Error(broken.join("\n"));
	console.log(docPages.length + " pages rendered, " + links.length + " internal links and TOC entries checked");
} finally {
	await server.close();
}
