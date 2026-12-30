import { existsSync, mkdirSync, readFileSync, readdirSync, statSync, writeFileSync } from "node:fs";
import { posix as path } from "node:path";
import GithubSlugger from "github-slugger";
import { Marked, Renderer } from "marked";

const out = "src/generated";
mkdirSync(out, { recursive: true });
const read = file => readFileSync("../" + file, "utf8").replaceAll("\r\n", "\n");
const save = (name, data) => writeFileSync(out + "/" + name + ".json", JSON.stringify(data));
const pages = [];
function add(eyebrow, slug, title, file, description) {
	pages.push({ eyebrow, slug, title, file, description, toc: [], ids: new Set() });
}

add("Manuals", "spec", "Language specification", "docs/spec/kern.en.md", "Full specification in Russian, including historical design notes. Later amendments take precedence.");
add("Manuals", "language-changes", "Language changelog", "CHANGELOG_LANG.md", "The complete record of changes to syntax, semantics, libraries and diagnostics.");
add("Manuals", "examples", "Examples", "examples/README.md", "Browse project files, build instructions and sample programs.");
add("Manuals", "wasm", "WebAssembly", "docs/WASM.md", "Browser and WASI targets, JS interop, permissions and troubleshooting.");
add("Manuals", "permissions", "Permissions", "docs/CAPABILITIES.md", "Runtime grants, scopes and package permissions.");
add("Manuals", "libraries", "Library setup", "docs/LIBRARIES.md", "Build, load and configure external libraries.");
add("Manuals", "distribution", "Distribution", "docs/DISTRIBUTION.md", "Release archives, installation and platform support.");

const api = {
	README: ["api", "API index"],
	types: ["api-types", "Built-in types"],
	"kern-modules": ["modules", "Kern modules & build API"],
	"std-guide": ["recipes", "Standard library recipes"],
	"Kern.Runtime": ["runtime", "Kern.Runtime"],
	"Kern.Lib.Backend": ["backend", "Kern.Lib.Backend"],
	"backend-openapi": ["openapi", "OpenAPI & Swagger UI"],
	"Kern.Lib.Db": ["db", "Kern.Lib.Db"],
	"orm-query": ["orm", "ORM queries"],
	"Kern.Lib.Di": ["di", "Kern.Lib.Di"],
	"Kern.Lib.Ffi": ["ffi", "Kern.Lib.Ffi"],
	"ffi-extensions": ["ffi-guide", "FFI callbacks & arrays"],
	"Kern.Lib.Transpile": ["transpile", "Kern.Lib.Transpile"],
	security: ["security", "kern.security"],
	"test-extras": ["testing", "Snapshots & test cases"],
	"cli-extensions": ["cli-extensions", "CLI commands and parameters"],
	embedding: ["embedding", "Embedding Kern"],
	"issue3-libraries": ["application-modules", "Application modules"],
	"Kern.Lib.Tui": ["tui", "Kern.Lib.Tui"],
	"Kern.Lib.Visual": ["visual", "Kern.Lib.Visual"],
	"tui-widgets": ["tui-widgets", "Terminal widgets"],
	"visual-graph": ["visual-graph", "Flow graphs"],
	"reactive-extensions": ["reactive-extensions", "Reactive streams"],
	"loop-optimizations": ["loop-optimizations", "Loop optimizations"],
	"ranges-optimization": ["ranges-optimization", "Range optimization"],
	"tail-optimization": ["tail-optimization", "Tail calls"],
	"native-aot": ["native-aot", "NativeAOT"],
};
for (const [name, [slug, title]] of Object.entries(api)) {
	const file = "docs/api/" + name + ".md";
	const heading = read(file).split("\n")[0].replace(/^# /, "").replaceAll("\`", "");
	add("API", slug, title, file, heading === title ? "Module index, signatures, overloads and source locations." : heading);
}

const routes = new Map(pages.map(page => [page.file, page.slug]));
routes.set("docs/api/security-preview.md", "security");
for (const name of readdirSync("../docs/api")) {
	if (name.endsWith(".md") && !routes.has("docs/api/" + name)) throw Error("Missing API page: " + name);
}
const samples = JSON.parse(readFileSync("sample-output.json", "utf8"));
const conditions = {
	"13_db_web": "при запуске сервера",
	"15_databases": "без KERN_PG_URL и KERN_MYSQL_URL",
	"17_http_clients": "при успешных запросах",
	"19_gui": "после закрытия окна",
	"25_transpile": "при успешной транспиляции, сокращённо",
	"27_backend": "после остановки сервера",
	"42_wasm": "CLI без аргументов",
};
function exampleSource(file) {
	const code = read(file).trimEnd();
	if (!/^\s*(?:async )?fun main\b/m.test(code)) return code;
	const [, project] = file.split("/");
	const key = file.slice("examples/".length);
	const golden = "examples/" + project + "/expected.out";
	const lines = samples[key] ?? (existsSync("../" + golden)
		? read(golden).replace(/\n$/, "").split("\n")
		: samples[project]);
	if (!lines) {
		if (/\bprint(?:ln)?\(/.test(code)) throw Error("Missing sample output for " + file);
		return code;
	}
	const condition = samples[key] ? undefined : conditions[project];
	const label = condition ? "Вывод (" + condition + ")" : "Вывод";
	return code + "\n\n// " + label + ":\n" + lines.map(line => line ? "// " + line : "//").join("\n");
}

const projects = readdirSync("../examples").filter(name => /^(\d+|arch)_/.test(name));
function sources(dir) {
	return readdirSync("../" + dir, { withFileTypes: true }).flatMap(entry => {
		const file = dir + "/" + entry.name;
		if (entry.isDirectory() && !["out", "dist", "bin", "obj"].includes(entry.name) && !entry.name.startsWith(".")) return sources(file);
		return entry.isFile() && file.endsWith(".kern") ? [file] : [];
	});
}
for (const project of projects) {
	const dir = "examples/" + project;
	const slug = "example-" + project;
	const file = dir + "/README.md";
	const files = sources(dir);
	if (!files.length) throw Error("No sources for " + project);
	add("Examples", slug, project, file, dir);
	for (const f of [file, dir, ...files]) routes.set(f, slug);
	pages.at(-1).files = files;
}

const links = [];
const search = [];
const escape = text => text.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;").replaceAll('"', "&quot;");
for (const page of pages) {
	const { file, slug, title, toc, ids, files } = page;
	const slugger = new GithubSlugger();
	let markdown = existsSync("../" + file) ? read(file) : "";
	if (slug === "spec") markdown = markdown.replace(/^Ты - эксперт .*$/m, "");
	if (slug === "examples") {
		const groups = Map.groupBy(projects, name => name.startsWith("arch_") ? "Architecture" : Math.floor(parseInt(name, 10) / 20));
		const catalog = Array.from(groups.values(), entries => {
			const group = entries[0].startsWith("arch_") ? "Architecture" : entries[0].split("_")[0] + "–" + entries.at(-1).split("_")[0];
			return "### " + group + "\n\n" + entries.map(name => "- [" + name + "](" + name + "/)").join("\n");
		});
		markdown = "## Проекты\n\n" + catalog.join("\n\n") + "\n\n## Запуск\n\n" + markdown.replace(/^# .*\n/, "");
		markdown = markdown.replace(/^\| (\d+_\w+) \|/gm, "| [$1]($1/) |");
	}
	if (files) {
		markdown = "[Все примеры](../README.md)\n\n" + markdown.replace(/^# .*\n/, "") + files.map(f =>
			"\n\n## " + f.slice(path.dirname(file).length + 1) + "\n\n````kern\n" + exampleSource(f) + "\n````\n").join("");
	}
	const renderer = new Renderer();
	renderer.html = ({ text }) => /^<br\s*\/?>$/i.test(text) ? "<br>" : escape(text);
	renderer.heading = function ({ depth, tokens, text }) {
		if (depth === 1) return "";
		const label = text.replaceAll("`", "");
		const id = slugger.slug(label) || slugger.slug("section");
		ids.add(id);
		if (depth === 2 || (depth === 3 && !file.includes("Kern."))) toc.push({ id, label, level: depth });
		search.push({ label, description: title, href: "/docs/" + slug + "#" + id });
		return '<h' + depth + ' id="' + escape(id) + '">' + this.parser.parseInline(tokens) + '</h' + depth + '>\n';
	};
	renderer.link = function (token) {
		const href = token.href;
		if (/^https?:\/\//i.test(href)) return Renderer.prototype.link.call(this, token);
		const [relative, hash] = href.split("#");
		const target = relative ? path.join(path.dirname(file), decodeURIComponent(relative)).replace(/\/$/, "") : file;
		if (target.startsWith("../") || /[:\\]/.test(target)) throw Error("Unexpected link " + href);
		const route = routes.get(target);
		let url;
		if (route) {
			const anchor = hash ? decodeURIComponent(hash) : target.endsWith(".kern") && route.startsWith("example-")
				? new GithubSlugger().slug(path.relative(path.dirname(pages.find(item => item.slug === route).file), target)) : "";
			if (anchor) links.push({ file, route, anchor });
			url = "/docs/" + route + (anchor ? "#" + encodeURIComponent(anchor) : "");
		} else {
			const info = statSync("../" + target);
			url = "https://github.com/SaihonFox/Kern/" + (info.isDirectory() ? "tree" : "blob") + "/master/" + target + (hash ? "#" + hash : "");
		}
		return Renderer.prototype.link.call(this, { ...token, href: url });
	};
	renderer.image = ({ text }) => escape(text);
	const marked = new Marked({ renderer });
	const html = marked.parse(markdown);
	save(slug, html);
}
for (const { file, route, anchor } of links) {
	if (!pages.find(page => page.slug === route)?.ids.has(anchor)) throw Error(file + " → " + route + "#" + anchor);
}
save("manifest", pages.map(({ slug, eyebrow, title, description, toc }) => ({ slug, eyebrow, title, description, toc })));
save("search", search);
console.log(pages.length + " documents, " + search.length + " headings, " + links.length + " checked anchors");
