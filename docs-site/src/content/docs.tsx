import { ArrowRight, Boxes, Braces, Compass, Layers, Puzzle, Rocket, Terminal, Workflow, Zap } from "lucide-react";
import { Link } from "react-router-dom";
import type { ReactNode } from "react";
import { Alert } from "../components/ui/alert";
import { Badge } from "../components/ui/badge";
import { CodeBlock } from "../components/ui/code-block";
import { Kbd } from "../components/ui/kbd";
import { registry } from "../gallery/registry";
import { changelogPage } from "./changelog";

export type DocPage = {
	slug: string;
	title: string;
	description: string;
	eyebrow: string;
	toc: { id: string; label: string; level?: 2 | 3 }[];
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
			{ id: "toolchain", label: "Toolchain" },
			{ id: "status", label: "Project status" },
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
					and the language guides are already complete; recent changes are recorded in the{" "}
					<Link to="/docs/changelog" className="underline">
						changelog
					</Link>
					.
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

				<h2 id="toolchain">Toolchain</h2>
				<p>
					Kern is not just a compiler. The repository builds one command-line program, <code>kernc</code>, that
					wraps every tool the language needs:
				</p>
				<ul>
					<li>
						<strong>Compiler and VM.</strong> <code>kernc build</code> writes <code>.kbc</code> bytecode;
						<code>kernc run</code> compiles and executes it in one step.
					</li>
					<li>
						<strong>Type checker.</strong> <code>kernc check</code> reports errors and warnings without producing
						an artifact, which makes it the right command for editors and CI.
					</li>
					<li>
						<strong>Test runner.</strong> <code>kernc test</code> collects <code>#[test]</code> functions and
						<code>#[test_case]</code> data sets, each in a fresh VM.
					</li>
					<li>
						<strong>REPL.</strong> <code>kernc repl</code> evaluates expressions and statements interactively.
					</li>
					<li>
						<strong>Formatter and docs.</strong> <code>kernc fmt</code> normalises sources;
						<code>kernc doc</code> turns <code>///</code> comments into Markdown and checks the examples.
					</li>
					<li>
						<strong>Debugger and LSP.</strong> <code>kernc debug</code> speaks DAP or attaches to a running
						program; <code>kernc lsp</code> serves completion, diagnostics and navigation over stdio.
					</li>
					<li>
						<strong>Inspectors.</strong> <code>kernc dis</code> disassembles bytecode and
						<code>kernc explain-type</code> shows how one expression was typed.
					</li>
				</ul>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc check .                 # diagnostics only
kernc run --watch .           # restart on change
kernc test .                  # #[test] functions
kernc fmt --check .           # formatting gate`}
				/>

				<h2 id="status">Project status</h2>
				<p>
					The language is at specification version 0.1 and is still moving. The compiler, the VM, the core runtime
					and the tooling are implemented and covered by <strong>1,171 tests</strong>; the bundled libraries are
					built and linked separately. Macros, the debugger, the language server and the WebAssembly targets all
					work; a Compose-style GUI toolkit (<code>kern.ui</code>) is the remaining stage-2 area and needs an owner
					decision before work starts.
				</p>
				<ul>
					<li>
						<strong>Stable enough to write programs.</strong> Types, units, pattern matching, generics, async,
						collections, JSON, files, HTTP and testing all work end to end.
					</li>
					<li>
						<strong>Changing by design.</strong> The spec is the source of truth, and every syntax or semantic
						change lands in the spec and the changelog together.
					</li>
					<li>
						<strong>Honest diagnostics.</strong> Unsupported constructs fail to compile instead of silently
						producing different behaviour.
					</li>
				</ul>
				<Alert variant="info" title="What to trust">
					Examples on this site are compiled with the current <code>kernc</code> before they are published. If a
					snippet and the specification ever disagree, the specification wins — and the implementation is fixed.
				</Alert>

				<h2 id="next">Where to next</h2>
				<div className="mt-4 grid gap-3 sm:grid-cols-2">
					<CardLink to="/docs/installation" title="Installation" description="Build the toolchain from source in a few commands." icon={<Terminal className="size-4" />} />
					<CardLink to="/docs/quickstart" title="Quick start" description="Create, run and test your first Kern program." icon={<Rocket className="size-4" />} />
					<CardLink to="/components" title="Component gallery" description={`Browse ${registry.length} UI components with live examples.`} icon={<Boxes className="size-4" />} />
					<CardLink to="/docs/project-model" title="Project model" description="How build.kern describes targets, dependencies and tasks." icon={<Puzzle className="size-4" />} />
					<CardLink to="/docs/types" title="Types" description="Primitives, collections, tuples, unions and null safety." icon={<Braces className="size-4" />} />
					<CardLink to="/docs/units" title="Units" description="Value types with computed properties, operators and patterns." icon={<Layers className="size-4" />} />
					<CardLink to="/docs/patterns" title="Pattern matching" description="match, guards, ranges, list and structural patterns." icon={<Workflow className="size-4" />} />
					<CardLink to="/docs/async" title="Async and errors" description="Tasks, await, result and panic without hidden control flow." icon={<Zap className="size-4" />} />
					<CardLink to="/docs/changelog" title="Changelog" description="Language, std and tooling changes, newest first." icon={<Compass className="size-4" />} />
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
			{ id: "editor", label: "Editor setup" },
			{ id: "wrapper", label: "Release wrapper" },
			{ id: "troubleshoot", label: "Troubleshooting" },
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

				<h2 id="editor">Editor setup</h2>
				<p>
					The VS Code extension talks to <code>kernc lsp</code>, which speaks the language server protocol over
					stdin and stdout. Point the extension at the built binary or make sure <code>kernc</code> is on
					<code>PATH</code>; it then provides diagnostics, completion, hover, go to definition and semantic
					highlighting.
				</p>
				<ul>
					<li>
						<strong>Diagnostics</strong> come from the same checker as <code>kernc check</code>, so editor and CI
						agree.
					</li>
					<li>
						<strong>Debugging</strong> uses the built-in debug server: launch, attach by PID or DAP, with
						breakpoints, stepping, locals and expression evaluation.
					</li>
					<li>
						<strong>Project code</strong> — <code>build.kern</code> and macros — is not executed during analysis
						unless you pass <code>--execute-project-code</code>. Only do that for projects you trust.
					</li>
				</ul>
				<CodeBlock language="bash" showLineNumbers={false} code={`kernc lsp\nkernc debug --dap 5678 src/main.kern`} />

				<h2 id="wrapper">Release wrapper</h2>
				<p>
					Prebuilt archives are published on GitHub Releases. The <code>kernw</code> script downloads the archive for
					the current platform, verifies its checksum and unpacks it into a local cache. An optional{" "}
					<code>tag=</code> line in <code>kern-version</code> pins an exact release tag:
				</p>
				<CodeBlock language="bash" showLineNumbers={false} code={`./kernw --help\n./kernw run examples/01_basics`} />

				<h2 id="troubleshoot">Troubleshooting</h2>
				<ul>
					<li>
						<strong>The wrong SDK is selected.</strong> <code>global.json</code> pins the .NET 11 baseline; run
						<code>dotnet --version</code> and install the matching SDK rather than overriding the pin.
					</li>
					<li>
						<strong>The style checker fails on a clean checkout.</strong> <code>tools/check-style.mjs</code> needs
						Node; it is a repository tool and never required to compile Kern programs.
					</li>
					<li>
						<strong>Text is garbled in the console.</strong> Kern writes UTF-8. On Windows, use Windows Terminal
						or set the code page to 65001.
					</li>
					<li>
						<strong>Stale output after a failed build.</strong> <code>kernc clean .</code> removes <code>out/</code>
						and <code>dist/</code>; incremental builds then start from scratch.
					</li>
					<li>
						<strong><code>KRN1101</code> when using a library.</strong> The module is not linked into the target.
						Build <code>libs/Kern.Libs.slnx</code> once and add the library with <code>t.lib("kern.db")</code> in{" "}
						<code>build.kern</code>.
					</li>
				</ul>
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
			{ id: "args", label: "Pass arguments" },
			{ id: "types", label: "Add a unit" },
			{ id: "tests", label: "Write a test" },
			{ id: "repl", label: "Try the REPL" },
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

				<h2 id="args">Pass arguments</h2>
				<p>
					A program that needs command-line input declares <code>main(list&lt;str&gt; args)</code>. The list holds
					only the program's own arguments, not the compiler flags:
				</p>
				<CodeBlock
					filename="src/main.kern"
					code={`fun main(list<str> args) {
	loop var arg in args {
		println(f"arg = \${arg}")
	}
}`}
				/>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc run . -- --verbose input.txt`}
				/>
				<p>
					Everything after <code>--</code> is forwarded untouched, so flags that belong to the program are never
					parsed by <code>kernc</code>. Without an explicit <code>--</code>, the CLI would treat
					<code>--verbose</code> as one of its own options.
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

				<h2 id="repl">Try the REPL</h2>
				<p>
					<code>kernc repl</code> starts an interactive console for quick experiments. Expressions print their
					value, statements are remembered, and the usual compiler diagnostics appear immediately:
				</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`$ kernc repl
kern> 6 * 7
42
kern> 42 + 1
43
kern> :quit`}
				/>
				<ul>
					<li>
						<code>:help</code> prints the list of REPL commands.
					</li>
					<li>
						<code>:cancel</code> interrupts a long-running evaluation without losing the session.
					</li>
					<li>
						<code>:quit</code> (or Ctrl+D) leaves the REPL.
					</li>
				</ul>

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
			{ id: "packages", label: "Packages and libraries" },
			{ id: "profiles", label: "Profiles and environment" },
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

				<h2 id="packages">Packages and libraries</h2>
				<p>
					Dependencies come in three shapes. Source and target dependencies are compiled together;
					<code>.kbc</code> files are linked through interface stubs; external <code>Kern.Lib.*</code> libraries are
					loaded by module name:
				</p>
				<CodeBlock
					filename="build.kern"
					code={`fun build(workspace w) {
\tw.target("app", fun(target t) {
\t\tt.kind = "app"
\t\tt.deps = ["core"]                          // source dependency
\t\tt.kbc("../mathx/out/mathx.kbc")            // compiled dependency
\t\tt.lib("kern.db")                           // external library
\t\tt.pkg("tiny-json", url: "https://…/tiny-json.zip", sha256: "…")
\t})
}`}
				/>
				<ul>
					<li>
						<strong><code>t.deps</code></strong> references another target, locally or as{" "}
						<code>project:target</code>. A <code>lib</code> dependency contributes its modules to the consumer.
					</li>
					<li>
						<strong><code>t.kbc</code></strong> links a bytecode library through interface stubs, so library types
						are checked like source types.
					</li>
					<li>
						<strong><code>t.lib</code></strong> loads a bundled library such as <code>kern.db</code>. The loader
						searches <code>KERN_LIBS</code>, <code>libs/</code>, <code>libs/_out/</code>,{" "}
						<code>~/.kern/libs</code>, the project libraries and any <code>w.lib_path</code> or{" "}
						<code>t.lib_path</code> in order.
					</li>
					<li>
						<strong><code>t.pkg</code></strong> downloads a zip over HTTPS, verifies its SHA-256 and caches it under{" "}
						<code>~/.kern/pkgs/&lt;sha256&gt;</code>. There is no registry and no version solving: the package is
						pinned by its hash.
					</li>
				</ul>
				<p>
					If a module is used without being linked, the build fails with <code>KRN1101</code> — a missing dependency
					is a compile error, not a surprise at runtime.
				</p>

				<h2 id="profiles">Profiles and environment</h2>
				<p>
					Workspace and per-target compiler settings have defaults; profiles override them for one build. Two
					profiles are built in: <code>debug</code> (<code>-O1</code>, the default) and <code>release</code>{" "}
					(<code>-O2</code>).
				</p>
				<CodeBlock
					filename="build.kern"
					code={`fun build(workspace w) {
\tw.compiler.optimize = 1
\tw.profile("release", fun(profile p) {
\t\tp.optimize = 2
\t\tp.warnings_as_errors = true
\t\tp.env["MODE"] = "prod"
\t})
}`}
				/>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc build -p release .\nkernc run   -p release .`}
				/>
				<p>
					Environment variables declared on a profile or a target are exported to the program process and to build
					tasks, where the program can read them with <code>env.get("MODE")</code>. Inside <code>build.kern</code>{" "}
					itself, <code>w.env("NAME")</code> reads the current process environment.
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
		slug: "types",
		title: "Types",
		eyebrow: "Language",
		description: "Primitives, collections, tuples, unions and null safety — every type is checked before anything runs.",
		toc: [
			{ id: "primitives", label: "Primitives" },
			{ id: "strings", label: "Strings and text" },
			{ id: "collections", label: "Collections" },
			{ id: "tuples", label: "Tuples" },
			{ id: "unions", label: "Union types" },
			{ id: "aliases", label: "Union aliases" },
			{ id: "null", label: "Null safety" },
			{ id: "conversions", label: "Conversions" },
			{ id: "functions", label: "Functions and lambdas" },
		],
		body: (
			<>
				<h2 id="primitives">Primitives</h2>
				<p>
					Kern has fixed-width numbers, text, booleans and the empty <code>void</code> type. Unsuffixed literals
					adapt to the expected numeric type; suffixed literals keep their exact type.
				</p>
				<CodeBlock
					filename="types.kern"
					code={`i32 count = 42
u8 mask = 0b1010_0101
f64 ratio = 0.5
str greeting = "hello"
char letter = 'k'
bool ready = true`}
				/>
				<ul>
					<li>
						<strong>Integers:</strong> <code>i8</code> to <code>i64</code> and <code>u8</code> to <code>u64</code>.
						Bitwise operators apply to integers only; shifts keep the type of the left operand.
					</li>
					<li>
						<strong>Floats:</strong> <code>f16</code>, <code>f32</code>, <code>f64</code>. Unsuffixed float
						literals are <code>f64</code>.
					</li>
					<li>
						<strong>Text:</strong> <code>str</code> and <code>char</code>. Lengths and indices count UTF-16 code
						units; graphemes are available through <code>graphemes()</code> and friends.
					</li>
					<li>
						<strong>Special:</strong> <code>void</code> has no value, <code>never</code> is the result of{" "}
						<code>panic</code>, <code>ret</code> and other diverging expressions, and is compatible with every
						type.
					</li>
				</ul>

				<h2 id="strings">Strings and text</h2>
				<p>
					<code>str</code> is a sequence of UTF-16 code units with a rich method set: indexing, slicing, case
					conversion, splitting, joining, padding and searching. Indices count code units; use the grapheme helpers
					when a character may be composed of several units.
				</p>
				<CodeBlock
					filename="strings.kern"
					code={`str title = "Kern Language"
println(title.len)                  // 13
println(title[0..4])                // Kern
println(title.split(" "))           // ["Kern", "Language"]
println(["a", "b"].join("-"))       // a-b
println("Kern" in title)            // true
println(title.pad_left(16, '.'))    // ...Kern Language`}
				/>
				<p>
					Slices with <code>..</code> are half-open, negative indices count from the end, and every value has{" "}
					<code>to_str()</code> plus <code>to_debug()</code>, which quotes strings. String literals support
					interpolation with <code>f"…"</code> and .NET-style formats after a colon.
				</p>

				<h2 id="collections">Collections</h2>
				<p>
					Collection literals can be written without a type when the expected type is known, or with an explicit
					element type. An untyped <code>[1, 2, 3]</code> is always a <code>list</code>; an expected{" "}
					<code>array&lt;T&gt;</code> turns a typed<span> </span>
					<code>&lt;T&gt;[…]</code> literal into an array.
				</p>
				<CodeBlock
					filename="collections.kern"
					code={`list<i32> numbers = <i32>[1, 2, 3]
array<i32> fixed = <i32>[4, 5, 6]
dict<str, i32> scores = <str: i32>["ada": 10, "lin": 7]
list<i32> more = [..numbers, 4, 5]`}
				/>
				<p>
					<code>..expr</code> spreads another list or array into a list literal; the result is a copy. Empty
					literals (<code>[]</code>, <code>&lt;i32&gt;[]</code>) need an expected type. Beyond <code>list</code>,{" "}
					<code>array</code> and <code>dict</code>, the standard library adds <code>seq&lt;T&gt;</code> (lazy),{" "}
					<code>span&lt;T&gt;</code> (stack-only view), and frozen collections, which support the common read
					protocol (<code>len</code>, <code>is_empty</code>, <code>in</code>, <code>iter</code>, <code>to_list</code>).
				</p>

				<h2 id="tuples">Tuples</h2>
				<p>Tuples group values; fields are positional or named, and destructuring uses the same syntax as literals.</p>
				<CodeBlock
					filename="tuples.kern"
					code={`(i32, str) pair = (10, "hello")
(i32 x, i32 y) point = (1, 2)
(i32 a, str b) = pair
(i32 lo, i32 hi) bounds = (lo = 1, hi = 10)`}
				/>
				<p>
					Named literals take their names from the expected type, or from the literal when the type is unnamed.
					Use <code>_</code> to skip a component during destructuring.
				</p>

				<h2 id="unions">Union types</h2>
				<p>
					A union alias lists types that a value may hold; the variants are ordinary types, usually units, and{" "}
					<code>match</code> selects the actual one.
				</p>
				<CodeBlock
					code={`unit Circle(f64 radius)
unit Rect(f64 w, f64 h)
type Shape = [Circle, Rect]

match shape {
	Circle c => 3.14159 * c.radius ** 2
	Rect r => r.w * r.h
}`}
				/>
				<p>
					Aliases can be generic: <code>type Option&lt;T&gt; = [Some&lt;T&gt;, Nothing]</code> composes existing
					variants and substitutes the argument. A union never creates a new constructor — construction and
					patterns use the variant names.
				</p>

				<h2 id="aliases">Union aliases</h2>
				<p>
					<code>type</code> names a union of already declared types — most often <code>unit</code> variants.
					The alias adds no constructor and no new identity: the variants stay ordinary types and are created
					through their own names.
				</p>
				<CodeBlock
					code={`unit Circle(f64 radius)
unit Rect(f64 w, f64 h)

type Shape = [Circle, Rect]

fun area(Shape shape) -> f64
	match shape {
		Circle c => 3.14159 * c.radius ** 2
		Rect r => r.w * r.h
	}

fun main {
	println(area(Rect(2.0, 3.0)))     // 6
}`}
				/>
				<p>
					A generic alias works the same way: <code>type Option&lt;T&gt; = [Some&lt;T&gt;, Nothing]</code>{" "}
					lists units declared separately and passes <code>T</code> through, so <code>Option&lt;i32&gt;</code>{" "}
					works everywhere the alias is expected. <code>type</code> only names unions; it cannot rename a
					primitive. To create a distinct type with its own fields and methods, declare a <code>unit</code>.
				</p>

				<h2 id="null">Null safety</h2>
				<p>
					<code>T?</code> is the nullable form of <code>T</code>. <code>nil</code> is an explicit nullable value,
					while <code>none</code> is the uninitialized value and is allowed for any type.
				</p>
				<CodeBlock
					filename="nullable.kern"
					code={`str? nickname = nil
i32 width = nickname?.len ?: 0

if nickname != nil {
	println(nickname.len)   // narrowed to str
}

i32 forced = nickname!.len  // asserts non-nil, panics otherwise`}
				/>
				<ul>
					<li>
						<code>receiver?.member</code> and <code>receiver?.method()</code> return <code>nil</code> when the
						receiver is <code>nil</code>.
					</li>
					<li>
						<code>value ?: fallback</code> replaces both <code>nil</code> and <code>none</code> with a default.
					</li>
					<li>
						Comparing with <code>!= nil</code> narrows the type inside the branch; postfix <code>!</code> asserts
						non-nil.
					</li>
				</ul>

				<h2 id="conversions">Conversions</h2>
				<p>
					The postfix <code>:&gt;</code> operator converts explicitly: numbers truncate toward zero, narrowing
					integers keep the low bits, and types are checked at runtime for classes and units. User-defined
					conversions are declared with <code>op Target.:&gt;(Source value)</code>.
				</p>
				<CodeBlock
					code={`f64 ratio = 3.9
i32 whole = ratio:>i32        // 3
str text = 54:>str            // "54"
str label = f"pi = \${3.14159:.2f}"`}
				/>
				<p>
					Every value has <code>to_str()</code>; <code>to_debug()</code> additionally quotes top-level strings.
					Interpolation uses <code>f"…"</code> with .NET-style formats, and a literal <code>${"{"}</code> in text
					is escaped as <code>\${"{"}</code>.
				</p>

				<h2 id="functions">Functions and lambdas</h2>
				<p>
					Functions are values. A function type is written <code>fun(A) -&gt; B</code>, and a lambda is{" "}
					<code>fun(A a) -&gt; B expr</code>. Both can be passed as arguments, stored in variables and returned from
					other functions.
				</p>
				<CodeBlock
					code={`fun apply(fun(i32) -> i32 f, i32 value) -> i32
	f(value)

fun main {
	fun(i32) -> i32 double = fun(i32 n) -> i32 n * 2
	println(apply(double, 21))        // 42
	println([1, 2, 3].map(double))    // [2, 4, 6]
}`}
				/>
				<p>
					Collection methods such as <code>map</code> take a function, so lambdas compose with lists, arrays,
					dictionaries and sequences. Overloads are resolved by the argument types, and a function can call itself
					recursively by name.
				</p>
			</>
		),
	},
	{
		slug: "units",
		title: "Units",
		eyebrow: "Language",
		description: "Structs with value semantics: copied on assignment, compared field by field, and matched like types.",
		toc: [
			{ id: "declaration", label: "Declaration" },
			{ id: "value-semantics", label: "Value semantics" },
			{ id: "properties", label: "Computed properties" },
			{ id: "operators", label: "Operators" },
			{ id: "generics", label: "Generics and immutability" },
			{ id: "matching", label: "Matching" },
			{ id: "formatting", label: "Printing and formatting" },
			{ id: "identity", label: "Equality and identity" },
		],
		body: (
			<>
				<h2 id="declaration">Declaration</h2>
				<p>
					<code>unit</code> declares a value type. Constructor parameters become fields; fields and methods can
					also be written explicitly.
				</p>
				<CodeBlock
					code={`unit Point(f64 x, f64 y)

unit Counter(i32 value) {
	fun bump -> i32
		value + 1
}`}
				/>
				<p>
					Construct with the type name: <code>Point p(10.0, 20.0)</code>. Units do not support inheritance;
					composition and unions cover that ground.
				</p>

				<h2 id="value-semantics">Value semantics</h2>
				<p>Assignment copies the value, so mutating one unit never changes another.</p>
				<CodeBlock
					code={`Point a(1.0, 2.0)
Point b = a
b.x = 5.0
println(a.x)   // 1
println(b.x)   // 5`}
				/>
				<p>
					The same rule applies through member chains: each intermediate unit is copied, modified and written
					back to its owner, while class links in the chain are modified in place. Writing through a get-only
					property, an immutable unit, or a temporary is a compile error rather than a silently lost write.
				</p>

				<h2 id="properties">Computed properties</h2>
				<CodeBlock
					code={`unit Point(f64 x, f64 y) {
	f64 length => (x ** 2 + y ** 2) ** 0.5

	fun scaled(f64 k) -> f64
		length * k
}`}
				/>
				<p>
					<code>=&gt;</code> is the expression form; a <code>get</code> block works when the body needs statements.
					Units also receive <code>to_str()</code> automatically, printing field names and values.
				</p>

				<h2 id="operators">Operators</h2>
				<p>Operators are declared with <code>op</code>; <code>$</code> is the receiver when a name would conflict.</p>
				<CodeBlock
					code={`unit Vec(i32 x, i32 y) {
	op +(Vec other) -> Vec
		Vec(x + other.x, y + other.y)

	op [](i32 i) -> i32
		match i { 0 => x; _ => y }
}`}
				/>
				<p>
					<code>op []=</code> declares an indexer setter, and built-in lists, arrays and dictionaries have their own
					indexing rules with negative indices and slicing.
				</p>

				<h2 id="generics">Generics and immutability</h2>
				<CodeBlock
					code={`unit Box<T>(T value)
unit! FrozenPoint(i32 x, i32 y)`}
				/>
				<p>
					A generic unit works with the usual <code>&lt;T&gt;</code> arguments. <code>unit!</code> is the immutable
					form: it keeps value semantics, structural equality and patterns, implicitly converts to <code>unit</code>,
					but cannot convert back.
				</p>

				<h2 id="matching">Matching</h2>
				<p>
					Units participate in <code>match</code> directly. A single unit type is not treated as exhaustive by
					the coverage checker, so keep a <code>_</code> branch unless the subject is a union with every variant
					covered.
				</p>
				<CodeBlock
					code={`match point {
	Point(var x, var y) => println(f"x = \${x}, y = \${y}")
	_ => println("not a point")
}`}
				/>
				<p>
					<code>===</code> compares identity, while <code>==</code> compares field values. A copy is structurally
					equal but not identical.
				</p>

				<h2 id="formatting">Printing and formatting</h2>
				<p>
					A unit receives <code>to_str()</code> automatically. It prints the type name and the fields in declaration
					order, which makes logs readable without hand-written formatting. Interpolation uses the same output.
				</p>
				<CodeBlock
					code={`unit Point(f64 x, f64 y)

fun main {
	Point a(1.0, 2.0)
	println(a)                 // Point(x=1, y=2)
	println(f"p = \${a}")      // p = Point(x=1, y=2)
	println(a.to_debug())      // Point(x=1, y=2)
}`}
				/>
				<p>
					<code>to_str()</code> leaves top-level strings and characters unquoted, while <code>to_debug()</code>{" "}
					quotes them. Inside fields, lists, tuples and dictionaries nested strings are always quoted.
				</p>

				<h2 id="identity">Equality and identity</h2>
				<p>
					<code>==</code> compares the fields. <code>===</code> compares identity: it is true only for the same value,
					so a copy is equal but not identical. The distinction becomes visible as soon as a unit is copied,
					passed to a function or stored next to its original.
				</p>
				<CodeBlock
					code={`unit Point(f64 x, f64 y)

fun main {
	Point a(1.0, 2.0)
	Point b = a
	println(a == b)    // true
	println(a === b)   // false
}`}
				/>
				<p>
					<code>unit!</code> keeps structural equality and patterns while making the value immutable, so equality and
					identity behave the same way for the frozen form.
				</p>
			</>
		),
	},
	{
		slug: "patterns",
		title: "Pattern matching",
		eyebrow: "Language",
		description: "match, guards, ranges, list, tuple and structural patterns — with coverage checks at compile time.",
		toc: [
			{ id: "match", label: "match" },
			{ id: "guards", label: "Guards" },
			{ id: "types", label: "Types and unions" },
			{ id: "ranges", label: "Ranges" },
			{ id: "or", label: "Or-patterns" },
			{ id: "lists", label: "List patterns" },
			{ id: "tuples", label: "Tuple patterns" },
			{ id: "structural", label: "Structural patterns" },
			{ id: "results", label: "Results and options" },
			{ id: "coverage", label: "Coverage" },
		],
		body: (
			<>
				<h2 id="match">match</h2>
				<p>
					<code>match</code> evaluates branches top to bottom and returns the value of the first match. Separate
					branches with newlines, or with <code>;</code> for a one-line match.
				</p>
				<CodeBlock
					code={`match code {
	200 => "OK"
	404 => "Not found"
	_ => "Other"
}

match x { 1 => "one"; 2 => "two"; _ => "other" }`}
				/>
				<p>
					<code>_</code> is the catch-all pattern. A match that does not cover every value produces warning{" "}
					<code>KRN2110</code> and panics with <code>MatchFail</code> if it ever meets one.
				</p>

				<h2 id="guards">Guards</h2>
				<p>
					<code>if</code> after a pattern is a guard: the branch is taken only when the condition holds, and a
					guarded branch never counts as exhaustive.
				</p>
				<CodeBlock
					code={`match score {
	n if n >= 90 => "A"
	n if n >= 75 => "B"
	_ => "C"
}`}
				/>
				<p>
					A <code>match</code> without a subject is a chain of conditions:
				</p>
				<CodeBlock
					code={`match {
	x > 0 => "positive"
	x < 0 => "negative"
	_ => "zero"
}`}
				/>

				<h2 id="types">Types and unions</h2>
				<CodeBlock
					code={`type Id = [str, i32]

match id {
	str s => s
	i32 n => n.to_str()
}`}
				/>
				<p>
					Type patterns bind the value with the narrowed type. A <code>_</code> branch is required unless the union
					or nullable type is completely covered.
				</p>

				<h2 id="ranges">Ranges</h2>
				<p>
					Integer and <code>char</code> ranges are inclusive with <code>..=</code> and half-open with{" "}
					<code>..</code>. Ranges never make a match exhaustive on their own.
				</p>
				<CodeBlock
					code={`match letter {
	'a'..='z' => "lowercase"
	'A'..='Z' => "uppercase"
	_ => "other"
}

match n {
	1..=5 => "small"
	_ => "large"
}`}
				/>

				<h2 id="or">Or-patterns</h2>
				<p>
					Alternatives are separated by <code>|</code>. Every alternative must bind the same names with the same
					types.
				</p>
				<CodeBlock
					code={`match status {
	200 | 201 | 204 => "success"
	400 | 404 => "client error"
	_ => "other"
}`}
				/>

				<h2 id="lists">List patterns</h2>
				<p>
					A list pattern matches <code>list</code> and <code>array</code> values of a compatible length. One rest
					pattern (<code>..</code> or <code>..name</code>) may appear anywhere.
				</p>
				<CodeBlock
					code={`match parts {
	[] => "empty"
	[first, ..rest] => f"first = \${first}, rest = \${rest.len}"
	_ => "other"
}`}
				/>
				<p>
					<code>..name</code> binds a copy of the remaining elements; <code>..</code> ignores them. List patterns
					never make a match exhaustive on their own, so the <code>_</code> branch stays even when the lengths look
					covered.
				</p>

				<h2 id="tuples">Tuple patterns</h2>
				<CodeBlock
					code={`match pair {
	(0, var y) => f"y = \${y}"
	(var x, var y) => f"x = \${x}"
}`}
				/>
				<p>
					A tuple pattern of only bindings and <code>_</code> covers the whole type and acts as an unconditional
					branch.
				</p>

				<h2 id="structural">Structural patterns</h2>
				<p>
					Unit fields can be matched by name, with <code>..</code> ignoring the remaining fields. The same patterns
					work on the right side of <code>is</code>.
				</p>
				<CodeBlock
					code={`match point {
	Point(x: 0.0, y: var y) => f"on the y axis at \${y}"
	Point(var x, var y) => f"at \${x}, \${y}"
	_ => "no match"
}

if value is Point(x: var x, y: var y) {
	println(f"point at \${x}, \${y}")
}`}
				/>
				<p>
					A unit pattern does not count as exhaustive by itself, so add <code>_</code> unless the subject is a
					fully covered union.
				</p>

				<h2 id="results">Results and options</h2>
				<p>
					<code>result&lt;T, E&gt;</code> is an ordinary union of <code>Ok&lt;T&gt;</code> and{" "}
					<code>Err&lt;E&gt;</code>, so a result is matched like any other value and the compiler checks that both
					sides are handled. A nullable <code>T?</code> is covered by a <code>nil</code> branch plus a type branch.
				</p>
				<CodeBlock
					code={`fun parse(i32 n) -> result<i32, str> {
	if n < 0 { ret Err("negative") }
	Ok(n * 2)
}

match parse(-1) {
	Ok(value) => println(f"value = \${value}")
	Err(reason) => println(f"error = \${reason}")
}

str? nickname = nil
match nickname {
	nil => println("anonymous")
	str name => println(name)
}`}
				/>
				<p>
					Because the subject is fully covered, neither match needs a <code>_</code> branch. A union with only some
					variants handled, or a single unit or list pattern, still requires one.
				</p>

				<h2 id="coverage">Coverage</h2>
				<p>
					The compiler checks that a match with a subject covers every value and reports unreachable branches.
					Warnings never change branch order.
				</p>
				<ul>
					<li>
						<code>KRN2110</code> — the match may miss a value.
					</li>
					<li>
						<code>KRN2111</code> — this branch is unreachable.
					</li>
					<li>
						<code>KRN2112</code> — the pattern type is incompatible with the subject.
					</li>
					<li>
						<code>KRN2113</code> — malformed structural or list pattern.
					</li>
					<li>
						<code>KRN2115</code> — or-pattern alternatives bind different names or types.
					</li>
				</ul>
			</>
		),
	},
	{
		slug: "async",
		title: "Async and errors",
		eyebrow: "Language",
		description: "Tasks, await, result and panic: asynchronous code without hidden control flow.",
		toc: [
			{ id: "tasks", label: "Tasks" },
			{ id: "await", label: "await" },
			{ id: "combinators", label: "Combinators" },
			{ id: "cancellation", label: "Cancellation" },
			{ id: "channels", label: "Channels and pipes" },
			{ id: "main", label: "Async main" },
			{ id: "result", label: "result" },
			{ id: "panic", label: "panic and never" },
			{ id: "dropped", label: "Dropped results" },
		],
		body: (
			<>
				<h2 id="tasks">Tasks</h2>
				<p>
					<code>async fun</code> declares a function whose outside type is <code>task&lt;T&gt;</code>. Calling it
					starts the body in its own state until the first <code>await</code> and returns immediately.
				</p>
				<CodeBlock
					code={`async fun load(i32 id) -> str {
	// I/O here
	f"user #\${id}"
}`}
				/>

				<h2 id="await">await</h2>
				<p>
					<code>await</code> is allowed only inside an async function, requires a <code>task&lt;T&gt;</code>, and
					yields <code>T</code>. Awaiting a task that is already finished returns at once; otherwise the scheduler
					resumes the state.
				</p>
				<CodeBlock
					code={`async fun main {
	str name = await load(7)
	println(name)
}`}
				/>
				<p>
					Sequential awaits run in order. A panic inside an async body surfaces when the task is awaited, and{" "}
					<code>async loop</code> iterates <code>async_iter&lt;T&gt;</code>. Combinators such as{" "}
					<code>all</code>, <code>race</code>, <code>timeout</code> and <code>retry</code> live in{" "}
					<code>kern.tasks</code>.
				</p>

				<h2 id="combinators">Combinators</h2>
				<p>
					<code>kern.tasks</code> supplies the usual ways to combine tasks. <code>all</code> waits for every task
					and returns the results in order, <code>any</code> returns the first success, <code>race</code> the first
					completion, <code>settled</code> the outcomes of all, and <code>select</code> the first finished among
					several. <code>timeout</code> and <code>retry</code> wrap a task factory.
				</p>
				<CodeBlock
					code={`use kern.tasks[tasks]

async fun work(i32 ms, i32 value) -> i32 {
	await delay(ms)
	value
}

async fun main {
	println(await tasks.all([work(10, 1), work(5, 2)]))   // [1, 2]
	match await tasks.timeout(work(500, 9), 10) {
		Ok(value) => println(f"value = \${value}")
		Err(reason) => println(f"timeout: \${reason}")
	}
}`}
				/>
				<p>
					A timeout surfaces as <code>Err</code>, so the caller decides whether to retry, report or ignore.{" "}
					<code>tasks.run</code> starts a task without awaiting it.
				</p>

				<h2 id="cancellation">Cancellation</h2>
				<p>
					A <code>cancel_token</code> is passed explicitly into a task. <code>check()</code> stops the task if
					cancellation was requested, <code>delay(ms)</code> waits cooperatively, and <code>cancel_after(ms)</code>{" "}
					cancels on a timer. Nothing is cancelled behind the program's back.
				</p>
				<CodeBlock
					code={`use kern.tasks[cancel_token]

async fun ticker(cancel_token tok) {
	loop {
		tok.check()
		await tok.delay(10)
	}
}

async fun main {
	var tok = cancel_token()
	var t = ticker(tok)
	tok.cancel_after(20)
	await delay(60)
	println(f"cancelled = \${tok.cancelled}, failed = \${t.failed}")
}`}
				/>
				<p>
					<code>tok.cancelled</code> reports the request; <code>t.failed</code> reports that the task ended
					abnormally, and cancellation counts as a failure. A parent can therefore await a task and inspect the
					outcome without exceptions.
				</p>

				<h2 id="channels">Channels and pipes</h2>
				<p>
					<code>channel&lt;T&gt;</code>, <code>pipe&lt;T&gt;</code> and <code>shared&lt;T&gt;</code> move values or
					share state between tasks. A pipe has a capacity, <code>send</code> blocks when it is full, and{" "}
					<code>close()</code> ends the stream so consumers finish.
				</p>
				<CodeBlock
					code={`use kern.tasks[tasks, pipe]
use kern.pipes[pipe_stream]

async fun main {
	var p = pipe<i32>(2)
	_ = tasks.run(async fun {
		loop i32 i in 0..3 await p.send(i)
		p.close()
	})
	async loop var x in pipe_stream(p)
		println(x)              // 0, 1, 2
}`}
				/>
				<p>
					<code>async loop</code> consumes an <code>async_iter&lt;T&gt;</code>; <code>pipe_stream</code> adapts a
					pipe to one. <code>shared&lt;T&gt;</code> holds a value behind a lock, and <code>event&lt;T&gt;</code>{" "}
					notifies subscribers.
				</p>

				<h2 id="main">Async main</h2>
				<p>
					<code>main</code> may be synchronous or async, with no parameters or a single{" "}
					<code>list&lt;str&gt;</code> of command-line arguments. For an async main the CLI waits for the task.
				</p>
				<CodeBlock
					code={`async fun main(list<str> args) {
	println(f"args = \${args.len}")
}`}
				/>

				<h2 id="result">result</h2>
				<p>
					Expected failures use <code>result&lt;T, E&gt;</code>, a union of the built-in variants{" "}
					<code>Ok&lt;T&gt;</code> and <code>Err&lt;E&gt;</code>. There are no exceptions and no{" "}
					<code>try/catch</code>.
				</p>
				<CodeBlock
					code={`fun checked_div(i32 a, i32 b) -> result<i32, str> {
	if b == 0 {
		ret Err("division by zero")
	}
	Ok(a / b)
}

match checked_div(10, 0) {
	Ok(value) => println(f"value = \${value}")
	Err(reason) => println(f"error: \${reason}")
}`}
				/>
				<p>
					<code>Ok</code> and <code>Err</code> are ordinary constructors and patterns. Labelled arguments{" "}
					<code>result&lt;T[ok], E[error]&gt;</code> restrict a result to types that inherit the <code>ok</code> or{" "}
					<code>error</code> marker.
				</p>

				<h2 id="panic">panic and never</h2>
				<p>
					<code>panic(message)</code> aborts the program and has type <code>never</code>, so it can stand in for
					any value.
				</p>
				<CodeBlock
					code={`fun must_div(i32 a, i32 b) -> i32 {
	match checked_div(a, b) {
		Ok(value) => value
		Err(reason) => panic(reason)
	}
}`}
				/>
				<p>
					<code>never</code> covers <code>panic</code>, <code>exit</code>, <code>ret</code>, <code>stop</code> and{" "}
					<code>next</code>; code after such an expression is reported as unreachable.
				</p>

				<h2 id="dropped">Dropped results</h2>
				<p>
					A <code>result</code> or <code>task</code> used as a statement produces warning <code>KRN2305</code>:
					forgetting to handle it is almost always a bug.
				</p>
				<CodeBlock
					code={`checked_div(10, 2)       // warning KRN2305
_ = checked_div(10, 2)   // explicit discard`}
				/>
				<Alert variant="warning" title="Handle or discard explicitly">
					Use <code>_ =</code> when the value is intentionally ignored, or return, assign or pass it on. The
					warning disappears as soon as the value is used.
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
			{ id: "theming", label: "Theming" },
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

				<h2 id="theming">Theming</h2>
				<p>
					Restyling the site means editing tokens, not components. Change <code>--brand</code> in{" "}
					<code>:root</code> for the light theme and again in <code>.dark</code> for the dark one; every{" "}
					<code>bg-brand</code>, <code>text-brand</code> and <code>border-brand</code> utility follows.
				</p>
				<CodeBlock
					filename="src/styles/index.css"
					code={`:root {
\t--brand: #0fa968;
\t--brand-soft: #e4f7ee;
}

.dark {
\t--brand: #3ecf8e;
\t--brand-soft: #0c2a1c;
}`}
				/>
				<p>
					To add a token, declare it in both palettes and map it in <code>@theme inline</code> so Tailwind can see
					it:
				</p>
				<CodeBlock
					filename="src/styles/index.css"
					code={`:root { --ocean: #0284c7; }
.dark { --ocean: #38bdf8; }

@theme inline {
\t--color-ocean: var(--ocean);
}`}
				/>
				<p>
					After that <code>text-ocean</code>, <code>bg-ocean/10</code> and <code>ring-ocean</code> exist. Derived
					surfaces use <code>color-mix(in oklab, …)</code>, so a new accent blends correctly in both themes.
				</p>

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
	{
		slug: "stdlib",
		title: "Standard library",
		eyebrow: "Reference",
		description: "Built-in types, kern.* modules and the libraries that ship with the toolchain.",
		toc: [
			{ id: "layers", label: "Two layers" },
			{ id: "imports", label: "Importing" },
			{ id: "permissions", label: "Permissions" },
			{ id: "core", label: "Core types" },
			{ id: "results", label: "Results and errors" },
			{ id: "data", label: "Data and text" },
			{ id: "system", label: "System" },
			{ id: "async", label: "Tasks and concurrency" },
			{ id: "numbers", label: "Numbers and media" },
			{ id: "tooling", label: "Tooling" },
			{ id: "libraries", label: "Bundled libraries" },
			{ id: "compile-time", label: "Compile-time calls" },
		],
		body: (
			<>
				<h2 id="layers">Two layers</h2>
				<p>
					The standard library has two layers. Built-in types — <code>list</code>, <code>array</code>,{" "}
					<code>dict</code>, <code>str</code>, <code>datetime</code>, <code>task&lt;T&gt;</code> and friends — are
					implemented by the VM and need no import. Most additional functionality lives in <code>kern.*</code>{" "}
					modules imported with <code>use</code>; a few global types such as <code>file</code>, <code>http</code>,{" "}
					<code>bitmap</code> and <code>cache</code> are used directly.
				</p>
				<p>
					A few modules (<code>kern.units</code>, <code>kern.parse</code>, <code>kern.csv</code>) are ordinary Kern
					source shipped with the toolchain, so they can be read and stepped through like your own code. The
					generated <code>docs/api/Kern.Runtime.md</code> in the repository lists every signature, overload and
					required permission.
				</p>

				<h2 id="imports">Importing</h2>
				<p>
					A wildcard import brings a whole module into scope; a bracketed list imports named exports only, which
					keeps collisions out of the way:
				</p>
				<CodeBlock
					code={`use kern.text.*
use kern.text[parse_i32, slug]
use kern.units.*`}
				/>
				<p>
					Modules that touch the outside world are guarded by capabilities. The next section explains how they are
					declared and enforced.
				</p>
				<Alert variant="info" title="CLR imports are a separate layer">
					<code>use dotnet</code> binds CLR types from referenced assemblies. It is explicit interop, not part of
					the Kern standard library, and the available members depend on the assembly.
				</Alert>

				<h2 id="permissions">Permissions</h2>
				<p>
					I/O modules declare the capability they need, and the VM checks it at every call. A denied call panics at
					the call site before the function body runs, so a program cannot work around a restriction by catching an
					error — there is no error to catch.
				</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc run --deny net,fs.write .
kernc run --deny fs.write src/main.kern`}
				/>
				<ul>
					<li>
						<code>net</code> covers sockets, HTTP clients and servers and host name lookups.
					</li>
					<li>
						<code>fs.read</code> and <code>fs.write</code> separate reading from modifying the file system. Both
						accept a scope: <code>fs.write("data/")</code> allows writes under that directory only.
					</li>
					<li>
						<code>process</code>, <code>db</code> and <code>env</code> gate process control, database access and
						environment variables.
					</li>
					<li>
						Capabilities are attached to native calls, so <code>kern.file</code>, <code>kern.io</code> and{" "}
						<code>kern.http</code> are all covered by the same policy.
					</li>
					<li>
						Linking a bundled library does not grant capabilities by itself: the same checks apply to library
						code.
					</li>
				</ul>
				<Alert variant="warning" title="Deny lists are explicit">
					Capabilities are checked at runtime, not statically. A program that never calls a restricted module runs
					unchanged under <code>--deny</code>.
				</Alert>

				<h2 id="core">Core types</h2>
				<p>The core covers collections, text, time and the primitives of asynchronous code:</p>
				<ul>
					<li>
						<strong>Collections:</strong> <code>list&lt;T&gt;</code>, <code>array&lt;T&gt;</code>,{" "}
						<code>dict&lt;K, V&gt;</code>, <code>set&lt;T&gt;</code>, <code>queue&lt;T&gt;</code>,{" "}
						<code>stack&lt;T&gt;</code>, <code>bitset</code>.
					</li>
					<li>
						<strong>Views and streams:</strong> <code>seq&lt;T&gt;</code> (lazy, produced by <code>yield</code>),{" "}
						<code>span&lt;T&gt;</code> (a stack-only view), and the <code>iter&lt;T&gt;</code> /{" "}
						<code>async_iter&lt;T&gt;</code> protocols.
					</li>
					<li>
						<strong>Text:</strong> <code>str</code> and <code>char</code>, with indexing, slicing,{" "}
						<code>upper()</code> / <code>lower()</code>, <code>split</code>, <code>join</code>,{" "}
						<code>pad_left</code> / <code>pad_right</code> and interpolation.
					</li>
					<li>
						<strong>Time:</strong> <code>datetime</code>, <code>duration</code>, <code>local_date</code> and{" "}
						<code>local_time</code>.
					</li>
					<li>
						<strong>Numbers:</strong> fixed-width integers and floats, <code>bigint</code>, <code>decimal</code>,{" "}
						<code>rational</code>, <code>complex</code>, <code>vec2</code> / <code>vec3</code> / <code>vec4</code>.
					</li>
					<li>
						<strong>Async:</strong> <code>task&lt;T&gt;</code>, <code>channel&lt;T&gt;</code>,{" "}
						<code>shared&lt;T&gt;</code>, <code>event&lt;T&gt;</code>, <code>lazy&lt;T&gt;</code>.
					</li>
					<li>
						<strong>Reflection:</strong> <code>type</code>, <code>field_info</code>, <code>property_info</code>,{" "}
						<code>method_info</code>, plus the <code>typeof</code> and <code>nameof</code> intrinsics.
					</li>
				</ul>
				<CodeBlock
					code={`fun main {
	list<str> names = ["ada", "lin", "grace"]
	dict<str, i32> scores = <str: i32>["ada": 10, "lin": 7]
	println(names[-1])                 // grace
	println(names[0..2])               // ["ada", "lin"]
	println(scores.get_or("lin", 0))   // 7
	println("lin" in scores)           // true
	println(names.map(fun(str s) -> str s.upper()))
}`}
				/>

				<h2 id="results">Results and errors</h2>
				<p>
					The library does not throw. Operations that can fail return <code>result&lt;T, E&gt;</code>, a union of{" "}
					<code>Ok&lt;T&gt;</code> and <code>Err&lt;E&gt;</code>. The caller matches both sides, so an ignored
					failure does not slip through:
				</p>
				<CodeBlock
					code={`fun main {
	var entries = match file.list_dir(".") {
		Ok(items) => items
		Err(reason) => panic(reason)
	}
	println(entries.len)
}`}
				/>
				<ul>
					<li>
						<strong><code>Ok</code> and <code>Err</code></strong> are ordinary constructors; they carry{" "}
						<code>value</code> and <code>error</code> fields and work in patterns and type patterns.
					</li>
					<li>
						<strong>Propagate or handle.</strong> Return the result unchanged, match it, or store it for the caller
						— there is no implicit unwrapping.
					</li>
					<li>
						<strong>Discard explicitly.</strong> Using a result as a statement warns (<code>KRN2305</code>);{" "}
						<code>_ = expr</code> states that the outcome is intentionally ignored.
					</li>
					<li>
						<strong>Panic is for bugs.</strong> <code>panic(message)</code> aborts with exit code 1; it is not a
						substitute for returning an error.
					</li>
				</ul>

				<h2 id="data">Data and text</h2>
				<p>
					Serialisation, parsing and string work share one namespace family, so a program can read JSON, query it
					and render Markdown without extra dependencies:
				</p>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Module</th>
								<th>What it covers</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>
									<code>kern.json</code>
								</td>
								<td>
									JSON to and from Kern values, JSONPath queries, RFC 6902 patches and JSON Schema checks.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.yaml</code>
								</td>
								<td>YAML mappings, sequences, scalars, anchors, tags and multi-document streams.</td>
							</tr>
							<tr>
								<td>
									<code>kern.toml</code>
								</td>
								<td>TOML tables, arrays of tables, inline tables, dates and times.</td>
							</tr>
							<tr>
								<td>
									<code>kern.ini</code>
								</td>
								<td>
									INI sections and <code>key = value</code> pairs with <code>;</code> and <code>#</code> comments.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.xml</code>
								</td>
								<td>Parse and build XML documents.</td>
							</tr>
							<tr>
								<td>
									<code>kern.csv</code>
								</td>
								<td>Rows, header-based dictionaries, quoting and serialisation.</td>
							</tr>
							<tr>
								<td>
									<code>kern.regex</code>
								</td>
								<td>
									<code>regex</code> and <code>try_new</code>; the latter reports a bad pattern as <code>nil</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.markdown</code>
								</td>
								<td>
									Markdown documents with <code>block_count</code>, <code>to_html()</code> and <code>to_text()</code>;
									tables and task lists included.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.text</code>
								</td>
								<td>
									Fuzzy distance, slug, transliteration, Unicode normalisation, Markdown to HTML,{" "}
									<code>{"{{key}}"}</code> templates and HTML escaping.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.diff</code>
								</td>
								<td>
									Line diffs with <code>unified()</code>, and object diffs by field and index.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.ansi</code>
								</td>
								<td>SGR colours and styles, <code>strip()</code> and support detection.</td>
							</tr>
						</tbody>
					</table>
				</div>
				<CodeBlock
					code={`use kern.json.*

unit User(str name, i32 age)

fun main {
	User user("ada", 36)
	str text = json.to_str(user)
	println(text)
	match json.from_str<User>(text) {
		Ok(parsed) => println(parsed.name)
		Err(reason) => println(reason)
	}
	println(json.to_str_pretty(user))
}`}
				/>

				<h2 id="system">System</h2>
				<p>
					File access, processes and the network return <code>result</code> values instead of throwing; permissions
					are checked per call.
				</p>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Module</th>
								<th>What it covers</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>
									<code>kern.file</code>
								</td>
								<td>
									File system operations returning <code>result&lt;T, str&gt;</code>; <code>exists</code> is a plain{" "}
									<code>bool</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.path</code>
								</td>
								<td>Path manipulation that does not depend on the host separator.</td>
							</tr>
							<tr>
								<td>
									<code>kern.io</code>
								</td>
								<td>Streams, readers, writers and console input and output.</td>
							</tr>
							<tr>
								<td>
									<code>kern.env</code>
								</td>
								<td>
									Environment variables, <code>env.os</code> and <code>env.cwd</code>; <code>env.get</code> returns{" "}
									<code>str?</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.process</code>
								</td>
								<td>
									Run processes, capture output and spawn handles; a non-zero exit code is data, not an error.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.net</code>
								</td>
								<td>
									TCP sockets and host name lookup; HTTP lives in <code>kern.http</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.http</code>
								</td>
								<td>
									HTTP server and client; client calls return <code>Err</code> for non-2xx responses.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.time</code>
								</td>
								<td>
									Clocks, <code>measure()</code> and the time types.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.random</code>
								</td>
								<td>
									Seeded <code>rng</code>; not suitable for cryptography.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.uuid</code>
								</td>
								<td>UUID version 4.</td>
							</tr>
							<tr>
								<td>
									<code>kern.log</code>
								</td>
								<td>
									Process-wide logger writing to stderr at <code>info</code> and above.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.config</code>
								</td>
								<td>Configuration objects, typed snapshots and reload-on-change.</td>
							</tr>
						</tbody>
					</table>
				</div>

				<h2 id="async">Tasks and concurrency</h2>
				<p>
					<code>async fun</code> returns <code>task&lt;T&gt;</code>; the modules below supply the scheduling,
					synchronisation and iteration around it.
				</p>
				<ul>
					<li>
						<code>kern.tasks</code> — <code>all</code>, <code>any</code>, <code>race</code>,{" "}
						<code>settled</code>, <code>select</code>, <code>timeout</code>, <code>delay</code>,{" "}
						<code>run</code>, <code>retry</code>, <code>with_cancel</code>.
					</li>
					<li>
						<code>kern.threading</code> — <code>thread</code>, <code>worker</code>, <code>mutex</code>,{" "}
						<code>amutex</code>, <code>rw_lock</code>, <code>semaphore</code>, <code>atomic</code> and
						concurrent collections.
					</li>
					<li>
						<code>kern.parallel</code> — <code>map</code>, <code>each</code>, <code>for_range</code>,{" "}
						<code>reduce</code> and a worker <code>pool</code>.
					</li>
					<li>
						<code>kern.schedule</code> — <code>every</code>, <code>daily</code> and <code>cron</code> jobs with
						<code>pause</code>, <code>resume</code>, <code>cancel</code> and <code>wait</code>; times are UTC.
					</li>
					<li>
						Types: <code>channel&lt;T&gt;</code>, <code>pipe&lt;T&gt;</code>, <code>shared&lt;T&gt;</code> and{" "}
						<code>event&lt;T&gt;</code>.
					</li>
				</ul>

				<h2 id="numbers">Numbers and media</h2>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Module</th>
								<th>What it covers</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>
									<code>kern.math</code>
								</td>
								<td>Scalar math: absolute values, trigonometry, powers and rounding.</td>
							</tr>
							<tr>
								<td>
									<code>kern.num</code>
								</td>
								<td>
									Matrices and linear algebra (<code>solve</code>, <code>det</code>, <code>inverse</code>,{" "}
									<code>rank</code>, QR, eigen), FFT and <code>complex</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.numerics</code>
								</td>
								<td>
									Factories for <code>decimal</code> and <code>bigint</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.color</code>
								</td>
								<td>
									<code>rgba_color</code> from hex, RGB, HSL, HSV or OKLCH; alpha, lighten, mix, gradient,
									luminance and contrast.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.image</code>
								</td>
								<td>
									<code>bitmap</code> operations: resize, thumbnail, crop, flip, rotate, grayscale, blur, rect,
									text, open and save.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.units</code>
								</td>
								<td>
									Typed quantities: distance, speed, mass, duration, data size, temperature, area, volume,
									pressure, energy, power, frequency, percent and dp/sp.
								</td>
							</tr>
						</tbody>
					</table>
				</div>
				<CodeBlock
					code={`use kern.units.*

fun route() -> distance 50.km + 1.5.km

fun main {
	var minutes_on_road = 30
	var average = route() / minutes_on_road.minutes
	println(average.kmh)            // 103
	println((90.kmh * 2.hours).km)  // 180
	println(1.5.gib.mib)            // 1536
}`}
				/>

				<h2 id="tooling">Tooling</h2>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Module</th>
								<th>What it covers</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>
									<code>kern.validation</code>
								</td>
								<td>
									<code>validate(value)</code> with rules on fields: <code>required</code>,{" "}
									<code>not_empty</code>, <code>length</code>, <code>range</code>, <code>positive</code>,{" "}
									<code>negative</code>, <code>email</code>, <code>url</code>, <code>one_of</code> and{" "}
									<code>pattern</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.cache</code>
								</td>
								<td>
									Bounded <code>cache&lt;K, V&gt;</code> with a required capacity, optional <code>ttl</code>, LRU or
									LFU eviction, <code>get_or</code> and <code>get_or_add</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.security</code>
								</td>
								<td>
									SHA-2, SHA-3, BLAKE2b, BLAKE3, HMAC, AES-GCM, ChaCha20-Poly1305, RSA, Ed25519, JWT, TOTP,
									PBKDF2, Argon2id, bcrypt and <code>secret&lt;str&gt;</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.crypto</code>
								</td>
								<td>
									Hashes, HMAC, Base64, hex, PBKDF2 and <code>hash_password</code> / <code>verify_password</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.auth</code>
								</td>
								<td>TOTP and HOTP codes (RFC 6238 and 4226) and Base32 secrets.</td>
							</tr>
							<tr>
								<td>
									<code>kern.test</code>
								</td>
								<td>
									<code>assert</code>, <code>assert_eq</code>, <code>assert_near</code> and benchmarks for{" "}
									<code>#[test]</code> functions.
								</td>
							</tr>
							<tr>
								<td>
									<code>kern.cli</code>
								</td>
								<td>Argument parser and parsed values.</td>
							</tr>
							<tr>
								<td>Reflection</td>
								<td>
									<code>typeof</code>, <code>nameof</code>, <code>field_names</code>,{" "}
									<code>property_names</code>, <code>method_names</code>, <code>parent_names</code>,{" "}
									<code>attribute_names</code>.
								</td>
							</tr>
						</tbody>
					</table>
				</div>
				<CodeBlock
					code={`use kern.validation.*
use kern.units.*
use kern.cache.*

unit account(#[email] str email, #[range(18, 120)] i32 age)

fun main {
	var users = cache<i32, account>(capacity: 20, ttl: 5.minutes)
	var person = account("bad", 10)
	var report = validate(person)
	if report.is_valid {
		users.set(1, person)
	}
	loop var error in report.errors {
		println(f"\${error.field} — \${error.message}")
	}
}`}
				/>

				<h2 id="libraries">Bundled libraries</h2>
				<p>
					Five larger libraries ship in the repository but are built and linked separately. Build them once with{" "}
					<code>dotnet build libs/Kern.Libs.slnx</code>, then add the ones a target needs with{" "}
					<code>t.lib("kern.db")</code> in <code>build.kern</code>. Discovery also checks{" "}
					<code>libs/</code> next to the project, <code>~/.kern/libs</code> and <code>KERN_LIBS</code>. Using a
					module that is not linked is compile error <code>KRN1101</code>.
				</p>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Library</th>
								<th>Modules</th>
								<th>Purpose</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>Kern.Lib.Backend</td>
								<td>
									<code>kern.backend</code>
								</td>
								<td>HTTP services, middleware, JWT, WebSocket and SSE, OpenAPI.</td>
							</tr>
							<tr>
								<td>Kern.Lib.Db</td>
								<td>
									<code>kern.db</code>
								</td>
								<td>ORM and SQLite, PostgreSQL and MySQL providers.</td>
							</tr>
							<tr>
								<td>Kern.Lib.Di</td>
								<td>
									<code>kern.di</code>
								</td>
								<td>Dependency injection container.</td>
							</tr>
							<tr>
								<td>Kern.Lib.Ffi</td>
								<td>
									<code>kern.ffi</code>
								</td>
								<td>Call C and C++ DLLs.</td>
							</tr>
							<tr>
								<td>Kern.Lib.Transpile</td>
								<td>
									<code>kern.transpile</code>
								</td>
								<td>Translate Kern to C# or Kotlin.</td>
							</tr>
						</tbody>
					</table>
				</div>
				<p>
					Modules implemented inside the runtime — <code>kern.security</code>, <code>kern.text</code>,{" "}
					<code>kern.parse</code>, <code>kern.num</code> and the rest of this page — need no linking.
				</p>

				<h2 id="compile-time">Compile-time calls</h2>
				<p>
					At <code>-O1</code> and <code>-O2</code> the compiler evaluates direct calls to top-level functions with
					constant arguments. Primitives, locals, conditions, loops and recursion are supported, and the result
					replaces the call in the emitted bytecode.
				</p>
				<CodeBlock
					code={`fun factorial(i32 n) -> i32 {
	if n <= 1 { ret 1 }
	n * factorial(n - 1)
}

fun main -> i32 factorial(5)`}
				/>
				<p>
					A single call is limited to 10 000 instructions and 64 levels of nesting. Anything the evaluator cannot
					prove — native calls, external state, an unsupported operation — is left to the VM. <code>-O0</code>,
					debug sessions and <code>run --profile</code> default to keeping calls, though an explicit optimisation
					flag still wins.
				</p>
				<p>
					Build the file and inspect the result with <code>kernc dis</code>; the CLI page shows the command.
				</p>

				<div className="mt-6 grid gap-3 sm:grid-cols-2">
					<CardLink to="/docs/cli" title="CLI" description="Run, test, build and inspect programs with kernc." icon={<Terminal className="size-4" />} />
					<CardLink to="/docs/async" title="Async and errors" description="Tasks, await, result and panic without hidden control flow." icon={<Zap className="size-4" />} />
				</div>
			</>
		),
	},
	{
		slug: "cli",
		title: "CLI",
		eyebrow: "Reference",
		description: "kernc: scaffold, run, test, build, publish and inspect Kern programs.",
		toc: [
			{ id: "overview", label: "Overview" },
			{ id: "quickstart", label: "Quick start" },
			{ id: "commands", label: "Commands" },
			{ id: "commands-run", label: "Run and check", level: 3 },
			{ id: "commands-build", label: "Build and publish", level: 3 },
			{ id: "commands-project", label: "Project and sources", level: 3 },
			{ id: "commands-tools", label: "Debug and tools", level: 3 },
			{ id: "discovery", label: "Project discovery" },
			{ id: "options", label: "Compiler options" },
			{ id: "profiles", label: "Profiles and environment" },
			{ id: "running", label: "Running and arguments" },
			{ id: "tests", label: "Tests" },
			{ id: "outputs", label: "Build outputs" },
			{ id: "exit-codes", label: "Exit codes" },
			{ id: "tools", label: "Tools" },
			{ id: "debugging", label: "Debugging" },
		],
		body: (
			<>
				<h2 id="overview">Overview</h2>
				<p>
					One executable drives the whole toolchain: <code>kernc</code>. Commands that compile or run code take a
					path to a <code>.kern</code> file or to a project folder; a project may contain a <code>build.kern</code>{" "}
					script, otherwise the CLI follows conventions (<code>src/</code> or the root).
				</p>
				<p>
					<code>kernc help</code> prints the command list, and <code>kernc help run</code> or{" "}
					<code>kernc run --help</code> prints the details of one command.
				</p>

				<h2 id="quickstart">Quick start</h2>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc new app hello
cd hello
kernc run .
kernc test .`}
				/>
				<p>
					<code>new</code> writes <code>src/main.kern</code> and a <code>build.kern</code>; the folder must be new or
					empty. <code>run</code> and <code>test</code> accept either the folder or a single file.
				</p>

				<h2 id="commands">Commands</h2>
				<h3 id="commands-run">Run and check</h3>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Command</th>
								<th>What it does</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>
									<code>new &lt;app|lib|service&gt; &lt;folder&gt;</code>
								</td>
								<td>Scaffold a project with <code>build.kern</code>; <code>app</code>, <code>lib</code> and{" "}
									<code>service</code> templates.</td>
							</tr>
							<tr>
								<td>
									<code>run [options] &lt;path&gt; [args…]</code>
								</td>
								<td>Compile and execute <code>main</code>.</td>
							</tr>
							<tr>
								<td>
									<code>check [options] &lt;path&gt;</code>
								</td>
								<td>Check a file or every target without writing bytecode.</td>
							</tr>
							<tr>
								<td>
									<code>test [options] &lt;path&gt;</code>
								</td>
								<td>Run <code>#[test]</code> functions and methods.</td>
							</tr>
							<tr>
								<td>
									<code>repl</code>
								</td>
								<td>
									Interactive console with <code>:help</code>, <code>:cancel</code> and <code>:quit</code>.
								</td>
							</tr>
						</tbody>
					</table>
				</div>

				<h3 id="commands-build">Build and publish</h3>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Command</th>
								<th>What it does</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>
									<code>build [options] &lt;path&gt;</code>
								</td>
								<td>
									Compile to <code>.kbc</code>, or to a standalone executable with <code>--native</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>wasm [--target wasi|browser] [-o path] &lt;source&gt;</code>
								</td>
								<td>Build a WebAssembly component or a browser site.</td>
							</tr>
							<tr>
								<td>
									<code>dll &lt;folder&gt;</code>
								</td>
								<td>Build a library target into <code>out/&lt;name&gt;.kbc</code>.</td>
							</tr>
							<tr>
								<td>
									<code>exe &lt;folder&gt;</code>
								</td>
								<td>Build the host and <code>program.kbc</code>.</td>
							</tr>
							<tr>
								<td>
									<code>dist &lt;folder&gt; [--native]</code>
								</td>
								<td>Prepare a distribution folder with the host, bytecode and libraries.</td>
							</tr>
						</tbody>
					</table>
				</div>

				<h3 id="commands-project">Project and sources</h3>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Command</th>
								<th>What it does</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>
									<code>tasks [folder]</code>
								</td>
								<td>List targets, dependencies, tasks and their order.</td>
							</tr>
							<tr>
								<td>
									<code>do &lt;task&gt; [folder]</code>
								</td>
								<td>
									Run a task by name, <code>&lt;target&gt;:&lt;task&gt;</code>, or a built-in such as{" "}
									<code>:compile</code> and <code>:clean</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>clean &lt;folder&gt;</code>
								</td>
								<td>
									Delete <code>out/</code> and <code>dist/</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>fmt [paths…] [--check] [--stdout]</code>
								</td>
								<td>Normalise indentation and line endings.</td>
							</tr>
							<tr>
								<td>
									<code>doc &lt;path&gt; [-o folder]</code>
								</td>
								<td>
									Generate Markdown from <code>///</code> comments.
								</td>
							</tr>
							<tr>
								<td>
									<code>help [command]</code>
								</td>
								<td>Show the command list or one command's help.</td>
							</tr>
						</tbody>
					</table>
				</div>

				<h3 id="commands-tools">Debug and tools</h3>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Command</th>
								<th>What it does</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>
									<code>debug &lt;path&gt;</code>
								</td>
								<td>
									Debugger with <code>--attach &lt;pid&gt;</code>, <code>--dap &lt;port&gt;</code> and{" "}
									<code>--dap-stdio</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>dis &lt;file.kbc&gt;</code>
								</td>
								<td>Dump pools, functions, instructions and line bindings.</td>
							</tr>
							<tr>
								<td>
									<code>explain-type &lt;file.kern&gt; "&lt;expression&gt;"</code>
								</td>
								<td>Show the inferred type, chosen overload and generic arguments.</td>
							</tr>
							<tr>
								<td>
									<code>lsp [--execute-project-code]</code>
								</td>
								<td>Language server over stdin and stdout.</td>
							</tr>
							<tr>
								<td>
									<code>version</code>
								</td>
								<td>
									Print the compiler version; <code>-v</code> and <code>--version</code> are short forms.
								</td>
							</tr>
						</tbody>
					</table>
				</div>

				<h2 id="discovery">Project discovery</h2>
				<p>
					Commands that compile take a path. It may point at a single <code>.kern</code> file or at a project
					folder. A folder with <code>build.kern</code> is described by that script; without one, the CLI follows
					conventions and reads <code>src/**/*.kern</code>, or the folder root when there is no <code>src/</code>.
				</p>
				<ul>
					<li>
						<strong>A single file</strong> compiles on its own, with module imports resolved relative to it.
					</li>
					<li>
						<strong>A project folder</strong> compiles every source of its chosen target.
					</li>
					<li>
						<strong>A workspace root</strong> builds every reachable target through <code>w.include</code>; pass a
						nested folder to build just that project.
					</li>
					<li>
						<strong>No build script</strong> still works: a folder with <code>src/main.kern</code> runs without any
						configuration.
					</li>
				</ul>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc run examples/01_basics
kernc run examples/01_basics/src/main.kern
kernc build examples/11_workspace
kernc do app:exe examples/11_workspace
kernc tasks examples/11_workspace`}
				/>
				<p>
					<code>kernc tasks</code> prints how a folder was interpreted: included projects, targets, their
					dependencies and the order tasks will run in. Run it first when a build does something unexpected.
				</p>

				<h2 id="options">Compiler options</h2>
				<p>
					These flags apply to <code>run</code>, <code>check</code>, <code>test</code>, <code>build</code> and{" "}
					<code>wasm</code>:
				</p>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Option</th>
								<th>Meaning</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>
									<code>-O0</code>, <code>-O1</code>, <code>-O2</code>
								</td>
								<td>Optimisation level; <code>-O1</code> is the default and <code>-O0</code> keeps calls for debugging.</td>
							</tr>
							<tr>
								<td>
									<code>-p &lt;profile&gt;</code>
								</td>
								<td>Named profile from <code>build.kern</code>.</td>
							</tr>
							<tr>
								<td>
									<code>--deny-warnings</code>
								</td>
								<td>Treat warnings as errors.</td>
							</tr>
							<tr>
								<td>
									<code>--verbose</code>
								</td>
								<td>
									Report skipped signatures for <code>use dotnet</code>.
								</td>
							</tr>
							<tr>
								<td>
									<code>--time</code>
								</td>
								<td>Print the command duration to stderr.</td>
							</tr>
						</tbody>
					</table>
				</div>

				<h2 id="profiles">Profiles and environment</h2>
				<p>
					<code>-p &lt;profile&gt;</code> selects a named profile from <code>build.kern</code>. Two are built in:{" "}
					<code>debug</code> (<code>-O1</code>, the default) and <code>release</code> (<code>-O2</code>). A profile
					can change the optimisation level, turn warnings into errors and declare environment variables.
				</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc run   -p release .
kernc build -p release .
kernc test  -p release .`}
				/>
				<p>
					Environment variables from the selected profile and from the target are exported to the program process
					and to build tasks, where <code>env.get("MODE")</code> reads them. A profile changes compiler settings, not
					the set of targets being built.
				</p>

				<h2 id="running">Running and arguments</h2>
				<p>
					<code>kernc run</code> compiles and executes <code>main</code>. Arguments after the path go to{" "}
					<code>main(list&lt;str&gt; args)</code>; put <code>--</code> before flags that belong to the program so
					the CLI stops parsing them.
				</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc run .
kernc run src/main.kern -- --verbose input.txt
kernc run --watch .
kernc run --deny net,fs.write .`}
				/>
				<ul>
					<li>
						<code>--watch</code> restarts the program when sources change; it cannot be combined with debugging.
					</li>
					<li>
						<code>--profile</code> reports function time and hot source lines.
					</li>
					<li>
						<code>--deny net,fs.write</code> blocks capabilities for this run.
					</li>
					<li>
						<code>--debug</code>, <code>--debug-wait</code> and <code>--debug-port &lt;port&gt;</code> start the
						debug server.
					</li>
				</ul>
				<p>
					When <code>main</code> returns <code>i32</code>, that value becomes the process exit code.
				</p>

				<h2 id="tests">Tests</h2>
				<p>
					<code>kernc test</code> runs functions and methods marked <code>#[test]</code>. Each case gets a fresh VM
					and, when needed, a fresh instance of the owning type, so tests cannot leak state into each other.
				</p>
				<CodeBlock
					code={`use kern.test[assert_eq]

fun clamp(i32 value, i32 min, i32 max) -> i32 {
	if value < min { ret min }
	if value > max { ret max }
	value
}

#[test]
#[test_case(-3, 0, 10, 0)]
#[test_case(5, 0, 10, 5)]
fun clamp_cases(i32 value, i32 min, i32 max, i32 expected) {
	assert_eq(expected, clamp(value, min, max))
}`}
				/>
				<ul>
					<li>
						<code>#[test]</code> marks a function or method as a test.
					</li>
					<li>
						<code>#[test(i32, str)]</code> supplies owner types, then method parameter types.
					</li>
					<li>
						<code>#[test_case(1, 2)]</code> supplies parameter values; repeat the attribute for more cases.
					</li>
				</ul>
				<p>
					A panic fails the current test and the run continues. A project with no tests still succeeds.
				</p>

				<h2 id="outputs">Build outputs</h2>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Command</th>
								<th>Default output</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>Single file</td>
								<td>
									<code>&lt;name&gt;.kbc</code> next to the source
								</td>
							</tr>
							<tr>
								<td>Project</td>
								<td>
									<code>out/&lt;target&gt;.kbc</code>
								</td>
							</tr>
							<tr>
								<td>
									<code>build --native</code>
								</td>
								<td>
									<code>dist/native/&lt;name&gt;</code> (<code>.exe</code> on Windows)
								</td>
							</tr>
							<tr>
								<td>
									<code>dll</code>
								</td>
								<td>
									<code>out/&lt;name&gt;.kbc</code> with interface sources
								</td>
							</tr>
							<tr>
								<td>
									<code>exe</code>
								</td>
								<td>
									<code>dist/&lt;name&gt;</code> and <code>program.kbc</code>; ship both together
								</td>
							</tr>
							<tr>
								<td>
									<code>dist</code>
								</td>
								<td>
									<code>dist/&lt;name&gt;/</code> with the host, <code>program.kbc</code> and <code>libs/</code>
								</td>
							</tr>
							<tr>
								<td>
									<code>wasm --target wasi</code>
								</td>
								<td>
									<code>dist/wasm/&lt;name&gt;.wasm</code>
								</td>
							</tr>
							<tr>
								<td>
									<code>wasm --target browser</code>
								</td>
								<td>
									<code>dist/wasm/&lt;name&gt;/</code> site directory
								</td>
							</tr>
						</tbody>
					</table>
				</div>
				<p>
					<code>--native</code> embeds the bytecode and the VM into one executable through NativeAOT. If a program
					needs generic CLR calls, delegates, external DLLs, Kern reflection or another RID, the command falls back
					to a self-contained single-file build and reports the reason on stderr.
				</p>
				<Alert variant="warning" title="Build scripts are code">
					<code>build.kern</code> runs as a program during <code>build</code>. Only build trusted projects, and use{" "}
					<code>kernc check</code> when you only need diagnostics.
				</Alert>

				<h2 id="exit-codes">Exit codes</h2>
				<div className="mt-4 overflow-x-auto">
					<table>
						<thead>
							<tr>
								<th>Code</th>
								<th>Meaning</th>
							</tr>
						</thead>
						<tbody>
							<tr>
								<td>
									<code>0</code>
								</td>
								<td>Success.</td>
							</tr>
							<tr>
								<td>
									<code>1</code>
								</td>
								<td>Compile error, failed build or runtime panic.</td>
							</tr>
							<tr>
								<td>
									<code>2</code>
								</td>
								<td>Bad arguments, unknown command or a missing path.</td>
							</tr>
							<tr>
								<td>
									<code>130</code>
								</td>
								<td>Debugger interrupted the program.</td>
							</tr>
							<tr>
								<td>other</td>
								<td>
									The value returned by <code>main -&gt; i32</code>.
								</td>
							</tr>
						</tbody>
					</table>
				</div>

				<h2 id="tools">Tools</h2>
				<p>Formatting, documentation, bytecode inspection and the language server are separate commands:</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc fmt --check .
kernc doc . -o docs/api
kernc dis out/hello.kbc
kernc explain-type src/main.kern "1 + 2"
kernc lsp`}
				/>
				<ul>
					<li>
						<code>fmt</code> normalises indentation and CRLF line endings, keeps comments and literals, and leaves
						a file untouched on syntax errors. <code>--check</code> exits 1 when changes are needed;{" "}
						<code>--stdout</code> prints one file.
					</li>
					<li>
						<code>doc</code> turns <code>///</code> comments into Markdown, compiles code blocks and runs{" "}
						<code>main</code> examples, checking <code>// expect:</code> lines.
					</li>
					<li>
						<code>dis</code> dumps string, constant and type pools, functions, instructions and line bindings.
					</li>
					<li>
						<code>explain-type</code> prints the inferred type, the chosen overload and generic arguments for an
						expression in a file's module.
					</li>
					<li>
						<code>debug</code> attaches by PID, serves DAP or speaks it over stdio; commands include{" "}
						<code>continue</code>, <code>step</code>, <code>break</code>, <code>locals</code>,{" "}
						<code>stack</code> and <code>print(expr)</code>.
					</li>
					<li>
						<code>lsp</code> speaks the language server protocol over stdio.{" "}
						<code>--execute-project-code</code> allows <code>build.kern</code> and macros to run during analysis;
						use it only for trusted projects.
					</li>
				</ul>

				<h2 id="debugging">Debugging</h2>
				<p>
					There are three ways to debug. <code>kernc debug</code> opens an interactive console,{" "}
					<code>--attach &lt;pid&gt;</code> connects to a program already started with{" "}
					<code>run --debug</code> or <code>run --debug-wait</code>, and <code>--dap</code> serves the debug adapter
					protocol for editors.
				</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc debug src/main.kern
kernc debug --attach 1234
kernc debug --dap 5678 src/main.kern
kernc run --debug --debug-port 5678 .`}
				/>
				<ul>
					<li>
						<code>--debug</code> starts the debug server and prints its PID; <code>--debug-wait</code> stops before
						<code>main</code> and waits for a client. Neither can be combined with <code>--watch</code>.
					</li>
					<li>
						Console commands: <code>continue</code>, <code>step</code>, <code>next</code>, <code>finish</code>;{" "}
						<code>break</code>, <code>delete</code>, <code>info</code>; <code>locals</code>, <code>stack</code>,{" "}
						<code>print(expr)</code>; <code>detach</code>, <code>terminate</code> and <code>quit</code>.
					</li>
					<li>
						<code>--dap-stdio</code> speaks DAP over stdin and stdout instead of a port, which is how editors launch
						the server.
					</li>
					<li>
						When the debugger interrupts the program, the command exits with code <code>130</code>.
					</li>
				</ul>

				<div className="mt-6 grid gap-3 sm:grid-cols-2">
					<CardLink to="/docs/quickstart" title="Quick start" description="Create, run and test your first Kern program." icon={<Rocket className="size-4" />} />
					<CardLink to="/docs/stdlib" title="Standard library" description="Built-in types and the kern.* modules." icon={<Layers className="size-4" />} />
				</div>
			</>
		),
	},
	{
		slug: "debugger",
		title: "Debugger and LSP",
		eyebrow: "Reference",
		description: "Step through programs with kernc debug and get editor support from the Kern language server.",
		toc: [
			{ id: "overview", label: "Overview" },
			{ id: "console", label: "Interactive debugger" },
			{ id: "breakpoints", label: "Breakpoints" },
			{ id: "stepping", label: "Stepping and inspection" },
			{ id: "attach", label: "Attach and DAP" },
			{ id: "vscode-debug", label: "Debugging in VS Code" },
			{ id: "lsp", label: "Language server" },
			{ id: "lsp-features", label: "Editor features" },
			{ id: "lsp-project", label: "Project analysis" },
			{ id: "lsp-security", label: "Trust and project code" },
		],
		body: (
			<>
				<h2 id="overview">Overview</h2>
				<p>
					Two tools connect Kern to an editor. <code>kernc debug</code> runs a program under a debugger — in the
					terminal, in VS Code or through the Debug Adapter Protocol. <code>kernc lsp</code> is the language server:
					it answers editor requests over stdin and stdout using the same compiler as <code>kernc check</code>, so
					diagnostics never disagree with a build.
				</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc debug src/main.kern
kernc debug --dap 5678 src/main.kern
kernc lsp`}
				/>

				<h2 id="console">Interactive debugger</h2>
				<p>
					<code>kernc debug</code> compiles the file or project exactly like <code>kernc run</code> and starts{" "}
					<code>main</code> under a console debugger. Arguments after the source path are passed to{" "}
					<code>main(list&lt;str&gt; args)</code>, so a program can be debugged with real input:
				</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc debug src/main.kern -- --verbose input.txt
kernc debug . input.txt`}
				/>
				<p>
					The session shows the current pause reason, source position, locals and bytecode context. <code>help</code>{" "}
					lists every command, and <code>quit</code> interrupts the program with exit code <code>130</code>.
				</p>

				<h2 id="breakpoints">Breakpoints</h2>
				<p>
					Breakpoints can target a line, a file and line, or a function entry. They are resolved against the
					compiled program, so a breakpoint on a line that produced no instruction moves to the next executable
					line.
				</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`break 42                 # current file
break src/main.kern:42   # file and line
break load_user          # stop when the function is entered
info                     # list breakpoints
delete 1                 # remove one
delete all`}
				/>
				<table>
					<thead>
						<tr>
							<th>Command</th>
							<th>Action</th>
						</tr>
					</thead>
					<tbody>
						<tr>
							<td>
								<code>continue</code>, <code>c</code>
							</td>
							<td>Run to the next breakpoint.</td>
						</tr>
						<tr>
							<td>
								<code>step</code>, <code>s</code>
							</td>
							<td>Next executable line, entering calls.</td>
						</tr>
						<tr>
							<td>
								<code>next</code>, <code>n</code>
							</td>
							<td>Next executable line in the current frame.</td>
						</tr>
						<tr>
							<td>
								<code>finish</code>, <code>f</code>
							</td>
							<td>Run until the current frame returns.</td>
						</tr>
						<tr>
							<td>
								<code>quit</code>, <code>q</code>
							</td>
							<td>Interrupt the program; exit code 130.</td>
						</tr>
					</tbody>
				</table>

				<h2 id="stepping">Stepping and inspection</h2>
				<p>
					Stopping on a <code>match</code> branch means the pattern and its guard already succeeded. The frame view
					lists local slots by name, and <code>print</code> evaluates more than a variable: arithmetic, comparisons,
					fields, indices, calls, <code>match</code> and lambdas.
				</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`locals                   # local slots of the current frame
stack                    # call stack (bt, where)
print(user.name)
print(scores["ada"] + 1)
print(items.len)`}
				/>
				<p>
					<code>print</code> is an ordinary call: parentheses are required. A name that is not a local is resolved
					through the current frame and its modules, and failures are reported without changing program state.
				</p>

				<h2 id="attach">Attach and DAP</h2>
				<p>
					A program started with <code>run --debug</code> keeps running while exposing a loopback debug server;{" "}
					<code>run --debug-wait</code> stops before <code>main</code> until a client connects. Use{" "}
					<code>--debug-port</code> to choose the port and <code>debug --attach &lt;pid&gt;</code> to connect.
				</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc run --debug --debug-port 5678 .
kernc debug --attach 1234
kernc debug --dap 5678 src/main.kern
kernc debug --dap-stdio --attach 1234`}
				/>
				<p>
					<code>--dap &lt;port&gt;</code> serves the Debug Adapter Protocol instead of the console. A client must
					connect before <code>configurationDone</code>; the program starts right after it, and the client receives
					breakpoints, stack frames, locals and <code>evaluate</code> results. <code>--dap-stdio</code> speaks the
					protocol over stdin and stdout, which is how editors launch the server.
				</p>
				<Alert variant="info" title="Watch mode and debugging">
					<code>--watch</code> restarts the program on every change, so it cannot be combined with{" "}
					<code>--debug</code> or <code>--debug-wait</code>. Use one at a time.
				</Alert>

				<h2 id="vscode-debug">Debugging in VS Code</h2>
				<p>
					Open a saved <code>.kern</code> file in a trusted workspace and press <strong>F5</strong>. The extension
					launches the nearest project with <code>build.kern</code>, <code>main.kern</code> or{" "}
					<code>src/main.kern</code>; for a standalone file it runs that file. Output goes to the Debug Console —
					programs that read keyboard input should be run in the integrated terminal instead.
				</p>
				<CodeBlock
					language="json"
					filename=".vscode/launch.json"
					code={`{
	"version": "0.2.0",
	"configurations": [
		{
			"type": "kern",
			"request": "launch",
			"name": "Kern: Run project",
			"program": "\${workspaceFolder}",
			"args": [],
			"stopOnEntry": false
		}
	]
}`}
				/>
				<p>
					<strong>F10</strong> steps over, <strong>F11</strong> steps into, <strong>Shift+F11</strong> steps out.
					The Variables panel shows locals, arguments and an execution section with the current function, line,
					bytecode offset and next instruction.
				</p>

				<h2 id="lsp">Language server</h2>
				<p>
					<code>kernc lsp</code> speaks JSON-RPC 2.0 over stdin and stdout with <code>Content-Length</code> framing,
					so it can be launched by any editor. It prints nothing except the protocol; helper flags from language
					clients (<code>--stdio</code>, <code>--clientProcessId=…</code>) are ignored.
				</p>
				<CodeBlock
					language="bash"
					showLineNumbers={false}
					code={`kernc lsp
kernc lsp --execute-project-code`}
				/>
				<p>
					The VS Code extension lives in <code>editors/vscode</code>. It looks for a built <code>kernc</code> in{" "}
					<code>src/Kern.Cli/bin/&#123;Release,Debug&#125;/net11.0</code> and then on <code>PATH</code>. Override
					it when needed:
				</p>
				<CodeBlock
					language="json"
					filename="settings.json"
					code={`{
	"kern.lsp.command": "C:/tools/kern/kernc.exe",
	"kern.lsp.args": ["lsp"]
}`}
				/>

				<h2 id="lsp-features">Editor features</h2>
				<ul>
					<li>
						<strong>Diagnostics.</strong> The server publishes compiler errors and warnings for open documents plus
						the unopened <code>.kern</code> files of the project, so cross-file <code>use</code> resolves.
					</li>
					<li>
						<strong>Completion and signature help.</strong> Keywords, functions, types and globals; members after{" "}
						<code>.</code> from the receiver type, including member chains; module names and exports inside{" "}
						<code>use</code>. Signature help shows the chosen overload and the active parameter.
					</li>
					<li>
						<strong>Hover and inlay hints.</strong> Hover renders parameter names, types and defaults; inlay hints
						name positional arguments in calls.
					</li>
					<li>
						<strong>Navigation.</strong> Definition, references, rename and document symbols work on bound symbols
						across files. Rename is applied only if the edited project still compiles.
					</li>
					<li>
						<strong>Semantic tokens.</strong> Keywords, types, calls, properties, variables, literals and operators,
						including expressions embedded in interpolated strings.
					</li>
					<li>
						<strong>Formatting and code actions.</strong> Formatting applies <code>kernc fmt</code> rules; a quick
						fix for <code>KRN2110</code> inserts missing <code>match</code> branches.
					</li>
				</ul>
				<p>
					After changing the TextMate grammar in <code>editors/vscode/syntaxes</code>, restart the editor window.
					The <strong>Kern: Restart Language Server</strong> command reloads the server and the saved settings.
				</p>

				<h2 id="lsp-project">Project analysis</h2>
				<p>
					Each workspace folder gets its own index. Inside a folder the server checks every nested project
					separately, reading targets and dependencies from <code>build.kern</code> — <code>src</code>,{" "}
					<code>deps</code>, <code>lib</code>, <code>lib_path</code> and <code>kbc</code> — and falls back to{" "}
					<code>src/**/*.kern</code> or the folder root. External <code>Kern.Lib.*.dll</code> files are discovered in{" "}
					<code>libs/**</code> and <code>libs/_out/**</code>.
				</p>
				<ul>
					<li>
						<code>build.kern</code> is analysed with a prelude, so <code>workspace</code>, <code>target</code>,{" "}
						<code>profile</code> and their members are available while editing.
					</li>
					<li>
						When a file belongs to several targets, the server prefers the first matching <code>app</code> target,
						then a <code>lib</code> target.
					</li>
					<li>
						If a library fails to load, analysis continues with the core; the failure is reported instead of
						breaking the session.
					</li>
				</ul>

				<h2 id="lsp-security">Trust and project code</h2>
				<p>
					By default the server never executes project code: <code>build.kern</code> is read as data and macros are
					not expanded. Passing <code>--execute-project-code</code> runs both during analysis, which is required for
					accurate results in projects that generate sources or configure targets dynamically.
				</p>
				<CodeBlock
					language="json"
					filename="settings.json"
					code={`{
	"kern.lsp.executeProjectCode": true
}`}
				/>
				<Alert variant="warning" title="Only for trusted projects">
					<code>build.kern</code> and macros are ordinary Kern code with file and network access. Enable project
					execution only in a workspace you would also build. The same rule applies to{" "}
					<code>kernc lsp --execute-project-code</code> and to any task runner.
				</Alert>

				<div className="mt-6 grid gap-3 sm:grid-cols-2">
					<CardLink to="/docs/cli" title="CLI" description="Every command, flag and exit code." icon={<Terminal className="size-4" />} />
					<CardLink to="/docs/quickstart" title="Quick start" description="Create, run and test your first Kern program." icon={<Rocket className="size-4" />} />
				</div>
			</>
		),
	},
	changelogPage,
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
			{ label: "Types", slug: "types" },
			{ label: "Units", slug: "units" },
			{ label: "Pattern matching", slug: "patterns" },
			{ label: "Async and errors", slug: "async" },
		],
	},
	{
		title: "Reference",
		items: [
			{ label: "Standard library", slug: "stdlib" },
			{ label: "CLI", slug: "cli" },
			{ label: "Debugger and LSP", slug: "debugger" },
			{ label: "Changelog", slug: "changelog" },
		],
	},
];

