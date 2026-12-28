import { CodeBlock } from "../../../components/ui/code-block";

export function Body() {
	return (
		<>
			<h2 id="match">match</h2>
			<p>
				<code>match</code> evaluates branches top to bottom and returns the value of the first match. Separate
				branches with newlines, or with <code>;</code> for a one-line match.
			</p>
			<CodeBlock
				code={`match code {
200 => "OK"
404 => "Not found"
_ => "Other"
}

match x { 1 => "one"; 2 => "two"; _ => "other" }`}
			/>
			<p>
				<code>_</code> is the catch-all pattern. A match that does not cover every value produces warning{" "}
				<code>KRN2110</code> and panics with <code>MatchFail</code> if it ever meets one.
			</p>

			<h2 id="guards">Guards</h2>
			<p>
				<code>if</code> after a pattern is a guard: the branch is taken only when the condition holds, and a
				guarded branch never counts as exhaustive.
			</p>
			<CodeBlock
				code={`match score {
n if n >= 90 => "A"
n if n >= 75 => "B"
_ => "C"
}`}
			/>
			<p>
				A <code>match</code> without a subject is a chain of conditions:
			</p>
			<CodeBlock
				code={`match {
x > 0 => "positive"
x < 0 => "negative"
_ => "zero"
}`}
			/>

			<h2 id="regex">Regex captures</h2>
			<p>
				Use <code>x"…"</code> to search a string. Add anchors to match the entire input.
				Append <code>(m)</code> to use the first <code>regex_match</code> in a guard or branch.
			</p>
			<CodeBlock code={`fun classify(str text) -> str match text {
	x"^[0-9]+$" => "number"
	x"^(?<word>[a-z]+)$"(m) if m.len > 1 => m.group("word")!
	_ => "other"
}`} />
			<p>
				For <code>"kern"</code> the second branch returns <code>"kern"</code>. A single letter fails the guard.
				Non-string values fall through. The compiler rejects invalid constant patterns with <code>KRN2101</code>.
				You can also bind a match in a condition such as <code>text is x"^a+"(m) &amp;&amp; m.len == 2</code>.
			</p>

			<h2 id="scan">Typed string captures</h2>
			<p>
				Use <code>scan</code> when the entire input must fit a fixed template. Each placeholder reads a{" "}
				<code>str</code>, <code>i32</code>, <code>i64</code>, <code>f64</code> or <code>bool</code>.
				Separate adjacent captures with literal text. Kern splits at the first occurrence of that separator.
			</p>
			<CodeBlock code={`fun sum(str text) -> i32 match text {
	scan("{},{}", i32 x, i32 y) => x + y
	_ => 0
}

fun main() {
	println(sum("12,3"))   // 15
	println(sum("12,x"))   // 0
}`} />
			<p>
				The first call prints 15. In the second call the conversion of <code>"x"</code> to an integer fails,
				so matching continues and the fallback returns 0. Successful captures are in scope in both the guard and the branch.
			</p>

			<h2 id="types">Types and unions</h2>
			<CodeBlock
				code={`type Id = [str, i32]

match id {
str s => s
i32 n => n.to_str()
}`}
			/>
			<p>
				Type patterns bind the value with the narrowed type. A <code>_</code> branch is required unless the union
				or nullable type is completely covered.
			</p>

			<h2 id="ranges">Ranges</h2>
			<p>
				Integer and <code>char</code> ranges are inclusive with <code>..=</code> and half-open with{" "}
				<code>..</code>. Omit a bound for an open range, such as <code>18..</code>. The compiler checks coverage for bounded integer domains.
			</p>
			<CodeBlock
				code={`match letter {
'a'..='z' => "lowercase"
'A'..='Z' => "uppercase"
_ => "other"
}

match n {
1..=5 => "small"
_ => "large"
}`}
			/>

			<h2 id="or">Or-patterns</h2>
			<p>
				Alternatives are separated by <code>|</code>. Every alternative must bind the same names with the same
				types.
			</p>
			<CodeBlock
				code={`match status {
200 | 201 | 204 => "success"
400 | 404 => "client error"
_ => "other"
}`}
			/>

			<h2 id="lists">List patterns</h2>
			<p>
				A list pattern matches <code>list</code> and <code>array</code> values of a compatible length. One rest
				pattern (<code>..</code> or <code>..name</code>) may appear anywhere.
			</p>
			<CodeBlock
				code={`match parts {
[] => "empty"
[first, ..rest] => f"first = \${first}, rest = \${rest.len}"
_ => "other"
}`}
			/>
			<p>
				<code>..name</code> binds a copy of the remaining elements; <code>..</code> ignores them. List patterns
				never make a match exhaustive on their own, so the <code>_</code> branch stays even when the lengths look
				covered.
			</p>

			<h2 id="dictionaries">Dictionary patterns</h2>
			<p>Match required keys and bind the remaining entries with <code>..other</code>. A missing key sends the input to the next branch.</p>
			<CodeBlock code={`fun endpoint(dict<str, str> config) -> str match config {
	["host": address, "port": port, ..other] => f"\${address}:\${port}"
	_ => "missing"
}`} />

			<h2 id="tuples">Tuple patterns</h2>
			<CodeBlock
				code={`match pair {
(0, var y) => f"y = \${y}"
(var x, var y) => f"x = \${x}"
}`}
			/>
			<p>
				A tuple pattern of only bindings and <code>_</code> covers the whole type and acts as an unconditional
				branch.
			</p>

			<h2 id="structural">Structural patterns</h2>
			<p>
				Unit fields can be matched by name, with <code>..</code> ignoring the remaining fields. The same patterns
				work on the right side of <code>is</code>.
			</p>
			<CodeBlock
				code={`match point {
Point(x: 0.0, y: var y) => f"on the y axis at \${y}"
Point(var x, var y) => f"at \${x}, \${y}"
_ => "no match"
}

if value is Point(x: var x, y: var y) {
println(f"point at \${x}, \${y}")   // point at 1, 2 for Point(1.0, 2.0)
}`}
			/>
			<p>
				A unit pattern does not count as exhaustive by itself, so add <code>_</code> unless the subject is a
				fully covered union.
			</p>

			<h2 id="results">Results and options</h2>
			<p>
				<code>result&lt;T, E&gt;</code> is an ordinary union of <code>Ok&lt;T&gt;</code> and{" "}
				<code>Err&lt;E&gt;</code>, so a result is matched like any other value and the compiler checks that both
				sides are handled. A nullable <code>T?</code> is covered by a <code>nil</code> branch plus a type branch.
			</p>
			<CodeBlock
				code={`fun parse(i32 n) -> result<i32, str> {
if n < 0 { ret Err("negative") }
Ok(n * 2)
}

match parse(-1) {
Ok(value) => println(f"value = \${value}")   // skipped here, value = 6 for parse(3)
Err(reason) => println(f"error = \${reason}")   // error = negative
}

str? nickname = nil
match nickname {
nil => println("anonymous")   // anonymous
str name => println(name)   // skipped here, Anna for nickname = "Anna"
}`}
			/>
			<p>
				Because the subject is fully covered, neither match needs a <code>_</code> branch. A union with only some
				variants handled, or a single unit or list pattern, still requires one.
			</p>

			<h2 id="coverage">Coverage</h2>
			<p>
				The compiler checks that a match with a subject covers every value and reports unreachable branches.
				Warnings never change branch order.
			</p>
			<ul>
				<li>
					<code>KRN2110</code> — the match may miss a value.
				</li>
				<li>
					<code>KRN2111</code> — this branch is unreachable.
				</li>
				<li>
					<code>KRN2112</code> — the pattern type is incompatible with the subject.
				</li>
				<li>
					<code>KRN2113</code> — malformed structural or list pattern.
				</li>
				<li>
					<code>KRN2115</code> — or-pattern alternatives bind different names or types.
				</li>
			</ul>
		</>
	);
}
