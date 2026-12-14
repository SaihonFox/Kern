import { ArrowRight, Boxes, Compass, Puzzle, Rocket, Terminal } from "lucide-react";
import { Link } from "react-router-dom";
import type { ReactNode } from "react";
import { Alert } from "../components/ui/alert";
import { Badge } from "../components/ui/badge";
import { CodeBlock } from "../components/ui/code-block";
import { Kbd } from "../components/ui/kbd";
import { registry } from "../gallery/registry";

export type DocPage = {
	slug: string;
	title: string;
	description: string;
	eyebrow: string;
	toc: { id: string; label: string }[];
	body: ReactNode;
};

const helloCode = `fun main {
	str name = "world"
	println(f"hello, \${name}!")
}`;

const projectCode = `fun build(workspace w) {
	w.name = "hello"
	w.target("hello", fun(target t) {
		t.kind = "app"
		t.src = ["src"]
		t.entry = "main"
	})
}`;

function CardLink({ to, title, description, icon }: { to: string; title: string; description: string; icon: ReactNode }) {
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

export const docPages: DocPage[] = [
	{
		slug: "",
		title: "Introduction",
		eyebrow: "Getting started",
		description: "Kern is a statically typed, expression-oriented language with a compact bytecode and a small VM.",
		toc: [
			{ id: "what", label: "What is Kern?" },
			{ id: "pipeline", label: "How it runs" },
			{ id: "principles", label: "Design principles" },
			{ id: "next", label: "Where to next" },
		],
		body: (
			<>
				<h2 id="what">What is Kern?</h2>
				<p>
					Kern is a general-purpose language built around a few strong ideas: values are expressions, names use
					<span className="font-mono"> snake_case</span>, types are checked before anything runs, and the compiler stays
					small enough to read. It ships with a standard library, a CLI, an LSP, a debugger and a test runner.
				</p>
				<CodeBlock code={helloCode} filename="hello.kern" showLineNumbers={false} />
				<p>
					The reference implementation is written in C# on .NET 11. It compiles Kern sources to <code>.kbc</code>{" "}
					bytecode which is executed by a VM; the same program can also be transpiled to C#/Kotlin or published as a
					native executable.
				</p>
				<Alert variant="info" title="This site is a preview">
					The documentation is being migrated from the repository. The{" "}
					<Link to="/components" className="underline">
						component gallery
					</Link>{" "}
					is already complete; language guides are next.
				</Alert>

				<h2 id="pipeline">How it runs</h2>
				<p>The compiler is a straight line of small stages, each one easy to inspect:</p>
				<ol>
					<li>
						<strong>Lexer → Parser → AST.</strong> Tokens become a typed syntax tree.
					</li>
					<li>
						<strong>Declarations and Binder.</strong> Names, overloads and types are resolved; the result is a bound
						tree.
					</li>
					<li>
						<strong>Code generator.</strong> The bound tree becomes <code>.kbc</code> bytecode.
					</li>
					<li>
						<strong>VM.</strong> A stack machine executes bytecode with garbage-collected values, async tasks and
						threads.
					</li>
				</ol>
				<CodeBlock
					language="bash"
					filename="terminal"
					showLineNumbers={false}
					code={`kernc check src/main.kern   # type-check only\nkernc run   src/main.kern   # compile and run\nkernc test                  # run #[test] functions`}
				/>

				<h2 id="principles">Design principles</h2>
				<ul>
					<li>
						<strong>Expression-oriented.</strong> <code>if</code>, <code>match</code>, blocks and <code>loop</code> can
						produce values.
					</li>
					<li>
						<strong>Value semantics for units.</strong> A <code>unit</code> is a value type by default;{" "}
						<code>unit!</code> marks an immutable one.
					</li>
					<li>
						<strong>No hidden control flow.</strong> No exceptions for expected failures — <code>result</code> and{" "}
						<code>panic</code> are explicit.
					</li>
					<li>
						<strong>The spec wins.</strong> When code and specification disagree, the code is fixed, not the spec.
					</li>
				</ul>

				<h2 id="next">Where to next</h2>
				<div className="mt-4 grid gap-3 sm:grid-cols-2">
					<CardLink to="/docs/installation" title="Installation" description="Build the toolchain from source in a few commands." icon={<Terminal className="size-4" />} />
					<CardLink to="/docs/quickstart" title="Quick start" description="Create, run and test your first Kern program." icon={<Rocket className="size-4" />} />
					<CardLink to="/components" title="Component gallery" description={`Browse ${registry.length} UI components with live examples.`} icon={<Boxes className="size-4" />} />
					<CardLink to="/docs/project-model" title="Project model" description="How build.kern describes targets, dependencies and tasks." icon={<Puzzle className="size-4" />} />
				</div>
			</>
		),
	},
	{
		slug: "installation",
		title: "Installation",
		eyebrow: "Getting started",
		description: "Build Kern from source on Windows, Linux or macOS with the .NET 11 SDK.",
		toc: [
			{ id: "requirements", label: "Requirements" },
			{ id: "build", label: "Build the toolchain" },
			{ id: "verify", label: "Verify" },
			{ id: "wrapper", label: "Release wrapper" },
		],
		body: (
			<>
				<h2 id="requirements">Requirements</h2>
				<ul>
					<li>
						.NET SDK <strong>11.0</strong> or newer (<code>global.json</code> pins the baseline).
					</li>
					<li>Git, and a terminal that renders UTF-8.</li>
					<li>
						Optional: VS Code with the Kern extension for the LSP, debugging and semantic highlighting.
					</li>
				</ul>

				<h2 id="build">Build the toolchain</h2>
				<p>Clone the repository and build the solution:</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`git clone <repository> kern\ncd kern\ndotnet build Kern.slnx\ndotnet test`}
				/>
				<p>
					The build produces the <code>kernc</code> CLI, the VM, the standard libraries and the editor server. The
					repository style checker is a Node script; it is not required to compile Kern programs.
				</p>
				<Alert variant="warning" title="Keep the tree clean">
					Build output goes to <code>bin/</code> and <code>obj/</code> (ignored by Git). Test and build logs belong in{" "}
					<code>logs/</code>.
				</Alert>

				<h2 id="verify">Verify</h2>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc help\ndotnet test   # 1,171 tests on the current main`}
				/>
				<p>
					If the suite is green and <code>kernc help</code> prints grouped commands, the toolchain works.
				</p>

				<h2 id="wrapper">Release wrapper</h2>
				<p>
					Prebuilt archives are published on GitHub Releases. The <code>kernw</code> script downloads the archive for
					the current platform, verifies its checksum and unpacks it into a local cache:
				</p>
				<CodeBlock language="bash" showLineNumbers={false} code={`./kernw --help\n./kernw run examples/01_basics`} />
			</>
		),
	},
	{
		slug: "quickstart",
		title: "Quick start",
		eyebrow: "Getting started",
		description: "Create a project, run it, then add a unit, a test and a release build.",
		toc: [
			{ id: "create", label: "Create a project" },
			{ id: "first-program", label: "First program" },
			{ id: "types", label: "Add a unit" },
			{ id: "tests", label: "Write a test" },
			{ id: "release", label: "Build a release" },
		],
		body: (
			<>
				<h2 id="create">Create a project</h2>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc new hello\ncd hello\nkernc run .`}
				/>
				<p>
					<code>kernc new</code> writes a conventional layout: <code>src/main.kern</code> and an optional{" "}
					<code>build.kern</code>. Plain folders work too — the CLI follows conventions when there is no build script.
				</p>

				<h2 id="first-program">First program</h2>
				<CodeBlock code={helloCode} filename="src/main.kern" />
				<p>
					<code>fun main</code> is the entry point. String interpolation uses <code>f"…"</code>; the format after{" "}
					<code>:</code> follows .NET format strings, so <code>{"${value:.2f}"}</code> prints two decimals.
				</p>

				<h2 id="types">Add a unit</h2>
				<CodeBlock
					filename="src/main.kern"
					code={`unit Point(f64 x, f64 y) {
\tf64 len => ($x ** 2 + $y ** 2) ** 0.5

\top +(Point other) -> Point
\t\tPoint($x + other.x, $y + other.y)
}

fun main {
\tPoint a(3.0, 4.0)
\tPoint b(1.0, 2.0)
\tPoint c = a + b
\tprintln(f"len = \${c.len:.2f}")   // len = 5.00
}`}
				/>
				<p>
					<code>$x</code> refers to the primary field, <code>=&gt; </code> declares a computed property and{" "}
					<code>op +</code> adds an operator. Units are value types, so <code>a</code> is not mutated.
				</p>

				<h2 id="tests">Write a test</h2>
				<CodeBlock
					filename="src/main.kern"
					code={`#[test]
fun point_length() {
\tPoint p(3.0, 4.0)
\tassert(p.len == 5.0)
}`}
				/>
				<CodeBlock language="bash" showLineNumbers={false} code={`kernc test`} />
				<p>
					<code>#[test]</code> functions are collected by the test runner. Property-based tests are available via{" "}
					<code>kern.test.for_all</code>.
				</p>

				<h2 id="release">Build a release</h2>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc build -p release .\nkernc build --native .          # NativeAOT or single-file host\nkernc wasm .                    # WebAssembly component`}
				/>
				<p>
					The release build writes <code>.kbc</code> artifacts under <code>dist/</code>. Native publication falls back
					to a self-contained host when the program uses features that AOT cannot support, and prints the reason.
				</p>
			</>
		),
	},
	{
		slug: "project-model",
		title: "Project model",
		eyebrow: "Project",
		description: "build.kern is ordinary Kern code: workspaces, targets, dependencies and tasks.",
		toc: [
			{ id: "convention", label: "Convention first" },
			{ id: "build-kern", label: "build.kern" },
			{ id: "targets", label: "Targets and kinds" },
			{ id: "workspaces", label: "Workspaces" },
			{ id: "tasks", label: "Tasks" },
		],
		body: (
			<>
				<h2 id="convention">Convention first</h2>
				<p>
					Sources are read from <code>src/**/*.kern</code>; if there is no <code>src/</code>, from the project root.
					A folder with <code>src/main.kern</code> runs without any configuration.
				</p>

				<h2 id="build-kern">build.kern</h2>
				<p>
					When you need more control, add <code>build.kern</code>. It exports a <code>build(workspace w)</code>{" "}
					function which is executed by the VM at build time and type-checked like any other Kern code.
				</p>
				<CodeBlock code={projectCode} filename="build.kern" />

				<h2 id="targets">Targets and kinds</h2>
				<ul>
					<li>
						<code>t.kind = "app"</code> or <code>"lib"</code> — an executable or a library.
					</li>
					<li>
						<code>t.src = ["src"]</code> — source roots.
					</li>
					<li>
						<code>t.entry = "main"</code> — the entry function name.
					</li>
					<li>
						<code>t.kbc("libs/mathx")</code> — link a compiled bytecode library; <code>t.lib_path</code> adds a search
						root.
					</li>
					<li>
						<code>t.pkg("name", url: "…", sha256: "…")</code> — fetch a package zip and verify its hash.
					</li>
				</ul>

				<h2 id="workspaces">Workspaces</h2>
				<CodeBlock
					code={`fun build(workspace w) {
\tw.name = "root"
\tw.include("libs/mathx")      // a nested project with its own build.kern
\tw.target("cli", fun(target t) {
\t\tt.kind = "app"
\t\tt.deps = ["mathx"]
\t})
}`}
				/>
				<p>
					Running <code>kernc build</code> at the workspace root builds every reachable project; passing a path builds
					just that one. Task ids are <code>target:task</code> locally and <code>project:target:task</code> from the
					root.
				</p>

				<h2 id="tasks">Tasks</h2>
				<p>
					Targets can define tasks; the CLI exposes them through <code>kernc build -p release</code>,{" "}
					<code>kernc help build</code> and <code>-h</code> on every command. Environment variables set in the build
					script are forwarded to the program process.
				</p>
				<Alert variant="info" title="Bytecode libraries">
					Libraries built with <code>kernc dll</code> match types by full name (<code>module.Type</code>), so a consumer
					can safely define its own <code>User</code> without clashing with the library's.
				</Alert>
			</>
		),
	},
	{
		slug: "components",
		title: "Components",
		eyebrow: "UI",
		description: "The site's component system: tokens, motion rules and the live gallery.",
		toc: [
			{ id: "tokens", label: "Design tokens" },
			{ id: "motion", label: "Motion" },
			{ id: "gallery", label: "Gallery" },
			{ id: "adding", label: "Adding a component" },
		],
		body: (
			<>
				<h2 id="tokens">Design tokens</h2>
				<p>
					Every colour, radius and font comes from CSS custom properties declared in{" "}
					<code>src/styles/index.css</code> and exposed to Tailwind through <code>@theme inline</code>. The{" "}
					<code>.dark</code> class on <code>&lt;html&gt;</code> switches the palette; no component hard-codes a colour.
				</p>
				<ul>
					<li>
						<code>canvas / surface / surface-2</code> — page and layer backgrounds.
					</li>
					<li>
						<code>ink / ink-soft / muted</code> — text hierarchy.
					</li>
					<li>
						<code>brand / accent / violet</code> — accents; <code>danger</code> and <code>warning</code> for states.
					</li>
					<li>
						<code>line / line-strong</code> — borders and dividers.
					</li>
				</ul>
				<CodeBlock
					filename="src/styles/index.css"
					code={`.dark {
\t--canvas: #07080a;
\t--surface: #0d1013;
\t--ink: #f1f4f5;
\t--brand: #3ecf8e;
\t--line: #1c2226;
}`}
				/>

				<h2 id="motion">Motion</h2>
				<p>
					Animations are deliberately short: 150–300 ms for interactions, 500–700 ms for reveals. Layouts use spring
					transitions from <code>motion/react</code>; ambient effects (aurora, marquee, typing) are CSS or a single
					interval. All of them respect <code>prefers-reduced-motion</code>.
				</p>
				<ul>
					<li>
						<strong>Tabs and segmented controls</strong> share a <code>layoutId</code> indicator.
					</li>
					<li>
						<strong>Dialogs and toasts</strong> enter with a spring and leave with a short fade.
					</li>
					<li>
						<strong>Scroll reveals</strong> use <code>whileInView</code> with a negative margin so content appears just
						before it reaches the viewport.
					</li>
				</ul>

				<h2 id="gallery">Gallery</h2>
				<p>
					The gallery is data-driven. Each entry lists examples (live render + the source shown next to it) and a props
					table. Open it to browse all {registry.length} components:
				</p>
				<div className="mt-4 grid gap-3 sm:grid-cols-2">
					<CardLink to="/components" title="Component gallery" description="Filter by category, search by name, open live examples." icon={<Boxes className="size-4" />} />
					<CardLink to="/components/button" title="Start with Button" description="Variants, sizes, icons and loading states." icon={<Compass className="size-4" />} />
				</div>

				<h2 id="adding">Adding a component</h2>
				<ol>
					<li>
						Create <code>src/components/ui/name.tsx</code> and use only token utilities.
					</li>
					<li>
						Add an entry in <code>src/gallery/entries/&lt;category&gt;.tsx</code> with at least two examples and a props
						table.
					</li>
					<li>
						Check both themes and the 360 px layout. Run <code>npm run build</code> — it type-checks as well.
					</li>
				</ol>
				<p className="flex items-center gap-2">
					<Badge variant="brand">Tip</Badge> Press <Kbd>⌘</Kbd> <Kbd>K</Kbd> anywhere to jump to a component.
				</p>
			</>
		),
	},
];

export const docsBySlug = new Map(docPages.map((page) => [page.slug, page]));

export const docsNav: { title: string; items: { label: string; slug?: string; soon?: boolean }[] }[] = [
	{
		title: "Getting started",
		items: [
			{ label: "Introduction", slug: "" },
			{ label: "Installation", slug: "installation" },
			{ label: "Quick start", slug: "quickstart" },
		],
	},
	{
		title: "Project",
		items: [{ label: "Project model", slug: "project-model" }],
	},
	{
		title: "UI",
		items: [{ label: "Components", slug: "components" }],
	},
	{
		title: "Language",
		items: [
			{ label: "Types", soon: true },
			{ label: "Units", soon: true },
			{ label: "Pattern matching", soon: true },
			{ label: "Async and errors", soon: true },
		],
	},
	{
		title: "Reference",
		items: [
			{ label: "Standard library", soon: true },
			{ label: "CLI", soon: true },
			{ label: "Debugger and LSP", soon: true },
		],
	},
];

