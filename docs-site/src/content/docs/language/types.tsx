import { CodeBlock } from "../../../components/ui/code-block";

export function Body() {
	return (
		<>
			<h2 id="primitives">Primitives</h2>
			<p>
				Kern has fixed-width numbers, text, booleans and the empty <code>void</code> type. Unsuffixed literals
				adapt to the expected numeric type; suffixed literals keep their exact type.
			</p>
			<CodeBlock
				filename="types.kern"
				code={`i32 count = 42
u8 mask = 0b1010_0101
f64 ratio = 0.5
str greeting = "hello"
char letter = 'k'
bool ready = true`}
			/>
			<ul>
				<li>
					<strong>Integers:</strong> <code>i8</code> to <code>i64</code> and <code>u8</code> to <code>u64</code>.
					Bitwise operators apply to integers only; shifts keep the type of the left operand.
				</li>
				<li>
					<strong>Floats:</strong> <code>f16</code>, <code>f32</code>, <code>f64</code>. Unsuffixed float
					literals are <code>f64</code>.
				</li>
				<li>
					<strong>Text:</strong> <code>str</code> and <code>char</code>. Lengths and indices count UTF-16 code
					units; graphemes are available through <code>graphemes()</code> and friends.
				</li>
				<li>
					<strong>Special:</strong> <code>void</code> has no value, <code>never</code> is the result of{" "}
					<code>panic</code>, <code>ret</code> and other diverging expressions, and is compatible with every
					type.
				</li>
			</ul>

			<h2 id="strings">Strings and text</h2>
			<p>
				<code>str</code> is a sequence of UTF-16 code units with a rich method set: indexing, slicing, case
				conversion, splitting, joining, padding and searching. Indices count code units; use the grapheme helpers
				when a character may be composed of several units.
			</p>
			<CodeBlock
				filename="strings.kern"
				code={`str title = "Kern Language"
println(title.len)                  // 13
println(title[0..4])                // Kern
println(title.split(" "))           // ["Kern", "Language"]
println(["a", "b"].join("-"))       // a-b
println("Kern" in title)            // true
println(title.pad_left(16, '.'))    // ...Kern Language`}
			/>
			<p>
				Slices with <code>..</code> are half-open, negative indices count from the end, and every value has{" "}
				<code>to_str()</code> plus <code>to_debug()</code>, which quotes strings. String literals support
				interpolation with <code>f"…"</code> and .NET-style formats after a colon.
			</p>

			<h2 id="collections">Collections</h2>
			<p>
				Collection literals can be written without a type when the expected type is known, or with an explicit
				element type. An untyped <code>[1, 2, 3]</code> is always a <code>list</code>; an expected{" "}
				<code>array&lt;T&gt;</code> turns a typed<span> </span>
				<code>&lt;T&gt;[…]</code> literal into an array.
			</p>
			<CodeBlock
				filename="collections.kern"
				code={`list<i32> numbers = <i32>[1, 2, 3]
array<i32> fixed = <i32>[4, 5, 6]
dict<str, i32> scores = <str: i32>["ada": 10, "lin": 7]
list<i32> more = [..numbers, 4, 5]`}
			/>
			<p>
				<code>..expr</code> spreads another list or array into a list literal; the result is a copy. Empty
				literals (<code>[]</code>, <code>&lt;i32&gt;[]</code>) need an expected type. Beyond <code>list</code>,{" "}
				<code>array</code> and <code>dict</code>, the standard library adds <code>seq&lt;T&gt;</code> (lazy),{" "}
				<code>span&lt;T&gt;</code> (stack-only view), and frozen collections, which support the common read
				protocol (<code>len</code>, <code>is_empty</code>, <code>in</code>, <code>iter</code>, <code>to_list</code>).
			</p>

			<p>Use a trailing condition to include a value or spread only when needed. A skipped element is never evaluated.</p>
			<CodeBlock code={`fun main {
	var enabled = true
	var extra = [3, 4]
	var numbers = [1, 2 if enabled, ..extra if enabled]
	var doubled = numbers.map(fun(x) -> i32 x * 2)
	println(doubled[3])
	var indices = 4..=0:-2
	println("abcde"[indices])
	println("abcde"[::-1])
}`} />
			<p>The lambda infers its parameter type from the list. The reusable range selects <code>eca</code> and the reverse slice returns <code>edcba</code>.</p>

			<h2 id="tuples">Tuples</h2>
			<p>Tuples group values; fields are positional or named, and destructuring uses the same syntax as literals.</p>
			<CodeBlock
				filename="tuples.kern"
				code={`(i32, str) pair = (10, "hello")
(i32 x, i32 y) point = (1, 2)
(i32 a, str b) = pair
(i32 lo, i32 hi) bounds = (lo = 1, hi = 10)`}
			/>
			<p>
				Named literals take their names from the expected type, or from the literal when the type is unnamed.
				In <code>(width, height, size = width * height)</code>, the first two names come from the variables. Use <code>_</code> to skip a component during destructuring.
			</p>

			<h2 id="unions">Union types</h2>
			<p>
				A union alias lists types that a value may hold; the variants are ordinary types, usually units, and{" "}
				<code>match</code> selects the actual one.
			</p>
			<CodeBlock
				code={`unit Circle(f64 radius)
unit Rect(f64 w, f64 h)
type Shape = [Circle, Rect]

match shape {
Circle c => 3.14159 * c.radius ** 2
Rect r => r.w * r.h
}`}
			/>
			<p>
				Aliases can be generic: <code>type Option&lt;T&gt; = [Some&lt;T&gt;, Nothing]</code> composes existing
				variants and substitutes the argument. A union never creates a new constructor — construction and
				patterns use the variant names.
			</p>

			<h2 id="aliases">Union aliases</h2>
			<p>
				<code>type</code> names a union of already declared types — most often <code>unit</code> variants.
				The alias adds no constructor and no new identity: the variants stay ordinary types and are created
				through their own names.
			</p>
			<CodeBlock
				code={`unit Circle(f64 radius)
unit Rect(f64 w, f64 h)

type Shape = [Circle, Rect]

fun area(Shape shape) -> f64
match shape {
	Circle c => 3.14159 * c.radius ** 2
	Rect r => r.w * r.h
}

fun main {
println(area(Rect(2.0, 3.0)))     // 6
}`}
			/>
			<p>
				A generic alias works the same way: <code>type Option&lt;T&gt; = [Some&lt;T&gt;, Nothing]</code>{" "}
				lists units declared separately and passes <code>T</code> through, so <code>Option&lt;i32&gt;</code>{" "}
				works everywhere the alias is expected. <code>type</code> only names unions; it cannot rename a
				primitive. To create a distinct type with its own fields and methods, declare a <code>unit</code>.
			</p>

			<h2 id="null">Null safety</h2>
			<p>
				<code>T?</code> is the nullable form of <code>T</code>. <code>nil</code> is an explicit nullable value,
				while <code>none</code> is the uninitialized value and is allowed for any type.
			</p>
			<CodeBlock
				filename="nullable.kern"
				code={`str? nickname = nil
i32 width = nickname?.len ?: 0

if nickname != nil {
println(nickname.len)   // narrowed to str
}

i32 forced = nickname!.len  // asserts non-nil, panics otherwise`}
			/>
			<ul>
				<li>
					<code>receiver?.member</code> and <code>receiver?.method()</code> return <code>nil</code> when the
					receiver is <code>nil</code>.
				</li>
				<li>
					<code>value ?: fallback</code> replaces both <code>nil</code> and <code>none</code> with a default.
				</li>
				<li>
					Comparing with <code>!= nil</code> narrows the type inside the branch; postfix <code>!</code> asserts
					non-nil.
				</li>
			</ul>

			<p>
				Safe indexing and safe conversion both return a nullable result. Assign a fallback with <code>?:=</code> only if the result is absent.
			</p>
			<CodeBlock code={`fun port(dict<str, str> config) -> i32 {
	i32? value = config?["port"]:?>i32
	value ?:= 8080
	value!
}`} />

			<h2 id="conversions">Conversions</h2>
			<p>
				The postfix <code>:&gt;</code> operator converts explicitly: numbers truncate toward zero, narrowing
				integers keep the low bits, and types are checked at runtime for classes and units. User-defined
				conversions are declared with <code>op Target.:&gt;(Source value)</code>.
			</p>
			<CodeBlock
				code={`f64 ratio = 3.9
i32 whole = ratio:>i32        // 3
str text = 54:>str            // "54"
str label = f"pi = \${3.14159:.2f}"`}
			/>
			<p>
				Every value has <code>to_str()</code>; <code>to_debug()</code> additionally quotes top-level strings.
				Interpolation uses <code>f"…"</code> with .NET-style formats, and a literal <code>${"{"}</code> in text
				is escaped as <code>\${"{"}</code>.
			</p>

			<h2 id="functions">Functions and lambdas</h2>
			<p>
				Defaults may use earlier parameters. In <code>fun area(i32 width, i32 height = width) -&gt; i32 width * height</code>,
				the call <code>area(width: 5)</code> returns 25. The width expression runs only once.
			</p>
			<p>
				Functions are values. A function type is written <code>fun(A) -&gt; B</code>, and a lambda is{" "}
				<code>fun(A a) -&gt; B expr</code>. Both can be passed as arguments, stored in variables and returned from
				other functions.
			</p>
			<CodeBlock
				code={`fun apply(fun(i32) -> i32 f, i32 value) -> i32
f(value)

fun main {
fun(i32) -> i32 double = fun(i32 n) -> i32 n * 2
println(apply(double, 21))        // 42
println([1, 2, 3].map(double))    // [2, 4, 6]
}`}
			/>
			<p>
				Collection methods such as <code>map</code> take a function, so lambdas compose with lists, arrays,
				dictionaries and sequences. Overloads are resolved by the argument types, and a function can call itself
				recursively by name.
			</p>
		</>
	);
}
