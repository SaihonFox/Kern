using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Compiler.Compilation;
using Kern.Compiler.CodeGen;
using Kern.Tests.Features.Support;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class PackagePermissionTests
{
	private const string Source = """
		fun probe(str path) -> bool file.exists(path)
		fun relay(str path) -> bool probe(path)
		fun caller(str path) -> bool relay(path)
		fun closure(str path) -> bool {
			var check = fun() -> bool probe(path)
			check()
		}
		async fun later(str path) -> bool {
			await delay(1)
			probe(path)
		}
		#[needs(fs.read("allowed"))]
		fun scoped(str path) -> bool probe(path)
		""";

	private static FunctionDef Find(KbcModule module, string name) =>
		Assert.Single(module.FunctionPool, f => f.Name == name && !f.IsNative);

	private static Interpreter Load(KbcModule module) =>
		new(KbcReader.Read(KbcWriter.Write(module)), new NativeResolver(StdPipeline.Catalog()));

	private static readonly KValue Missing = KValue.Str("outside/missing.txt");

	[Theory]
	[InlineData("caller", "probe")]
	[InlineData("probe", "caller")]
	public void Nested_packages_intersect_through_app_and_restore_after_panic(string denied, string allowed)
	{
		var module = StdPipeline.Compile(Source).Module;
		new PackageProvenance("restricted", ["net"]).ApplyTo(Find(module, denied));
		new PackageProvenance("reader", ["fs.read"]).ApplyTo(Find(module, allowed));
		var vm = Load(module);
		var error = Assert.Throws<KernPanic>(() => vm.Run("caller", Missing));
		Assert.Contains("restricted", error.Message);
		Assert.Contains("fs.read", error.Message);
		if (denied == "caller")
			vm.Run("relay", Missing);
	}

	[Fact]
	public void Empty_manifest_denies_but_legacy_allows_and_deny_still_wins()
	{
		var module = StdPipeline.Compile(Source).Module;
		new PackageProvenance("legacy", null).ApplyTo(Find(module, "probe"));
		new PackageProvenance("empty", []).ApplyTo(Find(module, "caller"));
		new PackageProvenance("reader", ["fs.read"]).ApplyTo(Find(module, "relay"));
		var vm = Load(module);
		vm.Run("relay", Missing);
		Assert.Contains("empty", Assert.Throws<KernPanic>(() => vm.Run("caller", Missing)).Message);
		vm.Capabilities = new CapabilityPolicy(["fs.read"]);
		Assert.Contains("--deny", Assert.Throws<KernPanic>(() => vm.Run("relay", Missing)).Message);
	}

	[Theory]
	[InlineData("later")]
	[InlineData("closure")]
	public void Scope_survives_await_and_closure_calls(string entry)
	{
		var module = StdPipeline.Compile(Source).Module;
		new PackageProvenance("limited", []).ApplyTo(Find(module, entry));
		var vm = Load(module);
		var error = Assert.Throws<KernPanic>(() =>
		{
			if (vm.Run(entry, Missing).Ref is KTask task)
				task.Unwrap();
		});
		Assert.Contains("limited", error.Message);
		vm.Run("probe", Missing);
	}

	[Fact]
	public void Source_package_cannot_write_before_permission_check()
	{
		var project = ProjectCompiler.Compile([
			new ProjectSourceFile("src/app.kern", "use lib[save_data]\nfun try_save(str path) { save_data(path) }\nfun main() {}"),
			new ProjectSourceFile("src/lib.kern", "pub fun save_data(str path) { _ = file.write_text(path, \"test\") }")
			{
				Package = new PackageProvenance("readonly", ["fs.read"]),
			},
		], "app", StdPipeline.Catalog());
		Assert.True(project.Success, string.Join("\n", project.Diagnostics));
		var generated = new CodeGenerator().Generate(project.Module!, project.Bundle, project.PackageSources);
		Assert.DoesNotContain(generated.Diagnostics, d => d.IsError);
		var vm = Load(generated.Module);
		string file = Path.Combine(Path.GetTempPath(), $"kern-permissions-{Guid.NewGuid():N}.txt");
		try
		{
			var error = Assert.Throws<KernPanic>(() => vm.Run("try_save", KValue.Str(file)));
			Assert.Contains("fs.write", error.Message);
			Assert.Contains("readonly", error.Message);
			Assert.False(File.Exists(file));
		}
		finally
		{
			File.Delete(file);
		}
	}

	[Fact]
	public void Returning_from_package_restores_application_scope()
	{
		var module = StdPipeline.Compile("""
			fun noop() {}
			fun app_read(str path) -> bool {
				noop()
				file.exists(path)
			}
			""").Module;
		new PackageProvenance("restricted", []).ApplyTo(Find(module, "noop"));
		Load(module).Run("app_read", Missing);
	}

	[Fact]
	public void Config_environment_override_requires_both_permissions()
	{
		var module = StdPipeline.Compile("""
			type settings { i32 port = 80 }
			fun read_config(str path) { _ = config.load<settings>(path, "KERN_TEST_") }
			""").Module;
		new PackageProvenance("reader", ["fs.read"]).ApplyTo(module);
		Assert.Contains("'env'", Assert.Throws<KernPanic>(() => Load(module).Run("read_config", Missing)).Message);
	}

	[Fact]
	public void Environment_requires_env()
	{
		var module = StdPipeline.Compile("fun lookup() -> str? env.get(\"KERN_TEST_MISSING\")").Module;
		new PackageProvenance("limited", ["fs.read"]).ApplyTo(module);
		Assert.Contains("'env'", Assert.Throws<KernPanic>(() => Load(module).Run("lookup")).Message);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Manifest_cannot_expand_needs_paths(bool stripRequirements)
	{
		var module = StdPipeline.Compile(Source).Module;
		new PackageProvenance("reader", ["fs.read"]).ApplyTo(Find(module, "scoped"));
		if (stripRequirements)
			foreach (var native in module.FunctionPool.Where(f => f.IsNative))
				native.Attributes.RemoveAll(a => a.Name == "kern.capability");
		var vm = Load(module);
		vm.Run("scoped", KValue.Str("allowed/missing.txt"));
		Assert.Contains("fs.read", Assert.Throws<KernPanic>(() => vm.Run("scoped", Missing)).Message);
	}

	[Fact]
	public void Imported_bytecode_cannot_widen_outer_manifest_or_omit_native_requirements()
	{
		var module = StdPipeline.Compile(Source).Module;
		new PackageProvenance("inner", ["fs.read"]).ApplyTo(Find(module, "probe"));
		foreach (var native in module.FunctionPool.Where(f => f.IsNative))
			native.Attributes.RemoveAll(a => a.Name == "kern.capability");
		new PackageProvenance("archive", []).ApplyTo(module);
		var vm = Load(module);
		Assert.Contains("archive", Assert.Throws<KernPanic>(() => vm.Run("probe", Missing)).Message);
	}
}
