import type { BadgeVariant } from "../components/ui/badge";
import { Badge } from "../components/ui/badge";
import { CodeBlock } from "../components/ui/code-block";
import { Alert } from "../components/ui/alert";
import type { DocPage } from "./docs";

type Tag = "language" | "stdlib" | "tooling" | "runtime" | "site";

const tagStyle: Record<Tag, { label: string; variant: BadgeVariant }> = {
	language: { label: "Language", variant: "brand" },
	stdlib: { label: "Standard library", variant: "info" },
	tooling: { label: "Tooling", variant: "violet" },
	runtime: { label: "Runtime", variant: "outline" },
	site: { label: "Docs site", variant: "neutral" },
};

type Change = {
	date: string;
	title: string;
	tags: Tag[];
	summary: string;
	items?: string[];
};

const changes: Change[] = [
	{
		date: "2026-12-14",
		title: "Documentation site",
		tags: ["site"],
		summary:
			"A Vite, React and Tailwind CSS 4 site with a dark-first theme. It ships a component gallery, language guides for types, units, pattern matching and async, and reference pages for the standard library, the CLI and the debugger/LSP. Every Kern snippet on the site was compiled and run with kernc first.",
	},
	{
		date: "2026-12-13",
		title: "nameof",
		tags: ["language"],
		summary:
			"The compile-time intrinsic name_of<T>() is now nameof<T>(). A second form, nameof(variable), resolves a visible local or parameter without reading or capturing it. Both forms emit a string constant and have type str.",
	},
	{
		date: "2026-12-13",
		title: "Compile-time calls and validation attributes",
		tags: ["language", "stdlib"],
		summary:
			"Optimized builds evaluate eligible scalar Kern calls with constant arguments, including loops and recursion, without a keyword. Debugging and profiling default to -O0 unless overridden. Primary-constructor fields keep validation attributes, and the standard library gained validation, cache, color, image, schedule, Markdown and diff APIs.",
		items: [
			"Annotated unit fields validate on construction: #[email], #[range(18, 120)] and friends.",
			"use kern.units.* now interoperates with the new numeric extensions.",
		],
	},
	{
		date: "2026-12-12",
		title: "Measurement units and source module imports",
		tags: ["stdlib", "language"],
		summary:
			"use kern.units.* enables extension properties for measurements, durations, storage, percentages and display sizes while keeping the existing member syntax. Types declared in source-backed kern.* modules now resolve in signatures for both wildcard and selective imports.",
	},
	{
		date: "2026-12-12",
		title: "Test data and file capability metadata",
		tags: ["tooling", "language"],
		summary:
			"Repeatable #[test_case(...)] supplies literal values to #[test] functions and methods; type arguments still use #[test(...)]. Bytecode records the indices of file path arguments, and nested calls, async functions and generators inherit the active file scope.",
	},
	{
		date: "2026-12-12",
		title: "CLR import diagnostics and NativeAOT",
		tags: ["runtime", "tooling"],
		summary:
			"Ordinary CLR calls can use the NativeAOT host. A failed member lookup includes the skipped CLR signatures, and --verbose lists all of them without changing the warning policy.",
	},
	{
		date: "2026-12-12",
		title: "WebAssembly target",
		tags: ["tooling"],
		summary:
			"kernc wasm includes declarations marked #[if(target = \"wasm\")] and excludes cli and vm declarations for both WASI Preview 2 and browser builds. Other compilation commands keep their previous target.",
	},
	{
		date: "2026-12-12",
		title: "Rectangular and rank-deficient QR",
		tags: ["stdlib"],
		summary:
			"num.qr(A) accepts wide and rank-deficient matrices. For an m×n input the factors are m×k and k×n with k = min(m, n), and Householder reflections keep the nonnegative diagonal convention. num.least_squares still requires full column rank.",
	},
	{
		date: "2026-12-12",
		title: "Parser combinators and declarative type metadata",
		tags: ["stdlib", "runtime"],
		summary:
			"kern.parse gained typed parser combinators, and kern.num gained Householder least squares. Constant reflect.define_type chains ending in build() now persist in the bytecode type pool, so reflection discovers them before the builder runs.",
		items: [
			"Closures and computed definitions stay runtime-only.",
			"Generic constructors and type tests keep the current type arguments, including nested tuples and nullable values.",
		],
	},
	{
		date: "2026-12-12",
		title: "Casts, conversion operators and structured data",
		tags: ["language", "stdlib"],
		summary:
			"Postfix expr:>T performs explicit scalar conversions and checked downcasts, and op Owner.:>(S value) -> T declares implicit and explicit conversion operators with generic inference and nullable lifting. YAML got parse_all, document-local anchors, flow collections and scalar tags; XML got namespaces, comments and CDATA; regex.replace_with accepts typed callbacks.",
	},
	{
		date: "2026-12-10",
		title: "First-class reflection type",
		tags: ["language"],
		summary:
			"Both typeof<T>() and typeof(value) return the statically typed descriptor type. It can appear in declarations and overloads, and typeof on a descriptor describes type itself. Native reflection member keys still resolve in existing bytecode.",
	},
	{
		date: "2026-12-10",
		title: "Single-statement branches and tuple swap",
		tags: ["language"],
		summary:
			"An if statement accepts one unbraced statement per branch, including assignment inside an unbraced loop body. Parenthesized tuple assignments such as (a, b) = (b, a) update existing locals with the same evaluation order as a, b = b, a; use var (a, b) or typed bindings to declare locals.",
	},
	{
		date: "2026-12-10",
		title: "JWT claims and byte-key crypto APIs",
		tags: ["stdlib"],
		summary:
			"kern.security.jwt_verify_claims checks the HS256 signature plus exp, nbf and the expected iss/aud, with a negative-safe leeway. Every key and password parameter in kern.security and kern.crypto also accepts collection<u8>, copied into a zeroed temporary buffer that is wiped after the call.",
	},
	{
		date: "2026-12-09",
		title: "Typed pattern bindings",
		tags: ["language"],
		summary:
			"The type patterns T<...> name and T? name bind the matched value using the same rules as T name, in both is patterns and match arms.",
	},
	{
		date: "2026-12-09",
		title: "Cryptography hardening",
		tags: ["stdlib"],
		summary:
			"verify_password rejects PBKDF2 records with empty or oversized salt/hash fields and iteration counts outside 1..1,000,000. jwt_verify requires a JSON header with \"alg\":\"HS256\". rsa_generate accepts only 2048..4096-bit keys and malformed PEM no longer escapes as a raw .NET exception. An external independent audit is still recommended.",
	},
	{
		date: "2026-12-09",
		title: "Typed TOML dates",
		tags: ["stdlib"],
		summary:
			"kern.toml returns datetime, local_date and local_time values instead of strings. toml.to_str writes them as TOML literals and json.to_str as ISO-8601 strings. Local date-times map to UTC because datetime has no zone-less form; fractional seconds keep 100 ns precision.",
	},
	{
		date: "2026-12-09",
		title: "DAP attach and primitive FFI references",
		tags: ["tooling", "runtime"],
		summary:
			"VS Code attaches by PID to a process started with kernc run --debug. FFI signatures accept primitive pointer parameters such as *i32 through shared<T> cells, with copy-in and writeback after the native call.",
	},
	{
		date: "2026-12-09",
		title: "LSP rename through macro expansion",
		tags: ["tooling"],
		summary:
			"The language server maps copies of macro arguments back to source positions. Rename re-expands the edited sources and rejects a rename when generated references would lose their bindings.",
	},
	{
		date: "2026-12-09",
		title: "Formatter and REPL",
		tags: ["tooling"],
		summary:
			"kernc fmt reindents blocks and multiline continuations while preserving comments, literals and raw macro arguments. kernc repl accepts multiline input, expands expression and attribute macros with the shared pipeline and recovers from runtime errors.",
	},
	{
		date: "2026-12-09",
		title: "Task scopes and typed configuration",
		tags: ["stdlib"],
		summary:
			"tasks.scope owns child tasks, requests cooperative cancellation when the body or a child fails, waits for cleanup and then propagates the original panic. config.load<T> binds defaults, file values and environment overrides to declared fields, including nested objects.",
	},
	{
		date: "2026-12-08",
		title: "Property-based testing",
		tags: ["stdlib", "tooling"],
		summary:
			"kern.test.for_all runs a property with generatable integers, booleans, strings and lists, records the seed, shrinks the first counterexample and replays a run from the same seed. Failures surface through the existing test runner.",
	},
	{
		date: "2026-12-08",
		title: "Cryptography",
		tags: ["stdlib"],
		summary:
			"kern.security exposes BLAKE3 (keyed, unkeyed and XOF), Ed25519 signatures, and Argon2id and bcrypt password hashing with verification of standard encoded records. All four use Bouncy Castle; PBKDF2 keeps its existing format.",
	},
	{
		date: "2026-12-08",
		title: "Rational numbers and fixed-size vectors",
		tags: ["stdlib"],
		summary:
			"kern.num adds rational plus vec2, vec3 and vec4. Fractions reduce to two i64 fields with a positive denominator; vectors have read-only f64 coordinates, scalar arithmetic, a dot product and normalization.",
	},
	{
		date: "2026-12-08",
		title: "Parenthesized calls",
		tags: ["language"],
		summary:
			"Every call uses a parenthesized argument list, including calls with no arguments. The parser reports PAR022 for an expression or literal placed immediately after a bare reference in a block.",
	},
	{
		date: "2026-12-07",
		title: "Sparse matrices and general eigen",
		tags: ["stdlib"],
		summary:
			"kern.num gains sparse(rows, cols, [[row, column, value], …]) stored as COO, where repeated coordinates add up and zeros are not stored, with get, to_dense, transpose, add, matmul and matvec. eigen(a[, iterations]) returns complex values and vectors for real non-symmetric matrices; eigen_symmetric and qr are unchanged.",
	},
	{
		date: "2026-12-07",
		title: "Implicit-void local functions",
		tags: ["language"],
		summary:
			"A local function without -> T is void, and the return type is never inferred from the body. Such functions are predeclared like annotated ones, so recursion and calls before the declaration work without an annotation; recursion that returns a value still needs an explicit -> T.",
	},
	{
		date: "2026-12-05",
		title: "Concrete arguments for generic tests",
		tags: ["tooling", "language"],
		summary:
			"#[test(i32, str)] runs a generic test with explicit Kern type arguments; arguments for the enclosing type precede arguments for the method. Repeat the attribute to run several cases. The same batch made datetime.of accept 3–6 arguments, allowed a with-expression as a parenthesized list element, added TOML 1.0 multiline strings and regex.replace(text, fun(str) -> str).",
	},
];

const monthNames = [
	"January",
	"February",
	"March",
	"April",
	"May",
	"June",
	"July",
	"August",
	"September",
	"October",
	"November",
	"December",
];

function monthLabel(key: string) {
	const [year, month] = key.split("-");
	return `${monthNames[Number(month) - 1]} ${year}`;
}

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

const months = [...new Set(changes.map((change) => change.date.slice(0, 7)))];

const versionCode = `0.1.0
tag=v0.1.0-build.54
sha256-win-x64=…`;

const tagCode = `v0.1.0-build.7   # prerelease from every push to master
v0.2.0           # tagged release, published as latest`;

const monthsToc = months.map((key) => ({
	id: `month-${key}`,
	label: monthLabel(key),
	level: 3 as const,
}));

export const changelogPage: DocPage = {
	slug: "changelog",
	title: "Changelog",
	eyebrow: "Project",
	description:
		"Language, standard library and tooling changes, newest first, plus how Kern versions and release builds are published.",
	toc: [
		{ id: "releases", label: "Releases and versioning" },
		{ id: "changes", label: "Changes by month" },
		...monthsToc,
		{ id: "milestones", label: "Milestone history" },
		{ id: "records", label: "Where the record lives" },
	],
	body: (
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
				<code>docs/spec/kern.en.md</code> in the same batch.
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
						<code>CHANGELOG_LANG.md</code>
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
	),
};
