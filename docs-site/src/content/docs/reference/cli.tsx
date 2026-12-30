import { Link } from "react-router-dom";
import { Layers, Rocket } from "lucide-react";
import { Alert } from "../../../components/ui/alert";
import { CodeBlock } from "../../../components/ui/code-block";
import { CardLink } from "../shared";

export function Body() {
	return (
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
				code={`kernc new app hello  # hello/build.kern and hello/src/main.kern
cd hello
kernc run .          # Привет, мир!
kernc test .         # тестов нет`}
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
							<td>Run <code>main</code> from source, a project or a compiled <code>.kbc</code> file.</td>
						</tr>
						<tr>
							<td>
								<code>check [options] &lt;path&gt;</code>
							</td>
							<td>Check a file or every target without writing bytecode.</td>
						</tr>
						<tr>
							<td>
								<code>lint [--deny-warnings] &lt;path&gt;</code>
							</td>
							<td>Run additional checks on a file or project.</td>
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
								<code>exe &lt;folder|file.kbc&gt;</code>
							</td>
							<td>Embed bytecode in the application executable.</td>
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
								<code>expand &lt;path&gt;</code>
							</td>
							<td>Show Kern source after macro expansion or disassemble a compiled <code>.kbc</code>.</td>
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

			<h2 id="lint">Lint and warnings</h2>
			<p>Run the same extra checks as the editor across a project. Use the second command in CI to fail on warnings.</p>
			<CodeBlock language="bash" showLineNumbers={false} code={`kernc lint .
kernc lint --deny-warnings .`} />
			<CodeBlock code={`fun main {
	var labels = [2 ** 3: "first", 8: "last"]
	println(labels[8])  // last
}`} />
			<p>
				<code>KRN2605</code> points to both keys because both evaluate to 8. The last entry wins.
				By default, warnings alone return exit code 0. With <code>--deny-warnings</code> they return 1.
				Use <code>#[allow(KRN2605)]</code> on a declaration to suppress that warning locally.
			</p>
			<p>
				The analyzer follows aliases, stream operations and lock usage through direct synchronous calls in one module.
				Recursive, virtual and asynchronous calls can hide effects. A clean report cannot rule out data races.
			</p>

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
# Both commands start with the same line
# Привет, Мир! a=10, b=3.50, c=k, ready=true
kernc build examples/11_workspace
kernc do app:exe examples/11_workspace
kernc tasks examples/11_workspace  # demo, targets core and app, tasks app:hello and release`}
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
				<code>-p &lt;profile&gt;</code> selects a named profile from <code>build.kern</code>. For example, the commands
				below require a <code>release</code> profile declared in the <Link to="/docs/project-model#profiles">project model</Link>.
				For a new app, use <code>kernc build -O2 .</code> to optimise without defining a profile.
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
				and, when needed, a fresh instance of the owning type, but files and external services can still be shared.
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
}
// kernc test .  →  тестов: 2, успешно: 2, ошибок: 0`}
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
								<code>dist/&lt;name&gt;[.exe]</code> with embedded bytecode and optional <code>libs/</code>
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
				<code>--native</code> embeds the bytecode and the VM into one executable through NativeAOT. It pre-binds
				used CLR calls, delegate wrappers, native generic specializations, reflection descriptors from bytecode
				and resolved <code>Kern.Lib.*</code> libraries. Nested generic calls, ref/out updates and returned delegates
				can use NativeAOT when the compiler can determine the concrete types. For <code>kern.image</code>, ship
				the platform-specific Skia library next to the executable. If the codec is missing, a library is
				unresolved, a specialization is unknown or the RID differs from the host, the compiler attempts a
				self-contained single-file build and reports the program, RID and reason on stderr.
			</p>
			<p>
				Run <code>kernc build --native --verbose .</code> and look for <code>native: NativeAOT</code>.
				The <Link to="/docs/native-aot">NativeAOT guide</Link> covers CLR interop and fallback diagnostics.
			</p>
			<p>
				Both <Link to="/docs/wasm">WebAssembly targets</Link> support async entry points, timers, cancellation
				and JSON tools. WASI Preview 2 file access requires a directory exposed by the host and permission in Kern.
				Browser HTTP requests use Fetch. Serve the whole browser output directory over HTTP with MIME types{" "}
				<code>application/wasm</code> for <code>.wasm</code> and <code>text/javascript</code> for <code>.mjs</code>.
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
kernc expand .
kernc run out/hello.kbc
kernc exe out/hello.kbc  # out/dist/hello[.exe]
kernc dis out/hello.kbc
kernc explain-type src/main.kern "1 + 2"  # тип: i32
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
	);
}
