import { Rocket, Terminal } from "lucide-react";
import { Alert } from "../../../components/ui/alert";
import { CodeBlock } from "../../../components/ui/code-block";
import { CardLink } from "../shared";

export function Body() {
	return (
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
				language="text"
				filename="Debugger commands"
				showLineNumbers={false}
				code={`break 42
break src/main.kern:42
break load_user
info
delete 1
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
				language="text"
				filename="Debugger commands"
				showLineNumbers={false}
				code={`locals
stack
print(user.name)
print(scores["ada"] + 1)
print(items.len)`}
			/>
			<p>
				With <code>user.name</code> set to <code>"ada"</code>, a score of 10 and three items, the debugger prints
				the following three lines after the locals and stack listings.
			</p>
			<CodeBlock language="text" filename="Debugger output" showLineNumbers={false} showCopy={false}
				code={`user.name = ada
scores["ada"] + 1 = 11
items.len = 3`} />
			<p>
				The debugger command <code>print</code> requires parentheses. A name that is not a local is resolved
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
			<p>
				A process started with <code>run --debug</code> accepts several clients at once, mixing{" "}
				<code>debug --attach</code> consoles and DAP sessions (for example VS Code by PID). Breakpoints are kept
				per client; a stop is shared, and the first continue or step resumes the VM for everyone while the other
				DAP clients receive <code>continued</code>. Detaching one client keeps the VM paused while another active
				debugger remains attached.
			</p>
			<Alert variant="info" title="Watch mode and debugging">
				<code>--watch</code> restarts the program on every change, so it cannot be combined with{" "}
				<code>--debug</code> or <code>--debug-wait</code>. Use one at a time.
			</Alert>

			<h2 id="vscode-debug">Debugging in VS Code</h2>			<p>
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

			<div className="mt-6 grid gap-3 sm:grid-cols-2">
				<CardLink to="/docs/cli" title="CLI" description="Every command, flag and exit code." icon={<Terminal className="size-4" />} />
				<CardLink to="/docs/lsp" title="Language server" description="Editor features, project analysis and trust." icon={<Rocket className="size-4" />} />
			</div>
		</>
	);
}
