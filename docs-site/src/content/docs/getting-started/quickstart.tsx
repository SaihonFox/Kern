import { CodeBlock } from "../../../components/ui/code-block";
import { helloCode } from "../shared";

export function Body() {
	return (
		<>
			<h2 id="create">Create a project</h2>
			<CodeBlock
				language="bash"
				showLineNumbers={false}
				code={`kernc new hello\ncd hello\nkernc run .`}
			/>
			<p>
				<code>kernc new</code> writes a conventional layout: <code>src/main.kern</code> and an optional{" "}
				<code>build.kern</code>. Plain folders work too — the CLI follows conventions when there is no build script.
			</p>

			<h2 id="first-program">First program</h2>
			<CodeBlock code={helloCode} filename="src/main.kern" />
			<p>
				<code>fun main</code> is the entry point. String interpolation uses <code>f"…"</code>; the format after{" "}
				<code>:</code> follows .NET format strings, so <code>{"${value:.2f}"}</code> prints two decimals.
			</p>

			<h2 id="args">Pass arguments</h2>
			<p>
				A program that needs command-line input declares <code>main(list&lt;str&gt; args)</code>. The list holds
				only the program's own arguments, not the compiler flags:
			</p>
			<CodeBlock
				filename="src/main.kern"
				code={`fun main(list<str> args) {
loop var arg in args {
	println(f"arg = \${arg}")
}
}`}
			/>
			<CodeBlock
				language="bash"
				showLineNumbers={false}
				code={`kernc run . -- --verbose input.txt`}
			/>
			<p>
				Everything after <code>--</code> is forwarded untouched, so flags that belong to the program are never
				parsed by <code>kernc</code>. Without an explicit <code>--</code>, the CLI would treat
				<code>--verbose</code> as one of its own options.
			</p>

			<h2 id="types">Add a unit</h2>
			<CodeBlock
				filename="src/main.kern"
				code={`unit Point(f64 x, f64 y) {
\tf64 len => ($x ** 2 + $y ** 2) ** 0.5

\top +(Point other) -> Point
\t\tPoint($x + other.x, $y + other.y)
}

fun main {
\tPoint a(3.0, 4.0)
\tPoint b(1.0, 2.0)
\tPoint c = a + b
\tprintln(f"len = \${c.len:.2f}")   // len = 5.00
}`}
			/>
			<p>
				<code>$x</code> refers to the primary field, <code>=&gt; </code> declares a computed property and{" "}
				<code>op +</code> adds an operator. Units are value types, so <code>a</code> is not mutated.
			</p>

			<h2 id="tests">Write a test</h2>
			<CodeBlock
				filename="src/main.kern"
				code={`#[test]
fun point_length() {
\tPoint p(3.0, 4.0)
\tassert(p.len == 5.0)
}`}
			/>
			<CodeBlock language="bash" showLineNumbers={false} code={`kernc test`} />
			<p>
				<code>#[test]</code> functions are collected by the test runner. Property-based tests are available via{" "}
				<code>kern.test.for_all</code>.
			</p>

			<h2 id="repl">Try the REPL</h2>
			<p>
				<code>kernc repl</code> starts an interactive console for quick experiments. Expressions print their
				value, statements are remembered, and the usual compiler diagnostics appear immediately:
			</p>
			<CodeBlock
				language="bash"
				showLineNumbers={false}
				code={`$ kernc repl
kern> 6 * 7
42
kern> 42 + 1
43
kern> :quit`}
			/>
			<ul>
				<li>
					<code>:help</code> prints the list of REPL commands.
				</li>
				<li>
					<code>:cancel</code> interrupts a long-running evaluation without losing the session.
				</li>
				<li>
					<code>:quit</code> (or Ctrl+D) leaves the REPL.
				</li>
			</ul>

			<h2 id="release">Build a release</h2>
			<CodeBlock
				language="bash"
				showLineNumbers={false}
				code={`kernc build -p release .\nkernc build --native .          # NativeAOT or single-file host\nkernc wasm .                    # WebAssembly component`}
			/>
			<p>
				The release build writes <code>.kbc</code> artifacts under <code>dist/</code>. Native publication falls back
				to a self-contained host when the program uses features that AOT cannot support, and prints the reason.
			</p>
		</>
	);
}
