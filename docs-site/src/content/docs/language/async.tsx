import { Alert } from "../../../components/ui/alert";
import { CodeBlock } from "../../../components/ui/code-block";

export function Body() {
	return (
		<>
			<h2 id="tasks">Tasks</h2>
			<p>
				<code>async fun</code> declares a function whose outside type is <code>task&lt;T&gt;</code>. Calling it
				starts the body in its own state until the first <code>await</code> and returns immediately.
			</p>
			<CodeBlock
				code={`async fun load(i32 id) -> str {
// I/O here
f"user #\${id}"
}`}
			/>

			<h2 id="await">await</h2>
			<p>
				<code>await</code> is allowed only inside an async function, requires a <code>task&lt;T&gt;</code>, and
				yields <code>T</code>. Awaiting a task that is already finished returns at once; otherwise the scheduler
				resumes the state.
			</p>
			<CodeBlock
				code={`async fun main {
str name = await load(7)
println(name)   // user #7
}`}
			/>
			<p>
				Sequential awaits run in order. A panic inside an async body surfaces when the task is awaited, and{" "}
				<code>async loop</code> iterates <code>async_iter&lt;T&gt;</code>. Combinators such as{" "}
				<code>all</code>, <code>race</code>, <code>timeout</code> and <code>retry</code> live in{" "}
				<code>kern.tasks</code>.
			</p>

			<h2 id="combinators">Combinators</h2>
			<p>
				<code>kern.tasks</code> supplies the usual ways to combine tasks. <code>all</code> waits for every task
				and returns the results in order, <code>any</code> returns the first success, <code>race</code> the first
				completion, <code>settled</code> the outcomes of all, and <code>select</code> the first finished among
				several. <code>timeout</code> and <code>retry</code> wrap a task factory.
			</p>
			<CodeBlock
				code={`use kern.tasks[tasks]

async fun work(i32 ms, i32 value) -> i32 {
await delay(ms)
value
}

async fun main {
println(await tasks.all([work(10, 1), work(5, 2)]))   // [1, 2]
match await tasks.timeout(work(500, 9), 10) {
	Ok(value) => println(f"value = \${value}")   // value = 9 if the task finishes in time
	Err(reason) => println(f"timeout: \${reason}")   // timeout: таймаут
}
}`}
			/>
			<p>
				A timeout surfaces as <code>Err</code>, so the caller decides whether to retry, report or ignore.{" "}
				<code>tasks.run</code> starts a task without awaiting it.
			</p>

			<h2 id="cancellation">Cancellation</h2>
			<p>
				A <code>cancel_token</code> is passed explicitly into a task. <code>check()</code> stops the task if
				cancellation was requested, <code>delay(ms)</code> waits cooperatively, and <code>cancel_after(ms)</code>{" "}
				cancels on a timer. Nothing is cancelled behind the program's back.
			</p>
			<CodeBlock
				code={`use kern.tasks[cancel_token]

async fun ticker(cancel_token tok) {
loop {
	tok.check()
	await tok.delay(10)
}
}

async fun main {
var tok = cancel_token()
var t = ticker(tok)
tok.cancel_after(20)
await delay(60)
println(f"cancelled = \${tok.cancelled}, failed = \${t.failed}")   // cancelled = true, failed = true
}`}
			/>
			<p>
				<code>tok.cancelled</code> reports the request; <code>t.failed</code> reports that the task ended
				abnormally, and cancellation counts as a failure. A parent can therefore await a task and inspect the
				outcome without exceptions.
			</p>

			<h2 id="channels">Channels and pipes</h2>
			<p>
				<code>channel&lt;T&gt;</code>, <code>pipe&lt;T&gt;</code> and <code>shared&lt;T&gt;</code> move values or
				share state between tasks. A pipe has a capacity, <code>send</code> blocks when it is full, and{" "}
				<code>close()</code> ends the stream so consumers finish.
			</p>
			<CodeBlock
				code={`use kern.tasks[tasks, pipe]
use kern.pipes[pipe_stream]

async fun main {
var p = pipe<i32>(2)
_ = tasks.run(async fun {
	loop i32 i in 0..3 await p.send(i)
	p.close()
})
async loop var x in pipe_stream(p)
	println(x)   // 0, 1, 2 on separate lines
}`}
			/>
			<p>
				<code>async loop</code> consumes an <code>async_iter&lt;T&gt;</code>; <code>pipe_stream</code> adapts a
				pipe to one. <code>shared&lt;T&gt;</code> holds a value behind a lock, and <code>event&lt;T&gt;</code>{" "}
				notifies subscribers.
			</p>

			<h2 id="main">Async main</h2>
			<p>
				<code>main</code> may be synchronous or async, with no parameters or a single{" "}
				<code>list&lt;str&gt;</code> of command-line arguments. For an async main the CLI waits for the task.
			</p>
			<CodeBlock
				code={`async fun main(list<str> args) {
println(f"args = \${args.len}")   // args = 0 without arguments
}`}
			/>

			<h2 id="result">result</h2>
			<p>
				Expected failures use <code>result&lt;T, E&gt;</code>, a union of the built-in variants{" "}
				<code>Ok&lt;T&gt;</code> and <code>Err&lt;E&gt;</code>. There are no exceptions and no{" "}
				<code>try/catch</code>.
			</p>
			<CodeBlock
				code={`fun checked_div(i32 a, i32 b) -> result<i32, str> {
if b == 0 {
	ret Err("division by zero")
}
Ok(a / b)
}

match checked_div(10, 0) {
Ok(value) => println(f"value = \${value}")   // skipped here, value = 5 for checked_div(10, 2)
Err(reason) => println(f"error: \${reason}")   // error: division by zero
}`}
			/>
			<p>
				<code>Ok</code> and <code>Err</code> are ordinary constructors and patterns. Labelled arguments{" "}
				<code>result&lt;T[ok], E[error]&gt;</code> restrict a result to types that inherit the <code>ok</code> or{" "}
				<code>error</code> marker.
			</p>

			<h2 id="panic">panic and never</h2>
			<p>
				<code>panic(message)</code> aborts the program and has type <code>never</code>, so it can stand in for
				any value.
			</p>
			<CodeBlock
				code={`fun must_div(i32 a, i32 b) -> i32 {
match checked_div(a, b) {
	Ok(value) => value
	Err(reason) => panic(reason)
}
}`}
			/>
			<p>
				<code>never</code> covers <code>panic</code>, <code>exit</code>, <code>ret</code>, <code>stop</code> and{" "}
				<code>next</code>; code after such an expression is reported as unreachable.
			</p>

			<h2 id="dropped">Dropped results</h2>
			<p>
				A <code>result</code> or <code>task</code> used as a statement produces warning <code>KRN2305</code>:
				forgetting to handle it is almost always a bug.
			</p>
			<CodeBlock
				code={`checked_div(10, 2)       // warning KRN2305
_ = checked_div(10, 2)   // explicit discard`}
			/>
			<Alert variant="warning" title="Handle or discard explicitly">
				Use <code>_ =</code> when the value is intentionally ignored, or return, assign or pass it on. The
				warning disappears as soon as the value is used.
			</Alert>
		</>
	);
}
