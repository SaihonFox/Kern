import { Link } from "react-router-dom";
import { CodeBlock } from "../../../components/ui/code-block";
import { helloCode } from "../shared";

export function Body() {
	return (
		<>
			<h2 id="create">Create a project</h2>
			<CodeBlock
				language="bash"
				showLineNumbers={false}
				code={`kernc new app hello  # hello/build.kern and hello/src/main.kern\ncd hello\nkernc run .          # Привет, мир!`}
			/>
			<p>
				<code>kernc new</code> creates <code>src/main.kern</code> and{" "}
				<code>build.kern</code>. Plain folders work too — the CLI follows conventions when there is no build script.
			</p>

			<h2 id="first-program">First program</h2>
			<p>Replace the template in <code>src/main.kern</code> and run <code>kernc run .</code> again.</p>
			<CodeBlock code={helloCode} filename="src/main.kern" />
			<p>
				<code>fun main</code> is the entry point. String interpolation uses <code>f"…"</code>. In a format expression, <code>{"${value:.2f}"}</code> prints two decimals.
			</p>

			<h2 id="args">Pass arguments</h2>
			<p>
				A program that needs command-line input declares <code>main(list&lt;str&gt; args)</code>. The list holds
				only the program's own arguments, not the compiler flags:
			</p>
			<CodeBlock
				filename="src/main.kern"
				code={`fun main(list<str> args) {
\tloop var arg in args {
\t\tprintln(f"arg = \${arg}")  // arg = --verbose, then arg = input.txt
\t}
}`}
			/>
			<CodeBlock
				language="bash"
				showLineNumbers={false}
				code={`kernc run . -- --verbose input.txt\n# arg = --verbose\n# arg = input.txt`}
			/>
			<p>
				Everything after <code>--</code> is forwarded untouched, so flags that belong to the program are never
				parsed by <code>kernc</code>. Without an explicit <code>--</code>, the CLI would treat{" "}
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
\tprintln(f"len = \${c.len:.2f}")   // len = 7.21
}`}
			/>
			<p>
				<code>$x</code> refers to the primary field, <code>=&gt; </code> declares a computed property and{" "}
				<code>op +</code> adds an operator. Units are value types, so <code>a</code> is not mutated.
			</p>

			<h2 id="tests">Write a test</h2>
			<p>Append this function below <code>main</code> in the point example.</p>
			<CodeBlock
				filename="src/main.kern"
				code={`#[test]
fun point_length() {
\tPoint p(3.0, 4.0)
\tassert(p.len == 5.0)
}`}
			/>
			<CodeBlock language="bash" showLineNumbers={false} code={`kernc test .  # тестов: 1, успешно: 1, ошибок: 0`} />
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
					<code>:cancel</code> discards unfinished multiline input.
				</li>
				<li>
					<code>:quit</code> (or Ctrl+D) leaves the REPL.
				</li>
			</ul>

			<h2 id="release">Build a release</h2>
			<CodeBlock
				language="bash"
				showLineNumbers={false}
				code={`kernc build -O2 .               # out/hello.kbc\nkernc build --native .          # dist/native/hello (.exe on Windows)\nkernc wasm .                    # dist/wasm/hello.wasm (WASI Preview 2)\nkernc wasm --target browser .   # dist/wasm/hello/`}
			/>
			<p>
				The optimised build writes <code>out/hello.kbc</code>.
				For the other targets, check the <Link to="/docs/native-aot">NativeAOT prerequisites</Link> and the{" "}
				<Link to="/docs/wasm">WASI and browser instructions</Link>.
			</p>
		</>
	);
}
