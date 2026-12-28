import type { BadgeVariant } from "../components/ui/badge";
import { Badge } from "../components/ui/badge";
import { CodeBlock } from "../components/ui/code-block";
import { Alert } from "../components/ui/alert";
import { changes, monthLabel, months } from "./changelog-data";
import type { Change, Tag } from "./changelog-data";

const tagStyle: Record<Tag, { label: string; variant: BadgeVariant }> = {
	language: { label: "Language", variant: "brand" },
	stdlib: { label: "Standard library", variant: "info" },
	tooling: { label: "Tooling", variant: "violet" },
	runtime: { label: "Runtime", variant: "outline" },
	site: { label: "Docs site", variant: "neutral" },
};

function ChangeCard({ change }: { change: Change }) {
	return (
		<div className="rounded-xl border border-line bg-surface p-4">
			<div className="flex flex-wrap items-center gap-2">
				<time dateTime={change.date} className="font-mono text-[11px] tracking-tight text-muted">
					{change.date}
				</time>
				<span aria-hidden className="text-muted/50">
					·
				</span>
				{change.tags.map((tag) => (
					<Badge key={tag} size="sm" variant={tagStyle[tag].variant}>
						{tagStyle[tag].label}
					</Badge>
				))}
			</div>
			<span className="mt-2 block text-[13.5px] font-semibold text-ink">{change.title}</span>
			<span className="mt-1 block text-[13px] leading-relaxed text-muted">{change.summary}</span>
			{change.items && (
				<ul className="mt-1 text-[13px] leading-relaxed">
					{change.items.map((item) => (
						<li key={item}>{item}</li>
					))}
				</ul>
			)}
		</div>
	);
}



const versionCode = `0.1.0
tag=v0.1.0-build.54
sha256-win-x64=…`;

const tagCode = `v0.1.0-build.7   # prerelease from every push to master
v0.2.0           # tagged release, published as latest`;

export function Body() {
	return (
		<>
			<h2 id="releases">Releases and versioning</h2>
			<p>
				Kern has one version number, read from the <code>kern-version</code> file in the repository root. The language
				specification is versioned together with the compiler, so a spec change and the implementation that follows it
				always ship in the same build.
			</p>
			<CodeBlock language="text" filename="kern-version" showLineNumbers={false} code={versionCode} />
			<ul>
				<li>
					<strong>Every push to master publishes a build.</strong> The tag has the form{" "}
					<code>v&lt;version&gt;-build.&lt;run&gt;</code> and is marked as a prerelease.
				</li>
				<li>
					<strong>A tag publishes a release.</strong> Pushing a tag such as <code>v0.2.0</code> makes a normal release
					and points <code>latest</code> at it.
				</li>
				<li>
					<strong>Archives, not an installer.</strong> Each build attaches <code>kern-win-x64.zip</code>,{" "}
					<code>kern-linux-x64.zip</code>, <code>kern-osx-x64.zip</code> and <code>kern-osx-arm64.zip</code> plus{" "}
					<code>SHA256SUMS.txt</code>. The pinned <code>kernw</code> launcher downloads, verifies and caches the
					archive for the current platform; the optional <code>tag=</code> line in <code>kern-version</code> pins an
					exact release (for example a <code>-build.&lt;run&gt;</code> prerelease).
				</li>
			</ul>
			<CodeBlock language="bash" filename="tags" showLineNumbers={false} code={tagCode} />

			<h2 id="changes">Changes by month</h2>
			<p>
				Each entry is a user-visible change: new syntax or semantics, a new standard-library surface, or a tooling
				behaviour you can observe. Internal refactors are not listed. Every language-visible change also updates{" "}
				<a href="/docs/spec">docs/spec/kern.en.md</a> in the same batch.
			</p>
			{months.map((key) => (
				<section key={key} id={`month-${key}`} className="scroll-mt-24">
					<h3>{monthLabel(key)}</h3>
					<div className="mt-3 space-y-3">
						{changes
							.filter((change) => change.date.startsWith(key))
							.map((change) => (
								<ChangeCard key={`${change.date}-${change.title}`} change={change} />
							))}
					</div>
				</section>
			))}

			<h2 id="milestones">Milestone history</h2>
			<p>
				The roadmap splits the first stage into milestones, each closed only when the build is clean, the full test
				suite is green and the style checker passes.
			</p>
			<div className="mt-4 overflow-x-auto">
				<table>
					<thead>
						<tr>
							<th>Milestone</th>
							<th>Result</th>
						</tr>
					</thead>
					<tbody>
						<tr>
							<td>M0 — bootstrap</td>
							<td>Solution, projects, test harness, tooling and the English specification.</td>
						</tr>
						<tr>
							<td>M1–M3 — language</td>
							<td>
								Lexer, parser, AST, declarations, type system, overloads and the binder: expressions, flow,
								patterns, closures, units and inheritance.
							</td>
						</tr>
						<tr>
							<td>M4–M5 — execution</td>
							<td>Bytecode, the .kbc format, code generation, the optimizer, the VM, panics and the async scheduler.</td>
						</tr>
						<tr>
							<td>M6–M7 — standard library</td>
							<td>
								Native binding framework, prelude modules, and the std libraries from JSON and time to HTTP, tasks,
								threading, reflection and testing.
							</td>
						</tr>
						<tr>
							<td>M8 — CLI and builder</td>
							<td>
								The kernc command set, the project convention, build.kern workspaces and targets, and library
								discovery.
							</td>
						</tr>
						<tr>
							<td>M9–M11 — reflection and tools</td>
							<td>Runtime reflection, compile-time calls, macros, .kbc linking, kernc dll, fmt, repl and -O2 peepholes.</td>
						</tr>
						<tr>
							<td>M12 — hardening</td>
							<td>Golden examples, cross-platform CI, formatter idempotence and the documentation sync.</td>
						</tr>
						<tr>
							<td>M13–M14 — packages and round 27</td>
							<td>
								Package fetching and the pinned kernw launcher; labeled loops, with-expressions, generators, data
								structures and the new std modules.
							</td>
						</tr>
						<tr>
							<td>WebAssembly</td>
							<td>
								<strong>2026-12-12.</strong> kernc wasm publishes WASI Preview 2 and browser builds through NetWasm.
							</td>
						</tr>
						<tr>
							<td>Documentation site</td>
							<td>
								<strong>2026-12-14.</strong> Component gallery, language guides and the reference pages you are reading.
							</td>
						</tr>
						<tr>
							<td>Compose-style UI</td>
							<td>
								<strong>Open.</strong> kern.ui is the remaining stage-2 item and needs an explicit owner decision before
								work starts.
							</td>
						</tr>
					</tbody>
				</table>
			</div>

			<h2 id="records">Where the record lives</h2>
			<ul>
				<li>
					<strong>
						<a href="/docs/language-changes">CHANGELOG_LANG.md</a>
					</strong>{" "}
					is the exhaustive record of language-visible changes, including the exact diagnostics, spec sections and test
					names for each batch. This page is the curated mirror of its recent entries.
				</li>
				<li>
					<strong>
						<code>docs/spec/kern.en.md</code>
					</strong>{" "}
					is the source of truth for behaviour. When code and specification disagree, the code is fixed.
				</li>
				<li>
					<strong>
						<code>STATUS.md</code> and <code>docs/REMAINING.md</code>
					</strong>{" "}
					track what is done, what passed and what is next; <code>docs/KNOWN_ISSUES.md</code> lists the current limits
					instead of hiding them.
				</li>
			</ul>
			<Alert variant="info" title="Why some entries look small">
				A single batch often touches the compiler, the runtime and the standard library at once. Entries are grouped by
				the user-visible result, so one line here can stand for dozens of tests and several files.
			</Alert>
		</>
	);
}
