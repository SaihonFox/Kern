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

			<h2 id="percentages">Percentage arithmetic</h2>
			<p>
				Use <code>+%</code> or <code>-%</code> to adjust a base amount, <code>*%</code> to take a share
				and <code>/%</code> to recover the whole from a share. For integers, Kern truncates the final
				result toward zero. For example, <code>99 -% 5</code> gives 94.
			</p>
			<CodeBlock code={`fun main() {
	var price = 200
	price +%= 10
	println(price)   // 220
	var half = price *% 50
	println(half)   // 110
	println(half /% 50)   // 220
}`} />
			<p>The price rises to 220. Its 50% share is 110, and dividing that share by 50% gives 220 again.</p>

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

			<h2 id="format">Bytes and formatting</h2>
			<CodeBlock code={`fun main() {
	var data = b"Я\\xFF"
	println(data.len)   // 3
	var arrow = "\\N{RIGHTWARDS ARROW}"
	var precision = 2
	var speed = 2.5
	println(f"speed \${arrow} \${speed:.{precision}f}")   // speed → 2.50
}`} />
			<p>
				The byte string produces a <code>list&lt;u8&gt;</code> of length 3. The letter Я takes two UTF-8 bytes
				and <code>\xFF</code> adds one raw byte. A Unicode name in a string supplies the arrow in{" "}
				<code>speed → 2.50</code>. Integer variables can set precision (0–999) and width (0–1,000,000).
				A custom instance method <code>fun to_str(str spec) -&gt; str</code> receives the format specifier
				when you interpolate a user-defined value.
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
	println(doubled[3])   // 8
	var indices = 4..=0:-2
	println("abcde"[indices])   // eca
	println("abcde"[::-1])   // edcba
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
println(nickname.len)   // skipped for nil, prints 4 for "Anna"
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

			<h2 id="updates">Copies and change events</h2>
			<CodeBlock code={`type City(str name)
type Trip(str title, City destination) {
	#[observable] i32 days { get; set } = 1
	#[memo(days)] i32 hours => days * 24
}

fun main() {
	var original = Trip("A", City("Perm"))
	var title = "B"
	var trip = original:{ title:, destination.name = "Tula" }
	println(original.destination.name)   // Perm
	println(trip.destination.name)   // Tula
	trip.days_changed += fun((i32 old_value, i32 new_value) change) {
		println(change.new_value)   // 2 (when trip.days is assigned below)
	}
	println(trip.hours)   // 24
	trip.days = 2
	println(trip.hours)   // 48
}`} />
			<p>
				<code>title:</code> takes the local variable of the same name. The nested update copies the destination,
				so the first two lines print Perm and Tula. Updates that share a path copy its common part once.
				You cannot replace a whole object and one of its fields in the same update.
			</p>
			<p>
				On a <code>type</code> instance, <code>#[observable]</code> raises a change event only when a value
				changes after initialization. The handler prints 2. <code>#[memo(days)]</code> caches the computed
				hours per instance. The two reads give 24 and 48 because the dependency changed.
			</p>

			<h2 id="json">Derived JSON</h2>
			<CodeBlock code={`use kern.derive[derive]
use kern.derive.protocols[json]
use kern.json[json_name, json_ignore, json_skip_nil]

#[derive(json(pretty = true))]
type Profile(#[json_name("fullName")] str name, #[json_skip_nil] str? nick,
	#[json_ignore] str secret = "hidden")

fun main() {
	println(Profile("Anna", nil).to_json())   // {
	//   "fullName": "Anna"
	// }
}`} />
			<p>
				The generated method prints indented JSON with one key, <code>fullName</code>. The reader uses the
				same name. A nil nickname is omitted on write. The ignored field is skipped in both directions
				and gets its default when reading. Defaults may reference earlier constructor parameters.
				These options apply to the generated methods. Calling <code>json.to_str</code> or{" "}
				<code>json.from_str</code> directly bypasses them.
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
			<h2 id="contracts">Named arguments and contracts</h2>
			<CodeBlock code={`#[unit("m/s"), requires(time > 0.0), ensures(result >= 0.0)]
fun speed(#[unit("m")] f64 distance, #[named] #[unit("s")] f64 time) -> f64 distance / time

fun main() {
	var time = 4.0
	println(speed(10.0, time:))   // 2.5
}`} />
			<p>
				<code>#[named]</code> requires the argument name. Here <code>time:</code> means <code>time: time</code>.
				The call returns 2.5 metres per second. Known incompatible dimensions fail at compile time.
				Convert scales explicitly before passing values.
			</p>
			<p>
				<code>requires</code> checks the inputs on entry. <code>ensures</code> checks the computed{" "}
				<code>result</code> on every normal return. The compiler catches some constant violations.
				A failed runtime check raises a panic with the function name and condition.
			</p>
			<CodeBlock code={`#[conditional("debug")]
fun trace(bool ok, #[caller_expr("ok")] str expr, #[caller_name] str caller) {
	println(f"\${caller}: \${expr} = \${ok}")   // main: 2 + 2 == 4 = true (debug only)
}

fun main() {
	trace(2 + 2 == 4)
}`} />
			<p>
				Include <code>debug</code> in the comma-separated <code>KERN_CONDITIONS</code> environment variable
				at compile time to print the caller, expression text and value. Omitted <code>#[caller_file]</code> and{" "}
				<code>#[caller_line]</code> arguments can also record the source path and line. With the symbol
				disabled, the compiler still type-checks the direct call but skips evaluation of its arguments.
			</p>

		</>
	);
}
