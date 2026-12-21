using Kern.Binding.Resolution;
using Kern.Lib.Ffi.Native;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class FfiLifetimeTests
{
	private static string PlatformLibrary => OperatingSystem.IsWindows() ? "msvcrt.dll" :
		OperatingSystem.IsMacOS() ? "/usr/lib/libSystem.B.dylib" : "libc.so.6";

	[Theory]
	[InlineData(16)]
	[InlineData(17)]
	public void Callback_argument_limit(int count)
	{
		string args = string.Join(", ", Enumerable.Range(1, count).Select(i => $"i32 a{i}"));
		string types = string.Join(",", Enumerable.Repeat("i32", count));
		string source = $$"""
			use kern.ffi[native_lib]
			fun sum({{args}}) -> i32 a1 + a16
			fun probe() -> bool {
				var handle = ffi.callback("i32({{types}})", sum)
				handle.close()
				handle.closed
			}
			""";
		KValue Probe() => StdPipeline.RunWithLibraries(source, "probe", [typeof(NativeLibApi).Assembly]);
		if (count == 16)
			Assert.True(Probe().AsBool);
		else
			Assert.Contains("16 аргументов", Assert.Throws<KernPanic>(() => Probe()).Message);
	}

	[Fact]
	public void Calling_conventions_can_be_explicit_and_canonicalized()
	{
		using var library = NativeLibApi.Open(PlatformLibrary);
		var box = new KNativeBox(library);
		Assert.Equal("i32(i32)", NativeLibApi.Fn(box, "abs", "cdecl i32(i32)").Signature);
		Assert.Equal("void([i32], i64, i64, stdcall fn(ptr, ptr)->i32)",
			NativeLibApi.Fn(box, "qsort", "void([i32],i64,i64,stdcall fn(ptr,ptr)->i32)").Signature);
		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(box, "abs", "fastcall i32(i32)"));
		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(box, "abs", "i32(stdcall i32)"));
		if (!OperatingSystem.IsWindows()) return;
		using var kernel = NativeLibApi.Open("kernel32.dll");
		foreach (string convention in new[] { "stdcall", "winapi" })
		{
			var getPid = NativeLibApi.Fn(new KNativeBox(kernel), "GetCurrentProcessId", convention + " u32()");
			Assert.Equal((long)Environment.ProcessId,
				NativeFnApi.Call(new KNativeBox(getPid), KValue.Obj(new KList(null, []))).AsI64);
		}
	}

	[Fact]
	public void Persistent_callback_is_reusable_and_close_is_idempotent()
	{
		const string source = """
			use kern.ffi[native_lib]
			fun compare(i64 a, i64 b) -> i32 ffi.read_i32(a) - ffi.read_i32(b)
			fun probe(str library) -> bool {
				var lib = native_lib(library)
				var cmp = ffi.callback("cdecl i32(ptr, ptr)", compare)
				var values = [5, 1, 3]
				var sort = lib.fn("qsort", "void([i32], i64, i64, fn(ptr, ptr)->i32)")
				sort.call(<object>[values, 3, 4, cmp])
				var first = values[0]
				values[0] = 9
				sort.call(<object>[values, 3, 4, cmp])
				cmp.check()
				cmp.close()
				cmp.close()
				lib.close()
				first == 1 && values[0] == 3 && cmp.closed
			}
			""";
		Assert.True(StdPipeline.RunWithLibraries(source, "probe", [typeof(NativeLibApi).Assembly],
			KValue.Str(PlatformLibrary)).AsBool);
	}

	[Fact]
	public void Raw_pointer_survives_gc_and_panic_is_reported_by_check()
	{
		const string source = """
			use kern.ffi[native_lib]
			fun broken(i64 a, i64 b) -> i32 panic("ошибка сравнения")
			fun create() -> native_callback ffi.callback("i32(ptr, ptr)", broken)
			fun sort(str library, i64 pointer) {
				var lib = native_lib(library)
				lib.fn("qsort", "void([i32], i64, i64, ptr)").call(<object>[[2, 1], 2, 4, pointer])
				lib.close()
			}
			fun mismatch(native_lib lib, native_callback handle) {
				lib.fn("qsort", "void([i32], i64, i64, stdcall fn(ptr, ptr)->i32)").call(<object>[[2, 1], 2, 4, handle])
			}
			""";
		var catalog = StdPipeline.Catalog(typeof(NativeLibApi).Assembly);
		var vm = new Interpreter(StdPipeline.Compile(source, catalog).Module, new NativeResolver(catalog));
		var value = vm.Run("create");
		var box = Assert.IsType<KNativeBox>(value.Ref);
		try
		{
			using var library = NativeLibApi.Open(PlatformLibrary);
			long pointer = NativeCallbackApi.Pointer(box);
			Assert.Contains("ожидается callback", Assert.Throws<KernPanic>(() =>
				vm.Run("mismatch", KValue.Obj(new KNativeBox(library)), value)).Message);
			GC.Collect();
			GC.WaitForPendingFinalizers();
			vm.Run("sort", KValue.Str(PlatformLibrary), KValue.I64(pointer));
			Assert.Contains("ошибка сравнения", Assert.Throws<KernPanic>(() => NativeCallbackApi.Check(box)).Message);
		}
		finally { NativeCallbackApi.Close(box); }
		Assert.Throws<KernPanic>(() => NativeCallbackApi.Pointer(box));
	}
}
