using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Compiler.CodeGen;
using Kern.Compiler.Compilation;
using Kern.Compiler.Optimization;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Маркеры <c>kern.package</c>/<c>kern.package.permissions</c> (шаг 4 плана
/// применения permissions): происхождение тел функций, лямбд, async/генераторов,
/// аксессоров, статических инициализаторов и инстанциаций generic-нативов.
/// </summary>
public sealed class PackageMarkerTests
{
	private const string PackageSource = """
		pub type Counter {
			#i32 seed = 40
			i32 count { get; set; } = 3
			i32 doubled => count * 2
			fun read() -> i32 count + seed
		}

		#[inline] pub fun helper(i32 x) -> i32 x + 1

		pub fun plain(i32 x) -> i32 helper(x)

		pub fun closure(i32 x) -> i32 {
			var step = x
			var add = fun(i32 y) -> i32 y + step
			add(1)
		}

		pub async fun work(i32 x) -> i32 {
			await delay(1)
			x + 1
		}

		pub fun numbers(i32 n) -> seq<i32> {
			yield n
		}

		pub fun from_json() -> str {
			match json.from_str<i32>("1") {
				Ok(value) => value.to_str()
				Err(message) => message
			}
		}
		""";

	private const string AppSource = """
		use lib_a[helper]

		fun app_plain(i32 x) -> i32 x + 1

		fun app_closure(i32 x) -> i32 {
			var add = fun(i32 y) -> i32 y + x
			add(2)
		}

		fun app_from_json() -> str {
			match json.from_str<i32>("2") {
				Ok(value) => value.to_str()
				Err(message) => message
			}
		}

		fun main() -> i32 helper(1)
		""";

	[Fact]
	public void Package_functions_and_synthetics_carry_markers_and_app_does_not()
	{
		var package = new PackageProvenance("mathx", ["fs.read", "net"]);
		KbcModule module = Compile(
			new ProjectSourceFile("src/app.kern", AppSource),
			new ProjectSourceFile("src/lib_a.kern", PackageSource) { Package = package });

		foreach (string name in new[] { "helper", "plain", "closure", "work", "numbers", "from_json" })
		{
			FunctionDef function = Find(module, name);
			AssertMarked(function, "mathx", ["fs.read", "net"]);
		}

		FunctionDef helper = Find(module, "helper");
		Assert.Contains(helper.Attributes, attribute => attribute.Name == "inline");

		List<FunctionDef> lambdas = [.. module.FunctionPool.Where(function =>
			function.Name.StartsWith("<lambda#", StringComparison.Ordinal))];
		Assert.Equal(2, lambdas.Count);
		Assert.Equal(1, lambdas.Count(function => HasPackage(function)));
		AssertMarked(lambdas.Single(function => HasPackage(function)), "mathx", ["fs.read", "net"]);

		TypeDef counter = Assert.Single(module.TypePool, type => type.Name == "Counter");
		Assert.NotEmpty(counter.Properties);
		foreach (PropertyDef property in counter.Properties)
		{
			foreach (int accessor in new[] { property.Getter, property.Setter, property.Init })
				if (accessor >= 0)
					AssertMarked(module.FunctionPool[accessor], "mathx", ["fs.read", "net"]);
		}
		foreach (int method in counter.Methods.Concat(counter.Ctors))
			AssertMarked(module.FunctionPool[method], "mathx", ["fs.read", "net"]);

		FunctionDef staticInit = Find(module, "<static-init>");
		AssertMarked(staticInit, "mathx", ["fs.read", "net"]);

		foreach (string name in new[] { "app_plain", "app_closure", "app_from_json", "main" })
			AssertUnmarked(Find(module, name));
		AssertUnmarked(lambdas.Single(function => !HasPackage(function)));

		List<FunctionDef> genericNatives = [.. module.FunctionPool.Where(function =>
			function.Name == "from_str" && function.NativeKey is not null && function.NativeTypeArgs >= 0)];
		Assert.Equal(2, genericNatives.Count);
		Assert.Equal(1, genericNatives.Count(HasPackage));
		AssertMarked(genericNatives.Single(HasPackage), "mathx", ["fs.read", "net"]);
		AssertUnmarked(genericNatives.Single(function => !HasPackage(function)));
	}

	[Fact]
	public void Legacy_and_empty_permission_allowlists_use_distinct_markers()
	{
		KbcModule legacy = Compile(
			new ProjectSourceFile("src/app.kern", "use lib_a[package_increment]\nfun main() -> i32 package_increment(1)"),
			new ProjectSourceFile("src/lib_a.kern", "pub fun package_increment(i32 x) -> i32 x + 1")
			{
				Package = new PackageProvenance("legacy", null),
			});
		FunctionDef legacySample = Find(legacy, "package_increment");
		AssertMarked(legacySample, "legacy", null);
		AssertUnmarked(Find(legacy, "main"));

		KbcModule empty = Compile(
			new ProjectSourceFile("src/app.kern", "use lib_a[package_increment]\nfun main() -> i32 package_increment(1)"),
			new ProjectSourceFile("src/lib_a.kern", "pub fun package_increment(i32 x) -> i32 x + 1")
			{
				Package = new PackageProvenance("empty", []),
			});
		FunctionDef emptySample = Find(empty, "package_increment");
		AssertMarked(emptySample, "empty", []);
		KbcModule roundTrip = KbcReader.Read(KbcWriter.Write(empty));
		AssertMarked(Find(roundTrip, "package_increment"), "empty", []);
		AssertUnmarked(Find(roundTrip, "main"));
	}

	[Fact]
	public void Module_static_init_wrapper_is_unmarked_and_runs_package_initializers()
	{
		var package = new PackageProvenance("mathx", ["net"]);
		KbcModule module = Compile(
			new ProjectSourceFile("src/app.kern", """
				use lib_a[A]
				use lib_b[B]
				fun main() -> i32 A().get() + B().get()
				"""),
			new ProjectSourceFile("src/lib_a.kern", """
				pub type A {
					#i32 value = 40
					fun get() -> i32 value
				}
				""") { Package = package },
			new ProjectSourceFile("src/lib_b.kern", """
				pub type B {
					#i32 value = 2
					fun get() -> i32 value
				}
				""") { Package = package });

		Assert.True(module.StaticInit >= 0);
		List<FunctionDef> initializers = [.. module.FunctionPool.Where(function =>
			function.Name == "<static-init>")];
		Assert.Equal(3, initializers.Count);
		Assert.Equal(2, initializers.Count(HasPackage));
		foreach (FunctionDef initializer in initializers.Where(HasPackage))
			AssertMarked(initializer, "mathx", ["net"]);

		FunctionDef wrapper = module.FunctionPool[module.StaticInit];
		AssertUnmarked(wrapper);
		List<int> calls = CallTargets(wrapper.Code);
		Assert.Equal(2, calls.Count);
		foreach (int call in calls)
			AssertMarked(module.FunctionPool[call], "mathx", ["net"]);

		var interpreter = new Interpreter(module, new NativeResolver(StdPipeline.Catalog()));
		Assert.Equal(KValue.I32(42), interpreter.Run("main", []));
	}

	[Fact]
	public void Inliner_only_inlines_functions_with_same_package_provenance()
	{
		var packageA = new PackageProvenance("pkg_a", ["net"]);
		var packageB = new PackageProvenance("pkg_b", ["net"]);
		KbcModule module = Compile(
			new ProjectSourceFile("src/app.kern", """
				use lib_a[helper]
				fun main() -> i32 helper(20)
				"""),
			new ProjectSourceFile("src/lib_a.kern", """
				use lib_b[from_b]
				#[inline] pub fun helper(i32 x) -> i32 x + 1
				#[inline] pub fun local(i32 x) -> i32 x + 2
				pub fun same_package(i32 x) -> i32 local(x) + helper(1)
				pub fun other_package(i32 x) -> i32 from_b(x)
				""") { Package = packageA },
			new ProjectSourceFile("src/lib_b.kern", """
				#[inline] pub fun from_b(i32 x) -> i32 x + 3
				""") { Package = packageB });

		Assert.True(module.TryFindFunction("helper", 1, out int helperIndex));
		Assert.True(module.TryFindFunction("local", 1, out int localIndex));
		Assert.True(module.TryFindFunction("from_b", 1, out int fromBIndex));
		Assert.True(module.TryFindFunction("same_package", 1, out int sameIndex));
		Assert.True(module.TryFindFunction("other_package", 1, out int otherIndex));
		Assert.True(module.TryFindFunction("main", 0, out int mainIndex));

		KbcModule optimized = Inliner.Inline(module);

		List<int> sameCalls = CallTargets(optimized.FunctionPool[sameIndex].Code);
		Assert.DoesNotContain(localIndex, sameCalls);
		Assert.DoesNotContain(helperIndex, sameCalls);
		Assert.Contains(fromBIndex, CallTargets(optimized.FunctionPool[otherIndex].Code));
		Assert.Contains(helperIndex, CallTargets(optimized.FunctionPool[mainIndex].Code));
		AssertMarked(optimized.FunctionPool[helperIndex], "pkg_a", ["net"]);
		AssertMarked(optimized.FunctionPool[fromBIndex], "pkg_b", ["net"]);
	}

	[Fact]
	public void ApplyTo_module_marks_only_unmarked_non_native_functions()
	{
		var inner = new PackageProvenance("inner", ["env"]);
		var outer = new PackageProvenance("outer", ["net"]);
		FunctionDef plain = new() { Name = "plain", Flags = MemberFlags.Static };
		FunctionDef marked = new() { Name = "marked", Flags = MemberFlags.Static };
		FunctionDef native = new() { Name = "native", Flags = MemberFlags.Native | MemberFlags.Static };
		inner.ApplyTo(marked);
		var module = new KbcModule { Name = "bundle" };
		module.FunctionPool.Add(plain);
		module.FunctionPool.Add(marked);
		module.FunctionPool.Add(native);

		outer.ApplyTo(module);

		AssertMarked(plain, "outer", ["net"]);
		AssertMarked(marked, "inner", ["env"]);
		AssertUnmarked(native);
	}

	private static KbcModule Compile(params ProjectSourceFile[] files)
	{
		ProjectCompileResult project = ProjectCompiler.Compile(files, "app", StdPipeline.Catalog());
		Assert.True(
			project.Success,
			string.Join(Environment.NewLine, project.Diagnostics.Select(item =>
				$"{item.Path}: {item.Diagnostic.Code} {item.Diagnostic.Message}")));
		var generated = new CodeGenerator().Generate(project.Module!, project.Bundle, project.PackageSources);
		Assert.DoesNotContain(generated.Diagnostics, diagnostic => diagnostic.IsError);
		return generated.Module;
	}

	private static FunctionDef Find(KbcModule module, string name)
	{
		FunctionDef[] matches = [.. module.FunctionPool.Where(function => function.Name == name)];
		return Assert.Single(matches);
	}

	private static bool HasPackage(FunctionDef function) =>
		function.Attributes.Any(attribute => attribute.Name == PackageProvenance.AttributeName);

	private static void AssertMarked(FunctionDef function, string name, IReadOnlyList<string>? permissions)
	{
		AttributeUse package = Assert.Single(function.Attributes,
			attribute => attribute.Name == PackageProvenance.AttributeName);
		Assert.Equal(KConst.Str(name), Assert.Single(package.Args));
		if (permissions is null)
		{
			Assert.DoesNotContain(function.Attributes,
				attribute => attribute.Name == PackageProvenance.PermissionsAttributeName);
			return;
		}

		AttributeUse allowlist = Assert.Single(function.Attributes,
			attribute => attribute.Name == PackageProvenance.PermissionsAttributeName);
		Assert.Equal(permissions, allowlist.Args.Select(argument => argument.AsStr).ToArray());
	}

	private static void AssertUnmarked(FunctionDef function)
	{
		Assert.DoesNotContain(function.Attributes,
			attribute => attribute.Name == PackageProvenance.AttributeName ||
				attribute.Name == PackageProvenance.PermissionsAttributeName);
	}

	private static List<int> CallTargets(int[] code)
	{
		var targets = new List<int>();
		var offset = 0;
		while (offset < code.Length)
		{
			var op = (OpCode)code[offset];
			int count = OpCodeInfo.OperandCount(op);
			if (op == OpCode.Call && count == 2)
				targets.Add(code[offset + 1]);
			offset += 1 + count;
		}

		return targets;
	}
}
