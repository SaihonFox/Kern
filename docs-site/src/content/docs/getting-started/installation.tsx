import { Alert } from "../../../components/ui/alert";
import { CodeBlock } from "../../../components/ui/code-block";

export function Body() {
	return (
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
				code={`kernc help\ndotnet test   # 1,172 tests on the current main`}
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
	);
}
