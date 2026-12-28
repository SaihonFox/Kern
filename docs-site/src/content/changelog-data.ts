
export type Tag = "language" | "stdlib" | "tooling" | "runtime" | "site";

export type Change = {
	date: string;
	title: string;
	tags: Tag[];
	summary: string;
	items?: string[];
};

export const changes: Change[] = [
	{
		date: "2026-12-28",
		title: "Redis sessions, replay and WebAssembly profiles",
		tags: ["runtime", "stdlib"],
		summary: "Share sessions and replay the latest 256 SSE events per route through Redis. Live delivery stays local. Browser builds use Fetch and WASI builds can access preopened directories within Kern permissions.",
	},
	{
		date: "2026-12-27",
		title: "Object updates, contracts and NativeAOT",
		tags: ["language", "tooling"],
		summary: "Use nested updates, property accessors, scan patterns and JSON derivation. Native publishing now specializes generic calls and reports fallback reasons.",
	},
	{
		date: "2026-12-27",
		title: "Regex patterns and editor diagnostics",
		tags: ["language", "tooling"],
		summary: "Bind the first regex match in a guard or branch. The compiler checks constant patterns and reports duplicate arms.",
		items: [
			"Lint follows aliases, streams and locks through direct calls and checks for writes before a worker joins.",
			"VS Code 0.2.11 can preserve calls when removing dead assignments and suggest checked replacements for deprecated functions.",
		],
	},
	{
		date: "2026-12-26",
		title: "Collection expressions, ranges and percentages",
		tags: ["language"],
		summary: "Use conditional spreads, dictionary patterns, reverse slices and inferred lambda parameters. Defaults can refer to earlier parameters.",
		items: ["For a price of 200, price +%= 10 raises the value to 220. The expression price *% 50 then returns 110."],
	},
	{
		date: "2026-12-16",
		title: "NativeAOT bindings, FFI lifetime and multi-client debugger",
		tags: ["runtime", "tooling", "stdlib"],
		summary:
			"NativeAOT publication pre-binds known CLR, delegate, generic native and reflection specializations and links resolved Kern libraries; FFI gained explicit stdcall/winapi conventions and persistent ffi.callback handles; debugger attach supports several clients on one PID.",
		items: [
			"method_info.expression reconstructs control flow from bytecode without executing calls.",
			"nameof(owner.member) checks field, property, method, extension and module function names without evaluating the receiver.",
			"ORM queries support join, left_join, group_by and projections; static files in the backend negotiate Brotli/gzip with Vary and ETag suffixes.",
			"CLR imports preserve literal optional parameter defaults and cross-type generic arguments; worker.join() in async code uses await.",
		],
	},
	{
		date: "2026-12-16",
		title: "Documentation split into topic pages",
		tags: ["site"],
		summary:
			"The documentation site replaced its single page file with one module per topic. Language, project and reference sections now have their own pages for syntax, functions, generics, modules, attributes and macros, concurrency, reflection, interop, testing, libraries, WebAssembly, distribution and capabilities, and every page body is code-split.",
		items: [
			"The debugger and language-server reference was split into two pages; the standard-library page keeps the core modules and links to the bundled-library guide.",
			"Page metadata and tables of contents live in meta.ts, so the command palette and document titles do not download page bodies.",
		],
	},
	{
		date: "2026-12-16",
		title: "Release pin and wishlist closure",
		tags: ["tooling"],
		summary:
			"kern-version pins the prerelease v0.1.0-build.54 together with the SHA-256 of all four archives, and kernw accepts an optional tag= line so the wrapper fetches that exact build. Every wishlist item except kern.ui is closed.",
	},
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

export const months = [...new Set(changes.map((change) => change.date.slice(0, 7)))];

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

export function monthLabel(key: string) {
	const [year, month] = key.split("-");
	return `${monthNames[Number(month) - 1]} ${year}`;
}

export const monthsToc = months.map((key) => ({
	id: `month-${key}`,
	label: monthLabel(key),
	level: 3 as const,
}));

export const changelogMeta = {
	slug: "changelog",
	title: "Changelog",
	eyebrow: "Project",
	description:
		"Language, standard library and tooling changes, newest first, plus how Kern versions and release builds are published.",
};
