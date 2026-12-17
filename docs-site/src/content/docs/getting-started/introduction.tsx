import { Boxes, Braces, Compass, Layers, Puzzle, Rocket, Terminal, Workflow, Zap } from "lucide-react";
import { Link } from "react-router-dom";
import { Alert } from "../../../components/ui/alert";
import { CodeBlock } from "../../../components/ui/code-block";
import { registry } from "../../../gallery/registry";
import { CardLink, helloCode } from "../shared";

export function Body() {
	return (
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
				and the tooling are implemented and covered by <strong>1,172 tests</strong>; the bundled libraries are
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
	);
}
