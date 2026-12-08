using System.Runtime.InteropServices;
using Kern.Lib.Ffi.Native;
using Kern.Runtime.Threading;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>FFI: загрузка C-библиотеки, поиск функции, сигнатуры и вызов cdecl.</summary>
public sealed class FfiTests
{
	private static string PlatformLibrary() =>
		RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
			? "msvcrt.dll"
			: RuntimeInformation.IsOSPlatform(OSPlatform.OSX)
				? "/usr/lib/libSystem.B.dylib"
				: "libc.so.6";

	private static string MathLibrary() => OperatingSystem.IsLinux() ? "libm.so.6" : PlatformLibrary();

	[Fact]
	public void Kern_ffi_copies_primitive_out_parameters_back_into_shared_values()
	{
		const string source = """
			use kern.ffi[native_lib]

			fun probe(str library) -> bool {
				var lib = native_lib(library)
				var exponent = shared<i32>(-1)
				var integer = shared<f64>(-1.0)
				var fraction = lib.fn("frexp", "f64(f64, *i32)").call(<object>[8.0, exponent])
				var decimal = lib.fn("modf", "f64(f64, *f64)").call(<object>[3.5, integer])
				lib.close()
				exponent.value == 4 && integer.value == 3.0 &&
					fraction is f64 f && f == 0.5 && decimal is f64 d && d == 0.5
			}
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.RunWithLibraries(source, "probe", [typeof(NativeLibApi).Assembly],
			KValue.Str(MathLibrary())));
	}

	[Fact]
	public void Ffi_reference_parameters_reject_plain_values_wrong_types_and_unsupported_signatures()
	{
		using KernNativeLib library = NativeLibApi.Open(MathLibrary());
		var lib = new KNativeBox(library);
		var function = new KNativeBox(NativeLibApi.Fn(lib, "frexp", "f64(f64, *i32)"));
		var wrong = new KernShared(KValue.I64(9));
		Assert.Throws<KernPanic>(() => NativeFnApi.Call(function,
			KValue.Obj(new KList(null, [KValue.F64(8), KValue.I32(0)]))));
		Assert.Throws<KernPanic>(() => NativeFnApi.Call(function,
			KValue.Obj(new KList(null, [KValue.F64(8), KValue.Obj(new KNativeBox(wrong))]))));
		Assert.Equal(KValue.I64(9), wrong.Value);
		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(lib, "frexp", "f64(f64, *str)"));
		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(lib, "frexp", "*i32(f64)"));
		Assert.Equal("f64(f64, *i32)", NativeFnApi.Signature(function));
	}

	[Fact]
	public void Strlen_returns_utf8_byte_length()
	{
		using KernNativeLib library = NativeLibApi.Open(PlatformLibrary());
		Assert.True(NativeLibApi.Has(new KNativeBox(library), "strlen"));

		KernNativeFn function = NativeLibApi.Fn(new KNativeBox(library), "strlen", "i64(str)");
		KValue result = NativeFnApi.Call(
			new KNativeBox(function),
			KValue.Obj(new Kern.Vm.Values.KList(null, [KValue.Str("Привет")])));

		Assert.Equal(12L, result.AsI64);
	}

	[Fact]
	public void Abs_reads_and_writes_i32()
	{
		using KernNativeLib library = NativeLibApi.Open(PlatformLibrary());
		KernNativeFn function = NativeLibApi.Fn(new KNativeBox(library), "abs", "i32(i32)");

		KValue result = NativeFnApi.Call(
			new KNativeBox(function),
			KValue.Obj(new Kern.Vm.Values.KList(null, [KValue.I32(-42)])));

		Assert.Equal(42, result.AsI32);
	}

	[Fact]
	public void Atof_returns_f64()
	{
		using KernNativeLib library = NativeLibApi.Open(PlatformLibrary());
		KernNativeFn function = NativeLibApi.Fn(new KNativeBox(library), "atof", "f64(str)");

		KValue result = NativeFnApi.Call(
			new KNativeBox(function),
			KValue.Obj(new Kern.Vm.Values.KList(null, [KValue.Str("1.5")])));

		Assert.Equal(1.5, result.AsF64);
	}

	[Fact]
	public void Unknown_symbol_and_bad_signature_are_panics()
	{
		using KernNativeLib library = NativeLibApi.Open(PlatformLibrary());
		Assert.False(NativeLibApi.Has(new KNativeBox(library), "no_such_kern_symbol"));

		Assert.Throws<KernPanic>(() =>
			NativeLibApi.Fn(new KNativeBox(library), "no_such_kern_symbol", "void()"));
		Assert.Throws<KernPanic>(() =>
			NativeLibApi.Fn(new KNativeBox(library), "strlen", "wat(str)"));
		Assert.Throws<KernPanic>(() =>
			NativeLibApi.Fn(new KNativeBox(library), "strlen", "i64(void)"));
	}

	[Fact]
	public void Wrong_argument_count_is_a_panic()
	{
		using KernNativeLib library = NativeLibApi.Open(PlatformLibrary());
		KernNativeFn function = NativeLibApi.Fn(new KNativeBox(library), "strlen", "i64(str)");

		Assert.Throws<KernPanic>(() =>
			NativeFnApi.Call(
				new KNativeBox(function),
				KValue.Obj(new Kern.Vm.Values.KList(null, []))));
	}

	[Fact]
	public void Function_exposes_name_and_signature()
	{
		using KernNativeLib library = NativeLibApi.Open(PlatformLibrary());
		KernNativeFn function = NativeLibApi.Fn(new KNativeBox(library), "strlen", "i64(str)");

		Assert.Equal("strlen", NativeFnApi.Name(new KNativeBox(function)));
		Assert.Equal("i64(str)", NativeFnApi.Signature(new KNativeBox(function)));
	}
}
