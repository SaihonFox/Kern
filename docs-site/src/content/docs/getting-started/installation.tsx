import { Alert } from "../../../components/ui/alert";
import { CodeBlock } from "../../../components/ui/code-block";

export function Body() {
	return (
		<>
			<h2 id="requirements">Requirements</h2>
			<ul>
				<li>
					.NET SDK <strong>11.0.100</strong> or a later 11.0 feature band (<code>global.json</code> pins the baseline).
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
				code={`git clone https://github.com/SaihonFox/Kern.git kern\ncd kern\ndotnet build Kern.slnx`}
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
			<p>
				From the repository root, add the Debug output directory to your current shell’s search path.
				This lets you use <code>kernc</code> after changing directories in the quick start.
			</p>
			<CodeBlock language="bash" filename="Bash" showLineNumbers={false} code={'export PATH="$PWD/src/Kern.Cli/bin/Debug/net11.0:$PATH"'} />
			<CodeBlock language="text" filename="PowerShell" showLineNumbers={false} code={'$env:Path = "$PWD/src/Kern.Cli/bin/Debug/net11.0$([IO.Path]::PathSeparator)$env:Path"'} />
			<CodeBlock
				language="bash"
				showLineNumbers={false}
				code={`kernc help                         # command groups and usage\ndotnet test Kern.slnx --no-build  # test summary`}
			/>
			<p>
				If the suite is green and <code>kernc help</code> prints grouped commands, the toolchain works.
			</p>

			<h2 id="editor">Editor setup</h2>
			<p>
				The VS Code extension talks to <code>kernc lsp</code>, which speaks the language server protocol over
				stdin and stdout. The Windows x64 package includes the server. Install the local VSIX from the repository root after packaging, then reload VS Code.
			</p>
			<CodeBlock language="bash" showLineNumbers={false} code="code --install-extension editors/vscode/kern-language-0.2.11-win32-x64.vsix" />
			<p>
				If you configured <code>kern.lsp.command</code>, clear it to use the bundled server.
			</p>
			<ul>
				<li>
					<strong>Diagnostics</strong> include extra lint checks for open files. Run <code>kernc lint .</code> to check the whole project.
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
			<CodeBlock language="bash" showLineNumbers={false} code={`./kernw --help                  # compiler commands\n./kernw run examples/01_basics  # first line below\n# Привет, Мир! a=10, b=3.50, c=k, ready=true`} />

			<h2 id="troubleshoot">Troubleshooting</h2>
			<ul>
				<li>
					<strong>The wrong SDK is selected.</strong> <code>global.json</code> pins the .NET 11 baseline; run{" "}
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
