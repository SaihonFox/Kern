namespace Kern.Benchmarks;

internal static class Cases
{
	public static IEnumerable<(string Name, string Source, int Expected)> All()
	{
		yield return ("ranges", """
			fun main() -> i32 {
				i32 a = 0
				i32 b = 100
				loop i in 1..=2000 { a += i }
				loop j in 1..=2000 { b -= j }
				a * 2 + b
			}
			""", 2001100);
		yield return ("tuple", """
			fun main() -> i32 {
				i32 total = 0
				loop i in 1..=1000 {
					var pair = (x = i, y = i + 1)
					total += pair.x + pair.y
				}
				total
			}
			""", 1002000);
		yield return ("generic", """
			fun identity<T>(T x) -> T x
			fun scale(i32 factor, i32 x) -> i32 factor * x
			fun main() -> i32 {
				i32 total = 0
				loop i in 1..=1000 { total += identity<i32>(scale(3, i)) }
				total
			}
			""", 1501500);
		yield return ("mutual", """
			fun even(i32 n) -> bool { if n == 0 { true } else { odd(n - 1) } }
			fun odd(i32 n) -> bool { if n == 0 { false } else { even(n - 1) } }
			fun main() -> i32 { var flag = even(500); if flag { ret 1 }; 0 }
			""", 1);
		yield return ("control", """
			fun main() -> i32 {
				i32 n = 0
				loop n < 1000 { n += 1 }
				n
			}
			""", 1000);
		foreach (string type in new[] { "f32", "f64" })
		{
			var halfSteps = string.Join(", ", Enumerable.Range(0, 64).Select(i => $"{i}.5{type}"));
			yield return ("squares_" + type, $$"""
				fun main() -> i32 {
					array<{{type}}> xs = <{{type}}>[{{halfSteps}}]
					{{type}} total = 0.0{{type}}
					loop round in 0..32 {
						loop x in xs { total += x * x }
					}
					total:>i32
				}
				""", Enumerable.Range(0, 64).Sum(i => (2 * i + 1) * (2 * i + 1)) * 8);
		}
		string elements = string.Join(", ", Enumerable.Range(1, 128));
		yield return ("indexed", $$"""
			fun main() -> i32 {
				array<i32> xs = <i32>[{{elements}}]
				i32 total = 0
				loop round in 0..32 {
					loop i in 0..xs.len { total += xs[i] }
				}
				total
			}
			""", 264192);
		foreach (bool squares in new[] { false, true })
			yield return (squares ? "squares" : "sum", $$"""
				fun main() -> i32 {
					array<i32> xs = <i32>[{{elements}}]
					i32 total = 0
					loop round in 0..32 {
						loop x in xs { total += {{(squares ? "x * x" : "x")}} }
					}
					total
				}
				""", Enumerable.Range(1, 128).Sum(x => squares ? x * x : x) * 32);
	}
}
