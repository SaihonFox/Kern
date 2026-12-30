using System.Text;
using Kern.Bytecode;
using Kern.Cli;
using Kern.Cli.Build;
using Kern.Tests.Features.Support;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>M8: профили, окружение, include, t.args, exe и поиск библиотек.</summary>
[Collection("timing")]
public sealed class BuilderM8Tests : IDisposable
{
	private readonly List<string> _roots = [];

	[Fact]
	public void Profile_affects_optimization_and_environment()
	{
		string root = Create(
			("build.kern", """
				use kern.build[workspace, target]

				fun build(workspace w) {
					w.profile("fast", fun (profile p) {
						p.optimize = 0
						p.env["MODE"] = "fast"
					})
					w.compiler.optimize = 1
					w.target("app", fun (target t) {
						t.args = ["one", "two"]
					})
				}
				"""),
			("app/src/main.kern", "fun main { }"));

		BuildSession session = BuildSession.Open(root);
		session.ProfileName = "fast";
		TargetModel app = Assert.IsType<TargetModel>(session.Workspace.FindTarget("app"));

		Assert.Equal(0, session.OptionsFor(app).Optimize);
		Assert.Equal("fast", session.EnvironmentFor(app)["MODE"]);
		Assert.Equal(new[] { "one", "two" }, app.Args);
	}

	[Fact]
	public void Unknown_profile_is_reported()
	{
		string root = Create(
			("build.kern", """
				use kern.build[workspace, target]
				fun build(workspace w) {
					w.target("app", fun (target t) { })
				}
				"""),
			("app/src/main.kern", "fun main { }"));

		BuildSession session = BuildSession.Open(root);
		session.ProfileName = "ghost";
		TargetModel app = Assert.IsType<TargetModel>(session.Workspace.FindTarget("app"));
		var exception = Assert.Throws<BuildException>(() => session.OptionsFor(app));
		Assert.Contains("ghost", exception.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void Include_builds_child_projects()
	{
		string root = Create(
			("build.kern", """
				use kern.build[workspace, target]
				fun build(workspace w) {
					w.include("child")
					w.target("app", fun (target t) { })
				}
				"""),
			("app/src/main.kern", "fun main { }"),
			("child/src/util.kern", "pub fun value() -> i32 7"));

		(int code, string stdout, string stderr) = Run("build", root);

		Assert.Equal(0, code);
		Assert.Equal(string.Empty, stderr);
		Assert.True(File.Exists(Path.Combine(root, "child", "out", "child.kbc")));
		Assert.Contains("child.kbc", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Missing_external_library_is_reported()
	{
		string root = Create(
			("build.kern", """
				use kern.build[workspace, target]
				fun build(workspace w) {
					w.target("app", fun (target t) {
						t.lib("kern.nosuch")
					})
				}
				"""),
			("app/src/main.kern", "fun main { }"));

		(int code, _, string stderr) = Run("build", root);

		Assert.Equal(1, code);
		Assert.Contains("kern.nosuch", stderr, StringComparison.Ordinal);
	}

	[Fact]
	public void Bytecode_runs_and_packages_without_source()
	{
		string root = Create(("main.kern", "fun main(list<str> args) -> i32 { if args[0] == \"run\" { 37 } else { 8 } }"));
		string path = Path.Combine(root, "demo.kbc");
		var build = Run("build", Path.Combine(root, "main.kern"), "-o", path);
		Assert.True(build.Item1 == 0, build.Item3);
		File.Delete(Path.Combine(root, "main.kern"));
		Assert.Equal(37, Run("run", path, "run").Item1);
		Assert.Contains("main", Run("expand", path).Item2);
		var exe = Run("exe", path);
		Assert.True(exe.Item1 == 0, exe.Item3);
		string host = Assert.Single(Directory.GetFileSystemEntries(Path.Combine(root, "dist")));
		Assert.InRange(new FileInfo(path).Length, 1, 4096);
		Assert.InRange(new FileInfo(host).Length, 1, 1024 * 1024);
		File.Delete(path);
		using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(host, "run")
		{
			UseShellExecute = false,
			CreateNoWindow = true,
		})!;
		Assert.True(process.WaitForExit(15000));
		Assert.Equal(37, process.ExitCode);
	}

	[Theory]
	[InlineData("-O0")]
	[InlineData("-O1")]
	[InlineData("-O2")]
	public void Compact_application_keeps_time_calls_and_closures(string level)
	{
		string root = Create(("src/main.kern", """
			use kern.time[time, duration]
			fun main() -> i32 {
				var d = duration.from_seconds(90)
				var took = time.measure(fun { time.sleep(1) })
				if d.total_ms == 90000 && took.total_ms >= 0 { 37 } else { 8 }
			}
			"""));
		string path = Path.Combine(root, "time.kbc");
		var build = Run("build", root, level, "-o", path);
		Assert.True(build.Code == 0, build.Stderr);
		KbcModule module = KbcReader.Read(File.ReadAllBytes(path));
		Assert.InRange(module.FunctionPool.Count, 3, 16);
		Assert.Contains(module.FunctionPool, f => f.NativeKey?.StartsWith("duration|") == true);
		Assert.Equal(37, Run("run", path).Code);
	}

	[Fact]
	public void Bytecode_keeps_native_members_for_reflection()
	{
		string root = Create(("main.kern", """
			fun main() -> i32 {
				var method = typeof<str>().get_method("upper")!
				var result = format(method.call("kern", <object>[]))
				if result == "KERN" { 37 } else { 8 }
			}
			"""));
		string path = Path.Combine(root, "main.kbc");
		var build = Run("build", Path.Combine(root, "main.kern"));
		Assert.True(build.Code == 0, build.Stderr);
		Assert.Equal(37, Run("run", path).Code);
		var exe = Run("exe", "--full", path);
		Assert.True(exe.Code == 0, exe.Stderr);
		string host = exe.Stdout.Trim();
		Assert.InRange(new FileInfo(host).Length, 1, 1024 * 1024);
		using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(host)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
		})!;
		Assert.True(process.WaitForExit(15000));
		Assert.Equal(37, process.ExitCode);
	}

	[Theory]
	[InlineData("run")]
	[InlineData("exe")]
	public void Invalid_bytecode_is_rejected(string command)
	{
		string root = Create(("bad.kbc", "bad"));
		var result = Run(command, Path.Combine(root, "bad.kbc"));
		Assert.Equal(1, result.Item1);
		Assert.Contains("bad.kbc", result.Item3);
		Assert.False(Directory.Exists(Path.Combine(root, "dist")));
	}

	[Fact]
	public void Library_bytecode_cannot_be_run_or_packaged()
	{
		string root = Create(("src/util.kern", "pub fun answer -> i32 42"));
		string path = Path.Combine(root, "library.kbc");
		var build = Run("dll", root, "-o", path);
		Assert.True(build.Item1 == 0, build.Item3);
		foreach (string command in (string[])["run", "exe"])
		{
			var result = Run(command, path);
			Assert.Equal(1, result.Item1);
			Assert.Contains("точки входа", result.Item3);
		}
	}

	[Fact]
	public void Expand_prints_generated_expression_without_running_main()
	{
		string root = Create(("src/main.kern", "fun main { println(sq!(4)) }"),
			("src/macros.kern", """
				use kern.macro[macro_ctx]
				#[macro("expr")]
				fun sq(macro_ctx m) -> str { f"(${m.args[0]}) * (${m.args[0]})" }
				"""));
		var result = Run("expand", root);
		Assert.True(result.Item1 == 0, result.Item3);
		Assert.Contains("(4) * (4)", result.Item2);
		Assert.DoesNotContain("sq!(4)", result.Item2);
		Assert.False(Directory.Exists(Path.Combine(root, "out")));
	}

	[Fact]
	public void Exe_writes_only_the_application()
	{
		string root = Create(("src/main.kern", "fun main { println(\"exe\") }"));

		(int code, string stdout, string stderr) = Run("exe", root);

		Assert.Equal(0, code);
		Assert.Equal(string.Empty, stderr);
		string name = Path.GetFileName(root);
		string host = Path.Combine(root, "dist", OperatingSystem.IsWindows() ? name + ".exe" : name);
		Assert.True(File.Exists(host));
		Assert.Single(Directory.GetFileSystemEntries(Path.Combine(root, "dist")));
		Assert.Contains(host, stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Dist_writes_a_portable_folder()
	{
		string root = Create(("src/main.kern", "fun main { println(\"dist\") }"));

		(int code, string stdout, string stderr) = Run("dist", "--full", root);

		Assert.Equal(0, code);
		Assert.Equal(string.Empty, stderr);
		string name = Path.GetFileName(root);
		string folder = Path.Combine(root, "dist", name);
		Assert.True(File.Exists(Path.Combine(folder, "program.kbc")));
		Assert.True(File.Exists(Path.Combine(folder, OperatingSystem.IsWindows() ? name + ".exe" : name)));
		Assert.Contains(folder, stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_honours_profile_environment_and_target_args()
	{
		string root = Create(
			("build.kern", """
				use kern.build[workspace, target]

				fun build(workspace w) {
					w.profile("fast", fun (profile p) {
						p.env["MODE"] = "fast"
					})
					w.target("app", fun (target t) {
						t.args = ["a", "b"]
					})
				}
				"""),
			("app/src/main.kern", """
				fun main(list<str> args) {
					println(f"${env.get_or("MODE", "none")} ${args.len}")
				}
				"""));

		var writer = new StringWriter { NewLine = "\n" };
		TextWriter original = Console.Out;
		Console.SetOut(writer);
		int code;
		string stderr;
		try
		{
			var error = new StringWriter();
			code = KernCli.Run(["run", "-p", "fast", root], new StringWriter(), error);
			stderr = error.ToString();
		}
		finally
		{
			Console.SetOut(original);
		}

		Assert.Equal(0, code);
		Assert.Equal(string.Empty, stderr);
		Assert.Equal("fast 2\n", writer.ToString());
	}

	[Fact]
	public void Warnings_as_errors_fails_the_build()
	{
		string root = Create(
			("build.kern", """
				use kern.build[workspace, target]
				fun build(workspace w) {
					w.compiler.warnings_as_errors = true
					w.target("app", fun (target t) { })
				}
				"""),
			("app/src/main.kern", """
				#[deprecated]
				fun old -> i32 1

				fun main {
					println(old())
				}
				"""));

		(int code, _, string stderr) = Run("build", root);

		Assert.Equal(1, code);
		Assert.Contains("warnings_as_errors", stderr, StringComparison.Ordinal);
	}

	[Fact]
	public void Lint_checks_included_projects_without_running_the_app()
	{
		string root = Create(
			("build.kern", """
				use kern.build[workspace, target]
				fun build(workspace w) {
					w.include("child")
					w.target("app", fun (target t) {})
				}
				"""),
			("app/src/main.kern", "fun main { panic(\"не запускать\") }"),
			("child/build.kern", """
				use kern.build[workspace, target]
				fun build(workspace w) {
					w.target("core", fun (target t) { t.kind = "lib" })
				}
				"""),
			("child/src/util.kern", "pub fun log(bool flag) { if flag {} }"));

		var (code, _, error) = Run("lint", root);
		Assert.Equal(0, code);
		Assert.Contains("KRN2601", error);
		Assert.Contains("util.kern", error);
		Assert.False(File.Exists(Path.Combine(root, "out", "app.kbc")));
	}

	[Fact]
	public void Included_project_can_be_a_source_dependency()
	{
		string root = Create(
			("build.kern", """
				use kern.build[workspace, target]
				fun build(workspace w) {
					w.include("child")
					w.target("app", fun (target t) {
						t.deps = ["child:core"]
					})
				}
				"""),
			("app/src/main.kern", """
				use util[value]
				fun main { println(f"${value()}") }
				"""),
			("child/build.kern", """
				use kern.build[workspace, target]
				fun build(workspace w) {
					w.target("core", fun (target t) {
						t.kind = "lib"
						t.task("hello", fun println("child"))
					})
				}
				"""),
			("child/src/util.kern", "pub fun value() -> i32 7"));

		(int code, _, string stderr) = Run("build", root);
		Assert.Equal(0, code);
		Assert.Equal(string.Empty, stderr);
		Assert.True(File.Exists(Path.Combine(root, "out", "app.kbc")));

		(int taskCode, string taskOut, string taskErr) = Run("do", "child:core:hello", root);
		Assert.Equal(0, taskCode);
		Assert.Equal(string.Empty, taskErr);
		Assert.Contains("задача core:hello", taskOut, StringComparison.Ordinal);
	}

	private string Create(params (string Path, string Text)[] files)
	{
		string root = Path.Combine(Path.GetTempPath(), "kern-builder-m8", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(root);
		_roots.Add(root);
		foreach (var (path, text) in files)
		{
			string full = Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(full)!);
			File.WriteAllText(full, text, new UTF8Encoding(false));
		}

		return root;
	}

	private static (int Code, string Stdout, string Stderr) Run(params string[] args)
	{
		var stdout = new StringWriter();
		var stderr = new StringWriter();
		int code = KernCli.Run(args, stdout, stderr);
		return (code, stdout.ToString(), stderr.ToString());
	}

	public void Dispose()
	{
		foreach (string root in _roots)
		{
			try
			{
				if (Directory.Exists(root))
					Directory.Delete(root, recursive: true);
			}
			catch (IOException)
			{
			}
		}
	}
}
