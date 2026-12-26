using System.IO.Compression;
using System.Security.Cryptography;
using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Cli.Infrastructure;
using Kern.Cli;
using Kern.Cli.Build;
using Kern.Compiler.Compilation;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// M13 (docs/BUILDER.md §8): минимальные удалённые пакеты <c>t.pkg</c> — HTTPS, обязательный
/// SHA-256, кэш <c>~/.kern/pkgs/&lt;sha256&gt;/</c>, подключение как include/проект или .kbc.
/// </summary>
public sealed class PackageFetchTests
{
	private const string PackageBuild = """
		fun build(workspace w) {
			w.target("lib", fun(target t) {
				t.kind = "lib"
				t.src = ["src"]
			})
		}
		""";

	private const string PackageSource = """
		pub fun double(i32 value) -> i32 value * 2
		""";

	private const string ConsumerMain = """
		use lib.*
		fun main() -> i32 double(21)
		""";

	[Fact]
	public void Fetch_verifies_hash_extracts_and_reuses_cache()
	{
		string cache = NewCacheRoot();
		try
		{
			byte[] archive = Zip(
				("mathx/build.kern", PackageBuild),
				("mathx/src/lib.kern", PackageSource));
			string hash = Sha256(archive);
			var fetcher = new PackageFetcher(
				new FakeHandler(_ => Bytes(archive)),
				cache);

			FetchedPackage fetched = fetcher.Fetch(Package("mathx", "https://example.test/mathx.zip", hash));
			string root = fetched.Root;

			Assert.True(File.Exists(Path.Combine(root, "build.kern")));
			Assert.False(File.Exists(Path.Combine(root, "mathx", "build.kern")));
			Assert.False(fetched.Manifest.Present);
			Assert.Null(fetched.Manifest.ToProvenance().Permissions);
			// Кэш хранит sha256 в нижнем регистре, а пути на Linux регистрозависимы.
			Assert.True(File.Exists(Path.Combine(cache, hash.ToLowerInvariant(), ".complete")));

			// Повторное подключение не ходит в сеть: обработчик запрещает запросы.
			var cached = new PackageFetcher(
				new FakeHandler(_ => throw new InvalidOperationException("сеть не ожидалась")),
				cache);
			Assert.Equal(root, cached.Fetch(Package("mathx", "https://example.test/mathx.zip", hash)).Root);
		}
		finally
		{
			Delete(cache);
		}
	}

	[Fact]
	public void Fetch_verifies_manifest_signature_and_rejects_bad_ones()
	{
		string cache = NewCacheRoot();
		try
		{
			const string manifest = "{\"name\":\"mathx\",\"version\":\"1.0.0\",\"permissions\":[\"fs.read\"]}";
			using RSA key = RSA.Create(2048);
			string privatePem = key.ExportPkcs8PrivateKeyPem();
			string publicPem = key.ExportSubjectPublicKeyInfoPem();
			string signature = PackageManifest.Sign(manifest, privatePem);
			byte[] archive = Zip(
				("mathx/kern-package.json", manifest),
				("mathx/kern-package.sig", signature),
				("mathx/build.kern", PackageBuild),
				("mathx/src/lib.kern", PackageSource));
			string hash = Sha256(archive);
			var fetcher = new PackageFetcher(
				new FakeHandler(_ => Bytes(archive)),
				cache,
				publicPem);

			FetchedPackage fetched = fetcher.Fetch(Package("mathx", "https://example.test/mathx.zip", hash));
			string root = fetched.Root;
			Assert.True(File.Exists(Path.Combine(root, "build.kern")));
			Assert.True(fetched.Manifest.Present);
			Assert.Equal(["fs.read"], fetched.Manifest.Permissions);
			Assert.Equal(["fs.read"], fetched.Manifest.ToProvenance().Permissions);

			using RSA other = RSA.Create(2048);
			byte[] badSignature = Zip(
				("mathx/kern-package.json", manifest),
				("mathx/kern-package.sig", PackageManifest.Sign(manifest, other.ExportPkcs8PrivateKeyPem())),
				("mathx/build.kern", PackageBuild));
			var badFetcher = new PackageFetcher(
				new FakeHandler(_ => Bytes(badSignature)),
				cache,
				publicPem);
			var bad = Assert.Throws<BuildException>(() =>
				badFetcher.Fetch(Package("mathx", "https://example.test/bad.zip", Sha256(badSignature))));
			Assert.Contains("подпись", bad.Message);

			byte[] noSignature = Zip(
				("mathx/kern-package.json", manifest),
				("mathx/build.kern", PackageBuild));
			var noSignatureFetcher = new PackageFetcher(
				new FakeHandler(_ => Bytes(noSignature)),
				cache,
				publicPem);
			var missing = Assert.Throws<BuildException>(() =>
				noSignatureFetcher.Fetch(Package("mathx", "https://example.test/nosig.zip", Sha256(noSignature))));
			Assert.Contains("kern-package.sig", missing.Message);
		}
		finally
		{
			Delete(cache);
		}
	}

	[Fact]
	public void Fetch_rejects_http_and_wrong_hash_and_zip_slip()
	{
		string cache = NewCacheRoot();
		try
		{
			byte[] archive = Zip(("build.kern", PackageBuild));
			string hash = Sha256(archive);
			var fetcher = new PackageFetcher(new FakeHandler(_ => Bytes(archive)), cache);

			var insecure = Assert.Throws<BuildException>(() =>
				fetcher.Fetch(Package("bad", "http://example.test/bad.zip", hash)));
			Assert.Contains("https", insecure.Message);

			var mismatch = Assert.Throws<BuildException>(() =>
				fetcher.Fetch(Package("bad", "https://example.test/bad.zip", new string('0', 64))));
			Assert.Contains("SHA-256", mismatch.Message);

			byte[] slip = Zip(("../escape.txt", "x"), ("build.kern", PackageBuild));
			string slipHash = Sha256(slip);
			var slipFetcher = new PackageFetcher(new FakeHandler(_ => Bytes(slip)), cache);
			var error = Assert.Throws<BuildException>(() =>
				slipFetcher.Fetch(Package("slip", "https://example.test/slip.zip", slipHash)));
			Assert.Contains("недопустимый путь", error.Message);
		}
		finally
		{
			Delete(cache);
		}
	}

	[Fact]
	public void Manifest_permissions_are_validated_deduplicated_and_ordered()
	{
		string cache = NewCacheRoot();
		try
		{
			using RSA key = RSA.Create(2048);
			string privatePem = key.ExportPkcs8PrivateKeyPem();
			string publicPem = key.ExportSubjectPublicKeyInfoPem();
			const string manifest =
				"""{"name":"mathx","version":"1.0.0","permissions":["fs.read","net","fs.read","env"]}""";
			byte[] archive = ZipWithManifest("mathx", manifest, privatePem);
			string hash = Sha256(archive);
			var fetcher = new PackageFetcher(new FakeHandler(_ => Bytes(archive)), cache, publicPem);

			FetchedPackage fetched = fetcher.Fetch(Package("mathx", "https://example.test/mathx.zip", hash));

			Assert.True(fetched.Manifest.Present);
			Assert.Equal(["fs.read", "net", "env"], fetched.Manifest.Permissions);
			Assert.Equal(["fs.read", "net", "env"], fetched.Manifest.ToProvenance().Permissions);
		}
		finally
		{
			Delete(cache);
		}
	}

	[Fact]
	public void Manifest_without_permissions_allows_none()
	{
		string cache = NewCacheRoot();
		try
		{
			using RSA key = RSA.Create(2048);
			string privatePem = key.ExportPkcs8PrivateKeyPem();
			string publicPem = key.ExportSubjectPublicKeyInfoPem();
			string[] manifests =
			[
				"""{"name":"mathx","version":"1.0.0"}""",
				"""{"name":"mathx","version":"1.0.0","permissions":[]}""",
			];
			foreach (string manifest in manifests)
			{
				byte[] archive = ZipWithManifest("mathx", manifest, privatePem);
				var fetcher = new PackageFetcher(
					new FakeHandler(_ => Bytes(archive)),
					cache,
					publicPem);

				FetchedPackage fetched = fetcher.Fetch(
					Package("mathx", "https://example.test/mathx.zip", Sha256(archive)));

				Assert.True(fetched.Manifest.Present);
				Assert.Empty(fetched.Manifest.Permissions);
				PackageProvenance provenance = fetched.Manifest.ToProvenance();
				Assert.NotNull(provenance.Permissions);
				Assert.Empty(provenance.Permissions!);
			}
		}
		finally
		{
			Delete(cache);
		}
	}

	[Theory]
	[InlineData("[\"fs.delete\"]")]
	[InlineData("[\"\"]")]
	[InlineData("[null]")]
	[InlineData("[\"net\",\"Net\"]")]
	public void Manifest_with_unknown_permission_is_rejected(string permissions)
	{
		string cache = NewCacheRoot();
		try
		{
			using RSA key = RSA.Create(2048);
			string privatePem = key.ExportPkcs8PrivateKeyPem();
			string publicPem = key.ExportSubjectPublicKeyInfoPem();
			string manifest =
				"{\"name\":\"mathx\",\"version\":\"1.0.0\",\"permissions\":" + permissions + "}";
			byte[] archive = ZipWithManifest("mathx", manifest, privatePem);
			var fetcher = new PackageFetcher(new FakeHandler(_ => Bytes(archive)), cache, publicPem);

			BuildException error = Assert.Throws<BuildException>(() =>
				fetcher.Fetch(Package("mathx", "https://example.test/mathx.zip", Sha256(archive))));

			Assert.Contains("неизвестная capability", error.Message);
		}
		finally
		{
			Delete(cache);
		}
	}

	[Fact]
	public void Cached_manifest_is_revalidated_on_cache_hit()
	{
		string cache = NewCacheRoot();
		try
		{
			using RSA key = RSA.Create(2048);
			string privatePem = key.ExportPkcs8PrivateKeyPem();
			string publicPem = key.ExportSubjectPublicKeyInfoPem();
			const string manifest = """{"name":"mathx","version":"1.0.0","permissions":["fs.read"]}""";
			byte[] archive = ZipWithManifest("mathx", manifest, privatePem);
			string hash = Sha256(archive);
			var fetcher = new PackageFetcher(new FakeHandler(_ => Bytes(archive)), cache, publicPem);
			FetchedPackage fetched = fetcher.Fetch(Package("mathx", "https://example.test/mathx.zip", hash));
			string manifestPath = Path.Combine(fetched.Root, PackageManifest.FileName);
			string signaturePath = Path.Combine(fetched.Root, PackageManifest.SignatureFileName);

			const string updated = """{"name":"mathx","version":"1.0.0","permissions":["net"]}""";
			File.WriteAllText(manifestPath, updated);
			File.WriteAllText(signaturePath, PackageManifest.Sign(updated, privatePem));
			var cached = new PackageFetcher(
				new FakeHandler(_ => throw new InvalidOperationException("сеть не ожидалась")),
				cache,
				publicPem);

			FetchedPackage again = cached.Fetch(Package("mathx", "https://example.test/mathx.zip", hash));
			Assert.Equal(fetched.Root, again.Root);
			Assert.Equal(["net"], again.Manifest.Permissions);

			const string invalid = """{"name":"mathx","version":"1.0.0","permissions":["fs.delete"]}""";
			File.WriteAllText(manifestPath, invalid);
			File.WriteAllText(signaturePath, PackageManifest.Sign(invalid, privatePem));

			BuildException error = Assert.Throws<BuildException>(() =>
				cached.Fetch(Package("mathx", "https://example.test/mathx.zip", hash)));
			Assert.Contains("неизвестная capability", error.Message);
		}
		finally
		{
			Delete(cache);
		}
	}

	[Fact]
	public void Package_project_becomes_an_include_and_compiles()
	{
		string cache = NewCacheRoot();
		string consumer = Path.Combine(Path.GetTempPath(), "kern-pkg-consumer-" + Guid.NewGuid().ToString("N"));
		try
		{
			byte[] archive = Zip(
				("mathx/build.kern", PackageBuild),
				("mathx/src/lib.kern", PackageSource));
			string hash = Sha256(archive);
			var fetcher = new PackageFetcher(new FakeHandler(_ => Bytes(archive)), cache);
			Directory.CreateDirectory(Path.Combine(consumer, "src"));
			File.WriteAllText(
				Path.Combine(consumer, "build.kern"),
				$$"""
				fun build(workspace w) {
					w.target("app", fun(target t) {
						t.deps = ["mathx:lib"]
						t.pkg("mathx", url: "https://example.test/mathx.zip", sha256: "{{hash}}")
					})
				}
				""");
			File.WriteAllText(Path.Combine(consumer, "src", "main.kern"), ConsumerMain);

			BuildSession session = BuildSession.Open(consumer, fetcher);
			BuildTargetResult built = BuildTargetCompiler.CompileApp(session);

			Assert.True(
				built.Compile.Success,
				string.Join('\n', built.Compile.ProjectMessages));
			var program = built.Compile.Program!;
			var interpreter = new Interpreter(program.Module, new NativeResolver(program.Catalog));
			KValue value = interpreter.Run(program.Module.EntryPoint, []);
			Assert.Equal(KValue.I32(42), value);
		}
		finally
		{
			Delete(cache);
			Delete(consumer);
		}
	}

	[Fact]
	public void Package_manifest_permissions_mark_functions_and_change_the_target_hash()
	{
		string cache = NewCacheRoot();
		string consumer = Path.Combine(Path.GetTempPath(), "kern-pkg-consumer-" + Guid.NewGuid().ToString("N"));
		try
		{
			using RSA key = RSA.Create(2048);
			string privatePem = key.ExportPkcs8PrivateKeyPem();
			string publicPem = key.ExportSubjectPublicKeyInfoPem();
			const string manifest =
				"""{"name":"mathx","version":"1.0.0","permissions":["fs.read","net"]}""";
			byte[] archive = ZipWithManifest("mathx", manifest, privatePem);
			string hash = Sha256(archive);
			var fetcher = new PackageFetcher(new FakeHandler(_ => Bytes(archive)), cache, publicPem);
			FetchedPackage fetched = fetcher.Fetch(Package("mathx", "https://example.test/mathx.zip", hash));
			Directory.CreateDirectory(Path.Combine(consumer, "src"));
			File.WriteAllText(
				Path.Combine(consumer, "build.kern"),
				$$"""
				fun build(workspace w) {
					w.target("app", fun(target t) {
						t.deps = ["mathx:lib"]
						t.pkg("mathx", url: "https://example.test/mathx.zip", sha256: "{{hash}}")
					})
				}
				""");
			File.WriteAllText(Path.Combine(consumer, "src", "main.kern"), ConsumerMain);

			BuildSession session = BuildSession.Open(consumer, fetcher);
			BuildTargetResult first = BuildTargetCompiler.Compile(
				session,
				session.Workspace.FindTarget("app")!,
				output: null);
			Assert.True(first.Compile.Success, string.Join('\n', first.Compile.ProjectMessages));
			Assert.False(first.UpToDate);
			KbcModule firstModule = first.Compile.Program!.Module;
			AssertMarked(FindFunction(firstModule, "double", 1), "mathx", ["fs.read", "net"]);
			AssertUnmarked(FindFunction(firstModule, "main", 0));

			const string updated = """{"name":"mathx","version":"1.0.0","permissions":["net"]}""";
			File.WriteAllText(Path.Combine(fetched.Root, PackageManifest.FileName), updated);
			File.WriteAllText(
				Path.Combine(fetched.Root, PackageManifest.SignatureFileName),
				PackageManifest.Sign(updated, privatePem));
			var cachedFetcher = new PackageFetcher(
				new FakeHandler(_ => throw new InvalidOperationException("сеть не ожидалась")),
				cache,
				publicPem);
			BuildSession reopened = BuildSession.Open(consumer, cachedFetcher);
			BuildTargetResult second = BuildTargetCompiler.Compile(
				reopened,
				reopened.Workspace.FindTarget("app")!,
				output: null);

			Assert.True(second.Compile.Success, string.Join('\n', second.Compile.ProjectMessages));
			Assert.False(second.UpToDate);
			AssertMarked(FindFunction(second.Compile.Program!.Module, "double", 1), "mathx", ["net"]);
			KbcModule stored = KbcReader.Read(
				File.ReadAllBytes(Path.Combine(consumer, "out", "app.kbc")));
			AssertMarked(FindFunction(stored, "double", 1), "mathx", ["net"]);
		}
		finally
		{
			Delete(cache);
			Delete(consumer);
		}
	}

	[Fact]
	public void Package_kbc_manifest_permissions_mark_linked_functions()
	{
		string cache = NewCacheRoot();
		string root = Path.Combine(Path.GetTempPath(), "kern-pkg-kbc-" + Guid.NewGuid().ToString("N"));
		try
		{
			string library = Path.Combine(root, "bundle");
			Directory.CreateDirectory(Path.Combine(library, "src", "bundle"));
			File.WriteAllText(Path.Combine(library, "src", "bundle", "lib.kern"), PackageSource);
			var stdout = new StringWriter();
			var stderr = new StringWriter();
			int dll = KernCli.Run(["dll", library], stdout, stderr);
			Assert.Equal(0, dll);
			Assert.Equal(string.Empty, stderr.ToString());
			string kbc = Path.Combine(library, "out", "bundle.kbc");
			Assert.True(File.Exists(kbc));

			using RSA key = RSA.Create(2048);
			string privatePem = key.ExportPkcs8PrivateKeyPem();
			string publicPem = key.ExportSubjectPublicKeyInfoPem();
			const string manifest =
				"""{"name":"bundle","version":"1.0.0","permissions":["fs.read","net"]}""";
			byte[] archive = ZipBytes(
				("bundle/kern-package.json", manifest),
				("bundle/kern-package.sig", PackageManifest.Sign(manifest, privatePem)),
				("bundle/out/bundle.kbc", File.ReadAllBytes(kbc)));
			string hash = Sha256(archive);
			var fetcher = new PackageFetcher(new FakeHandler(_ => Bytes(archive)), cache, publicPem);

			string consumer = Path.Combine(root, "consumer");
			Directory.CreateDirectory(Path.Combine(consumer, "src"));
			File.WriteAllText(
				Path.Combine(consumer, "build.kern"),
				$$"""
				fun build(workspace w) {
					w.target("app", fun(target t) {
						t.pkg("bundle", url: "https://example.test/bundle.zip", sha256: "{{hash}}")
					})
				}
				""");
			File.WriteAllText(
				Path.Combine(consumer, "src", "main.kern"),
				"use bundle.lib[double]\nfun main() -> i32 double(21)");

			BuildSession session = BuildSession.Open(consumer, fetcher);
			BuildTargetResult built = BuildTargetCompiler.CompileApp(session);

			Assert.True(built.Compile.Success, string.Join('\n', built.Compile.ProjectMessages));
			CompiledProgram program = built.Compile.Program!;
			AssertMarked(FindFunction(program.Module, "double", 1), "bundle", ["fs.read", "net"]);
			AssertUnmarked(FindFunction(program.Module, "main", 0));
			var interpreter = new Interpreter(program.Module, new NativeResolver(program.Catalog));
			Assert.Equal(KValue.I32(42), interpreter.Run("main", []));
		}
		finally
		{
			Delete(cache);
			Delete(root);
		}
	}

	[Fact]
	public void Package_kbc_is_added_to_kbc_paths()
	{
		string cache = NewCacheRoot();
		try
		{
			byte[] archive = Zip(("out/bundle.kbc", "not-a-real-kbc"));
			string hash = Sha256(archive);
			var fetcher = new PackageFetcher(new FakeHandler(_ => Bytes(archive)), cache);
			var target = new TargetModel
			{
				Name = "app",
				Packages = [Package("bundle", "https://example.test/bundle.zip", hash)],
			};
			var workspace = new BuildModel
			{
				Root = cache,
				Name = "consumer",
				Compiler = CompilerSettingsModel.Default,
				Targets = [target],
			};

			PackageResolver.Result result = PackageResolver.Resolve(
				workspace,
				fetcher,
				(_, _) => throw new InvalidOperationException("проект не ожидался"));

			string path = Assert.Single(result.Workspace.Targets[0].KbcPaths);
			Assert.Equal("bundle.kbc", Path.GetFileName(path));
			Assert.Empty(result.Projects);
		}
		finally
		{
			Delete(cache);
		}
	}

	private static PackageModel Package(string name, string url, string sha256) => new()
	{
		Name = name,
		Url = url,
		Sha256 = sha256,
	};

	private static string NewCacheRoot() =>
		Path.Combine(Path.GetTempPath(), "kern-pkg-tests-" + Guid.NewGuid().ToString("N"));

	private static byte[] Zip(params (string Path, string Text)[] files)
	{
		using var memory = new MemoryStream();
		using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
		{
			foreach (var (path, text) in files)
			{
				ZipArchiveEntry entry = archive.CreateEntry(path);
				using var writer = new StreamWriter(entry.Open());
				writer.Write(text);
			}
		}

		return memory.ToArray();
	}

	private static byte[] ZipBytes(params (string Path, object Content)[] files)
	{
		using var memory = new MemoryStream();
		using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
		{
			foreach (var (path, content) in files)
			{
				ZipArchiveEntry entry = archive.CreateEntry(path);
				if (content is byte[] bytes)
				{
					using Stream stream = entry.Open();
					stream.Write(bytes);
				}
				else
				{
					using var writer = new StreamWriter(entry.Open());
					writer.Write((string)content);
				}
			}
		}

		return memory.ToArray();
	}

	private static byte[] ZipWithManifest(string name, string manifest, string privatePem) =>
		Zip(
			($"{name}/kern-package.json", manifest),
			($"{name}/kern-package.sig", PackageManifest.Sign(manifest, privatePem)),
			($"{name}/build.kern", PackageBuild),
			($"{name}/src/lib.kern", PackageSource));

	private static FunctionDef FindFunction(KbcModule module, string name, int arity)
	{
		FunctionDef[] matches =
		[
			.. module.FunctionPool.Where(function =>
				function.Name == name && function.ParamCount == arity),
		];
		return Assert.Single(matches);
	}

	private static void AssertMarked(FunctionDef function, string name, IReadOnlyList<string> permissions)
	{
		AttributeUse package = Assert.Single(function.Attributes,
			attribute => attribute.Name == PackageProvenance.AttributeName);
		Assert.Equal(KConst.Str(name), Assert.Single(package.Args));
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

	private static string Sha256(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

	private static HttpResponseMessage Bytes(byte[] bytes) => new(System.Net.HttpStatusCode.OK)
	{
		Content = new ByteArrayContent(bytes),
	};

	private static void Delete(string directory)
	{
		try
		{
			if (Directory.Exists(directory))
				Directory.Delete(directory, recursive: true);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			// Временный каталог мог остаться занятым — тест уже завершил проверки.
		}
	}

	private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
	{
		protected override HttpResponseMessage Send(
			HttpRequestMessage request,
			CancellationToken cancellationToken) => respond(request);

		protected override Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken) => Task.FromResult(respond(request));
	}
}
