import { Terminal, Zap } from "lucide-react";
import { Link } from "react-router-dom";
import { Alert } from "../../../components/ui/alert";
import { CodeBlock } from "../../../components/ui/code-block";
import { CardLink } from "../shared";

export function Body() {
	return (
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
				source shipped with the toolchain, so they can be read and stepped through like your own code. The{" "}
				<Link to="/docs/api">API reference</Link> lists module signatures, overloads and the
				permissions each call needs.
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
					Capabilities are attached to native calls, so <code>file</code>, <code>kern.io</code> and{" "}
					<code>http</code> are all covered by the same policy.
				</li>
				<li>
					Linking a bundled library does not grant capabilities by itself: the same checks apply to library
					code.
				</li>
			</ul>
			<p>
				In <code>kern-package.json</code>, <code>permissions</code> lists the capabilities a package may use.
				An empty or omitted list grants none. Packages without a manifest keep their previous behavior.
				When one package calls another, both must allow the operation, including after <code>await</code>.
				For example, loading configuration with environment overrides requires both <code>fs.read</code> and{" "}
				<code>env</code>.
			</p>
			<Alert variant="warning" title="Restrictions combine">
				Package permissions cannot override <code>--deny</code> or widen paths declared by <code>#[needs]</code>.
				These checks cover annotated native operations and do not provide OS-level isolation.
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
println(names.map(fun(str s) -> str s.upper()))  // ["ADA", "LIN", "GRACE"]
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
println(entries.len)  // entry count, e.g. 3 for a directory with three files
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
								<code>try_new</code> returns <code>nil</code> for an invalid runtime pattern. A constant <Link to="/docs/patterns#regex">regex pattern</Link> in a match is checked at compile time.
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
println(text)  // {"name":"ada","age":36}
match json.from_str<User>(text) {
	Ok(parsed) => println(parsed.name)  // ada
	Err(reason) => println(reason)       // only on a decoding error
}
println(json.to_str_pretty(user))  // {
                                   //   "name": "ada",
                                   //   "age": 36
                                   // }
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
								<code>length(1..)</code>, <code>range(0.., include_start = false)</code>,{" "}
								<code>range(..0)</code>, <code>email</code>, <code>url</code>, <code>one_of</code> and{" "}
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
	println(f"\${error.field} — \${error.message}")  // email — Некорректный адрес электронной почты
	                                               // age — Значение: ожидается >= 18
}
}`}
			/>

			<h2 id="libraries">Bundled libraries</h2>
			<p>
				Five larger libraries ship in the repository but are built and linked separately:{" "}
				<code>kern.backend</code>, <code>kern.db</code>, <code>kern.di</code>, <code>kern.ffi</code> and{" "}
				<code>kern.transpile</code>. Build them once with <code>dotnet build libs/Kern.Libs.slnx</code>, then add
				the ones a target needs with <code>t.lib("kern.db")</code> in <code>build.kern</code>. Using a module that
				is not linked is compile error <code>KRN1101</code>.
			</p>
			<p>
				The <Link to="/docs/runtime">runtime modules</Link> include <code>kern.security</code>,{" "}
				<code>kern.text</code> and <code>kern.num</code>. These require no separate library link.
			</p>
			<p>
				The <Link to="/docs/libraries">bundled libraries guide</Link> covers each library, its modules, how to add
				one to a target and how packages are fetched.
			</p>

			<h3>Sharing state between Kestrel instances</h3>
			<p>
				The <Link to="/docs/backend">backend API</Link> has three independent Redis integrations. Give the instances
				the same Redis URL and prefix for each feature you want to share.
			</p>
			<ul>
				<li><code>middleware.rate_limit_redis(url, prefix, 1, 60)</code> allows one request per IP per minute across the group.</li>
				<li><code>middleware.sessions_redis(url, prefix, 1800)</code> stores sessions with a 30-minute lifetime. Use{" "}
					<code>session.destroy()</code> for logout. <code>clear()</code> only removes the stored values.</li>
				<li><code>server.sse_history_redis(url, prefix)</code> shares the last 256 events per route for replay.
					Live events reach clients connected to the sending instance.</li>
			</ul>
			<p>
				See <Link to="/docs/example-59_kestrel_redis">example 59</Link> for a two-server setup.{" "}
				<Link to="/docs/examples">Examples 53–58</Link> cover SVD,
				named regex groups, PEG parsers, predicate mocks, FFI callbacks and DI factories.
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

fun main -> i32 factorial(5)  // exit code 120, no console output`}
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
	);
}
