import { CodeBlock } from "../../../components/ui/code-block";

export function Body() {
	return (
		<>
			<h2 id="declaration">Declaration</h2>
			<p>
				<code>unit</code> declares a value type. Constructor parameters become fields; fields and methods can
				also be written explicitly.
			</p>
			<CodeBlock
				code={`unit Point(f64 x, f64 y)

unit Counter(i32 value) {
fun bump -> i32
	value + 1
}`}
			/>
			<p>
				Construct with the type name: <code>Point p(10.0, 20.0)</code>. Units do not support inheritance;
				composition and unions cover that ground.
			</p>

			<h2 id="value-semantics">Value semantics</h2>
			<p>Assignment copies the value, so mutating one unit never changes another.</p>
			<CodeBlock
				code={`Point a(1.0, 2.0)
Point b = a
b.x = 5.0
println(a.x)   // 1
println(b.x)   // 5`}
			/>
			<p>
				The same rule applies through member chains: each intermediate unit is copied, modified and written
				back to its owner, while class links in the chain are modified in place. Writing through a get-only
				property, an immutable unit, or a temporary is a compile error rather than a silently lost write.
			</p>

			<h2 id="properties">Computed properties</h2>
			<CodeBlock
				code={`unit Point(f64 x, f64 y) {
f64 length => (x ** 2 + y ** 2) ** 0.5

fun scaled(f64 k) -> f64
	length * k
}`}
			/>
			<p>
				<code>=&gt;</code> is the expression form; a <code>get</code> block works when the body needs statements.
				Units also receive <code>to_str()</code> automatically, printing field names and values.
			</p>

			<h2 id="operators">Operators</h2>
			<p>Operators are declared with <code>op</code>; <code>$</code> is the receiver when a name would conflict.</p>
			<CodeBlock
				code={`unit Vec(i32 x, i32 y) {
op +(Vec other) -> Vec
	Vec(x + other.x, y + other.y)

op [](i32 i) -> i32
	match i { 0 => x; _ => y }
}`}
			/>
			<p>
				<code>op []=</code> declares an indexer setter, and built-in lists, arrays and dictionaries have their own
				indexing rules with negative indices and slicing.
			</p>

			<h2 id="generics">Generics and immutability</h2>
			<CodeBlock
				code={`unit Box<T>(T value)
unit! FrozenPoint(i32 x, i32 y)`}
			/>
			<p>
				A generic unit works with the usual <code>&lt;T&gt;</code> arguments. <code>unit!</code> is the immutable
				form: it keeps value semantics, structural equality and patterns, implicitly converts to <code>unit</code>,
				but cannot convert back.
			</p>

			<h2 id="matching">Matching</h2>
			<p>
				Units participate in <code>match</code> directly. A single unit type is not treated as exhaustive by
				the coverage checker, so keep a <code>_</code> branch unless the subject is a union with every variant
				covered.
			</p>
			<CodeBlock
				code={`match point {
Point(var x, var y) => println(f"x = \${x}, y = \${y}")   // x = 1, y = 2 for Point(1.0, 2.0)
_ => println("not a point")   // not a point for other values
}`}
			/>
			<p>
				<code>===</code> compares identity, while <code>==</code> compares field values. A copy is structurally
				equal but not identical.
			</p>

			<h2 id="formatting">Printing and formatting</h2>
			<p>
				A unit receives <code>to_str()</code> automatically. It prints the type name and the fields in declaration
				order, which makes logs readable without hand-written formatting. Interpolation uses the same output.
			</p>
			<CodeBlock
				code={`unit Point(f64 x, f64 y)

fun main {
Point a(1.0, 2.0)
println(a)                 // Point(x=1, y=2)
println(f"p = \${a}")      // p = Point(x=1, y=2)
println(a.to_debug())      // Point(x=1, y=2)
}`}
			/>
			<p>
				<code>to_str()</code> leaves top-level strings and characters unquoted, while <code>to_debug()</code>{" "}
				quotes them. Inside fields, lists, tuples and dictionaries nested strings are always quoted.
			</p>

			<h2 id="identity">Equality and identity</h2>
			<p>
				<code>==</code> compares the fields. <code>===</code> compares identity: it is true only for the same value,
				so a copy is equal but not identical. The distinction becomes visible as soon as a unit is copied,
				passed to a function or stored next to its original.
			</p>
			<CodeBlock
				code={`unit Point(f64 x, f64 y)

fun main {
Point a(1.0, 2.0)
Point b = a
println(a == b)    // true
println(a === b)   // false
}`}
			/>
			<p>
				<code>unit!</code> keeps structural equality and patterns while making the value immutable, so equality and
				identity behave the same way for the frozen form.
			</p>
		</>
	);
}
