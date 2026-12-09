using System.Reflection;
using System.Runtime.InteropServices;
using Kern.Binding.Catalog;
using Kern.Binding.Resolution;
using Kern.Lib.Ffi;
using Kern.Lib.Ffi.Native;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>FFI v2: структуры, массивы, обратные вызовы и работа с памятью.</summary>
public sealed class FfiAdvancedTests
{
	private static string PlatformLibrary() =>
		RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
			? "msvcrt.dll"
			: RuntimeInformation.IsOSPlatform(OSPlatform.OSX)
				? "/usr/lib/libSystem.B.dylib"
				: "libc.so.6";

	private static KernPanic RunPanics(
		string source,
		string function,
		Assembly[] libraries,
		params KValue[] arguments)
	{
		NativeCatalog catalog = StdPipeline.Catalog(libraries);
		var compiled = StdPipeline.Compile(source, catalog);
		var interpreter = new Interpreter(compiled.Module, new NativeResolver(catalog));
		return Assert.Throws<KernPanic>(() => interpreter.Run(function, arguments));
	}

	[Fact]
	public void Struct_layout_computes_offsets_size_alignment_and_packing()
	{
		using KernNativeLib library = NativeLibApi.Open(PlatformLibrary());
		var lib = new KNativeBox(library);

		KernNativeStruct mixed = NativeLibApi.Struct(lib, "MixedLayout", "u8 a, i32 b, u8 c");
		Assert.Equal(12, mixed.Size);
		Assert.Equal(4, mixed.Align);
		AssertFieldOffset(mixed, "a", 0);
		AssertFieldOffset(mixed, "b", 4);
		AssertFieldOffset(mixed, "c", 8);

		KernNativeStruct packed = NativeLibApi.Struct(lib, "PackedLayout", "u8 a, i32 b, u8 c", 1);
		Assert.Equal(6, packed.Size);
		Assert.Equal(1, packed.Align);
		AssertFieldOffset(packed, "b", 1);
		AssertFieldOffset(packed, "c", 5);

		KernNativeStruct inner = NativeLibApi.Struct(lib, "InnerLayout", "i32 x, i32 y");
		KernNativeStruct outer = NativeLibApi.Struct(
			lib, "OuterLayout", "u8 tag, InnerLayout inner, u8 tail");
		Assert.Equal(8, inner.Size);
		Assert.Equal(16, outer.Size);
		Assert.Equal(4, outer.Align);
		AssertFieldOffset(outer, "inner", 4);
		AssertFieldOffset(outer, "tail", 12);
	}

	[Fact]
	public void Struct_new_accepts_lists_and_dicts_and_fills_missing_fields()
	{
		using KernNativeLib library = NativeLibApi.Open(PlatformLibrary());
		var lib = new KNativeBox(library);
		KernNativeStruct point = NativeLibApi.Struct(lib, "Point", "f64 x, f64 y");
		var box = new KNativeBox(point);

		KValue fromList = NativeStructApi.New(
			box,
			KValue.Obj(new KList(null, [KValue.F64(3), KValue.F64(4)])));
		var listDict = Assert.IsType<KDict>(fromList.Ref);
		Assert.Equal(KValue.F64(3), listDict.Get(KValue.Str("x")));
		Assert.Equal(KValue.F64(4), listDict.Get(KValue.Str("y")));

		var partial = new KDict(null, null);
		partial.Set(KValue.Str("x"), KValue.F64(5));
		KValue fromDict = NativeStructApi.New(box, KValue.Obj(partial));
		var dict = Assert.IsType<KDict>(fromDict.Ref);
		Assert.Equal(KValue.F64(5), dict.Get(KValue.Str("x")));
		Assert.Equal(KValue.F64(0), dict.Get(KValue.Str("y")));

		var unknown = new KDict(null, null);
		unknown.Set(KValue.Str("z"), KValue.F64(1));
		Assert.Throws<KernPanic>(() => NativeStructApi.New(box, KValue.Obj(unknown)));
	}

	[Fact]
	public void Struct_values_are_returned_by_value_and_read_from_pointers()
	{
		const string source = """
			use kern.ffi[native_lib]

			fun probe(str library) -> bool {
				var lib = native_lib(library)
				var div_t = lib.struct("div_t", "i32 quot, i32 rem")
				var divided = lib.fn("div", "div_t(i32, i32)").call([7, 2])

				var address = ffi.alloc(div_t.size)
				var value = div_t.new([9, 2])
				lib.fn("memcpy", "ptr(ptr, *div_t, u64)").call(<object>[address, value, div_t.size])
				var copied = div_t.read(address)
				ffi.free(address)

				lib.close()

				divided is dict<str, object> d &&
					d["quot"] is i32 quot && quot == 3 &&
					d["rem"] is i32 rem && rem == 1 &&
					copied is dict<str, object> c &&
					c["quot"] is i32 copied_quot && copied_quot == 9 &&
					c["rem"] is i32 copied_rem && copied_rem == 2
			}
			""";

		Assert.Equal(
			KValue.Bool(true),
			RunWithLibraries(source, "probe", KValue.Str(PlatformLibrary())));
	}

	[Fact]
	public void Qsort_sorts_an_array_through_a_kern_callback()
	{
		const string source = """
			use kern.ffi[native_lib]

			fun compare(i64 left, i64 right) -> i32 {
				var a = ffi.read_i32(left)
				var b = ffi.read_i32(right)
				if a < b { -1 } else if a > b { 1 } else { 0 }
			}

			fun probe(str library) -> bool {
				var lib = native_lib(library)
				var values = [3, 1, 2, 5, 4]
				lib.fn("qsort", "void([i32], i64, i64, fn(ptr, ptr)->i32)")
					.call(<object>[values, 5, 4, compare])
				lib.close()
				values[0] == 1 && values[1] == 2 && values[2] == 3 &&
					values[3] == 4 && values[4] == 5
			}
			""";

		Assert.Equal(
			KValue.Bool(true),
			RunWithLibraries(source, "probe", KValue.Str(PlatformLibrary())));
	}

	[Fact]
	public void Empty_array_is_passed_as_a_null_pointer()
	{
		const string source = """
			use kern.ffi[native_lib]

			fun probe(str library) {
				var lib = native_lib(library)
				lib.fn("free", "void([i32])").call(<object>[<i32>[]])
				lib.close()
			}
			""";

		RunWithLibraries(source, "probe", KValue.Str(PlatformLibrary()));
	}

	[Fact]
	public void Callback_panic_is_rethrown_after_the_native_call_returns()
	{
		const string source = """
			use kern.ffi[native_lib]

			fun compare(i64 left, i64 right) -> i32 {
				panic("сравнение запрещено")
			}

			fun probe(str library) -> bool {
				var lib = native_lib(library)
				var values = [3, 1, 2]
				lib.fn("qsort", "void([i32], i64, i64, fn(ptr, ptr)->i32)")
					.call(<object>[values, 3, 4, compare])
				lib.close()
				true
			}
			""";

		KernPanic panic = RunPanics(
			source, "probe", [typeof(NativeLibApi).Assembly], KValue.Str(PlatformLibrary()));
		Assert.Contains("сравнение запрещено", panic.Message);
	}

	[Fact]
	public void Memory_helpers_round_trip_and_reject_null_pointers()
	{
		long first = FfiModule.Alloc(16);
		long second = FfiModule.Alloc(16);
		try
		{
			FfiModule.WriteI32(first, -7);
			FfiModule.WriteF64(first + 8, 1.5);
			Assert.Equal(-7, FfiModule.ReadI32(first));
			Assert.Equal(1.5, FfiModule.ReadF64(first + 8));

			FfiModule.Copy(second, first, 16);
			Assert.Equal(-7, FfiModule.ReadI32(second));
			Assert.Equal(1.5, FfiModule.ReadF64(second + 8));

			FfiModule.WriteStr(first, "привет", 16);
			Assert.Equal("привет", FfiModule.ReadStr(first));
		}
		finally
		{
			FfiModule.Free(first);
			FfiModule.Free(second);
		}

		Assert.Throws<KernPanic>(() => FfiModule.ReadI32(0));
		Assert.Throws<KernPanic>(() => FfiModule.WriteI32(0, 1));
		Assert.Throws<KernPanic>(() => FfiModule.Alloc(0));
	}

	[Fact]
	public void Signature_rejects_returned_arrays_and_complex_callbacks()
	{
		using KernNativeLib library = NativeLibApi.Open(PlatformLibrary());
		var lib = new KNativeBox(library);

		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(lib, "strlen", "[i32](str)"));
		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(lib, "strlen", "i64(fn(i32)->str)"));
		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(lib, "strlen", "i64(fn(*i32)->i32)"));
		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(lib, "strlen", "i64(*[i32])"));
		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(lib, "strlen", "i64(*fn(i32)->i32)"));

		KernNativeStruct point = NativeLibApi.Struct(lib, "PointCallback", "i32 x");
		Assert.NotNull(point);
		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(lib, "strlen", "i64(fn(PointCallback)->i32)"));
	}

	[Fact]
	public void Struct_definitions_reject_duplicates_unknown_types_and_bad_pack()
	{
		using KernNativeLib library = NativeLibApi.Open(PlatformLibrary());
		var lib = new KNativeBox(library);

		NativeLibApi.Struct(lib, "Once", "i32 value");
		Assert.Throws<KernPanic>(() => NativeLibApi.Struct(lib, "Once", "i32 other"));
		Assert.Throws<KernPanic>(() => NativeLibApi.Struct(lib, "Bad", "Missing value"));
		Assert.Throws<KernPanic>(() => NativeLibApi.Struct(lib, "BadPack", "i32 value", 3));
		Assert.Throws<KernPanic>(() => NativeLibApi.Struct(lib, "BadField", "i32"));
		Assert.Throws<KernPanic>(() => NativeLibApi.Struct(lib, "Duplicated", "i32 value, i32 value"));
	}

	[Fact]
	public void Closed_library_rejects_lookup_and_calls()
	{
		KernNativeLib library = NativeLibApi.Open(PlatformLibrary());
		var lib = new KNativeBox(library);
		var function = new KNativeBox(NativeLibApi.Fn(lib, "strlen", "i64(str)"));
		NativeLibApi.Close(lib);

		Assert.Throws<KernPanic>(() => NativeLibApi.Has(lib, "strlen"));
		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(lib, "strlen", "i64(str)"));
		Assert.Throws<KernPanic>(() => NativeFnApi.Call(
			function,
			KValue.Obj(new KList(null, [KValue.Str("abc")]))));
	}

	private static void AssertFieldOffset(KernNativeStruct structure, string field, long expected)
	{
		Assert.Equal(expected, NativeStructApi.Offset(new KNativeBox(structure), field));
	}

	private static KValue RunWithLibraries(string source, string function, params KValue[] arguments) =>
		StdPipeline.RunWithLibraries(source, function, [typeof(NativeLibApi).Assembly], arguments);
}
