import { ArrowRight, Code2, Layers, Terminal } from "lucide-react";
import { Link } from "react-router-dom";
import { Alert } from "../../../components/ui/alert";
import { CodeBlock } from "../../../components/ui/code-block";
import { CardLink } from "../shared";

export function Body() {
	return (
		<>
			<h2 id="server">Language server</h2>
			<p>
				<code>kernc lsp</code> is the language server used by the VS Code extension and by any editor that speaks
				the Language Server Protocol. It answers JSON-RPC 2.0 requests over stdin and stdout with{" "}
				<code>Content-Length</code> framing, prints nothing except the protocol, and uses the same checker as{" "}
				<code>kernc check</code>, so a diagnostic in the editor also fails the build.
			</p>
			<CodeBlock
				language="bash"
				showLineNumbers={false}
				code={`kernc lsp
kernc lsp --execute-project-code`}
			/>
			<p>
				Helper flags from language clients (<code>--stdio</code>, <code>--clientProcessId=…</code>) are ignored.
				The server works on one workspace folder per index: opening a second folder does not mix symbols or
				diagnostics between projects.
			</p>

			<h2 id="setup">Editor setup</h2>
			<p>
				The Windows x64 VSIX (0.2.11) bundles <code>kernc</code> and requires the .NET 11 runtime. If the bundled executable is missing, the extension checks trusted workspaces for a build in{" "}
				<code>src/Kern.Cli/bin/&#123;Release,Debug&#125;/net11.0</code> and then on <code>PATH</code>. Override it
				when the binary lives elsewhere:
			</p>
			<CodeBlock
				language="json"
				filename="settings.json"
				code={`{
"kern.lsp.command": "C:/tools/kern/kernc.exe",
"kern.lsp.args": ["lsp"]
}`}
			/>
			<p>
				The extension also ships the TextMate grammar, semantic highlighting, the <strong>Kern: Restart Language
				Server</strong> command and the <code>kern.lsp.executeProjectCode</code> workspace setting. After changing
				the grammar in <code>editors/vscode/syntaxes</code>, restart the editor window.
			</p>

			<h2 id="features">Editor features</h2>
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
			<table>
				<thead>
					<tr>
						<th>Capability</th>
						<th>Behaviour</th>
					</tr>
				</thead>
				<tbody>
					<tr>
						<td>Hover</td>
						<td>Declared types, inferred local types, parameter names and defaults.</td>
					</tr>
					<tr>
						<td>Signature help</td>
						<td>Opens on <code>(</code> or Ctrl+Shift+Space; highlights the current parameter, named arguments included.</td>
					</tr>
					<tr>
						<td>Inlay hints</td>
						<td>Parameter names for positional arguments; survive edits while the project has errors.</td>
					</tr>
					<tr>
						<td>Rename</td>
						<td>Bound-symbol rename across files, including macro-generated references after re-expansion.</td>
					</tr>
					<tr>
						<td>Code actions</td>
						<td>Insert the missing <code>match</code> arms reported by <code>KRN2110</code>.</td>
					</tr>
					<tr>
						<td>Formatting</td>
						<td>Same rules as <code>kernc fmt</code>, including parser-provided line continuations.</td>
					</tr>
				</tbody>
			</table>

			<h2 id="fixes">Diagnostics and fixes</h2>
			<p>Open the Problems panel and press <kbd>Ctrl+.</kbd> on a diagnostic to see available actions.</p>
			<ul>
				<li><code>KRN2603</code> adds a missing interpolation prefix for simple names.</li>
				<li><code>KRN2607</code> restores positional arguments to parameter order.</li>
				<li><code>KRN2609</code> removes a redundant assignment or keeps the call as <code>_ = work()</code>.</li>
				<li><code>KRN2605</code> and <code>KRN2611</code> link to the previous key or calculation.</li>
			</ul>
			<CodeBlock code={`#[deprecated("Use save", replace = save)]
fun old_save(str path) { save(path) }
fun save(str path) { println(path) }  // draft
fun main { old_save(path: "draft") }  // warning KRN2306`} />
			<p>
				For <code>KRN2306</code>, the editor offers <code>save(path: "draft")</code> only when the same arguments
				select the intended replacement unambiguously. Add <code>error = true</code> to reject calls to the old API.
				The compiler validates the replacement signature even when there are no callers.
			</p>

			<h2 id="project">Project analysis</h2>
			<p>
				Each workspace folder gets its own document and compiler state. Inside a folder the server checks every
				nested project separately, reading targets and dependencies from <code>build.kern</code> — <code>src</code>,{" "}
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
				<li>
					Nested projects are isolated: a parent project does not see the symbols of a nested workspace, and
					each folder keeps its own diagnostics.
				</li>
			</ul>
			<CodeBlock
				language="bash"
				showLineNumbers={false}
				code={`kernc lsp
# open the folder that contains build.kern; nested projects are indexed separately`}
			/>

			<h2 id="security">Trust and project code</h2>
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
			<p>
				Read <Link to="/docs/stdlib#permissions">Capabilities and security</Link> for the runtime side of the same
				model: which directories a program can open and how <code>needs</code> is checked.
			</p>

			<h2 id="more">Related tools</h2>
			<div className="mt-4 grid gap-3 sm:grid-cols-2">
				<CardLink to="/docs/debugger" title="Debugger" description="Console debugger, breakpoints, attach by PID and DAP." icon={<Terminal className="size-4" />} />
				<CardLink to="/docs/cli" title="CLI" description="kernc commands, options, outputs and exit codes." icon={<Code2 className="size-4" />} />
				<CardLink to="/docs/patterns" title="Pattern matching" description="Bind regex captures and handle missing match branches." icon={<Layers className="size-4" />} />
				<CardLink to="/docs/quickstart" title="Quick start" description="Create a project and run it with the toolchain." icon={<ArrowRight className="size-4" />} />
			</div>
		</>
	);
}
