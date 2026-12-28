import { Alert } from "../../../components/ui/alert";
import { CodeBlock } from "../../../components/ui/code-block";
import { projectCode } from "../shared";

export function Body() {
	return (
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
				code={`use kern.build[workspace, target]

fun build(workspace w) {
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
				code={`use kern.build[workspace, target]

fun build(workspace w) {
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
				The default optimization level is <code>-O1</code>. Define a named profile in <code>build.kern</code> before selecting it with <code>-p</code>.
			</p>
			<CodeBlock
				filename="build.kern"
				code={`use kern.build[workspace, target, profile]

fun build(workspace w) {
\tw.target("app", fun(target t) { t.kind = "app" })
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
				List tasks with <code>kernc tasks .</code> and run a named task with <code>kernc do app:hello .</code>. See <a href="/docs/example-11_workspace">the multi-target example</a> for task dependencies.
			</p>
			<Alert variant="info" title="Bytecode libraries">
				Libraries built with <code>kernc dll</code> match types by full name (<code>module.Type</code>), so a consumer
				can safely define its own <code>User</code> without clashing with the library's.
			</Alert>
		</>
	);
}
