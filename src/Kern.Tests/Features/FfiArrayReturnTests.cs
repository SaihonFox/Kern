using Kern.Lib.Ffi;
using Kern.Lib.Ffi.Native;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

public sealed class FfiArrayReturnTests
{
	private static string PlatformLibrary => OperatingSystem.IsWindows() ? "msvcrt.dll" :
		OperatingSystem.IsMacOS() ? "/usr/lib/libSystem.B.dylib" : "libc.so.6";

	[Fact]
	public void Pointer_into_temporary_string_is_copied_and_null_is_nil()
	{
		const string source = """
			use kern.ffi[native_lib]
			fun probe(str library, i32 letter) -> object {
				var lib = native_lib(library)
				var find = lib.fn("strchr", "u8[3](str, i32)")
				var result = find.call(<object>["abcd", letter])
				lib.close()
				result
			}
			""";
		KValue Find(int letter) => StdPipeline.RunWithLibraries(source, "probe", [typeof(NativeLibApi).Assembly],
			KValue.Str(PlatformLibrary), KValue.I32(letter));
		KList copy = Assert.IsType<KList>(Find('b').Ref);
		Assert.Equal(3, copy.Count);
		Assert.Equal(KValue.U8(98), copy[0]);
		Assert.Equal(KValue.U8(99), copy[1]);
		Assert.Equal(KValue.U8(100), copy[2]);
		Assert.Equal(KValue.Nil, Find('z'));
	}

	[Fact]
	public void Borrowed_integer_buffer_remains_owned_by_caller()
	{
		using var library = NativeLibApi.Open(PlatformLibrary);
		string size = IntPtr.Size == 8 ? "u64" : "u32";
		var fill = NativeLibApi.Fn(new KNativeBox(library), "memset", $"i32[ 4 ](ptr, i32, {size})");
		Assert.Equal($"i32[4](ptr, i32, {size})", fill.Signature);
		long address = FfiModule.Alloc(16);
		try
		{
			var args = new KList(null, [KValue.I64(address), KValue.I32(255), KValue.I64(16)]);
			var copy = Assert.IsType<KList>(NativeFnApi.Call(new KNativeBox(fill), KValue.Obj(args)).Ref);
			FfiModule.WriteI32(address, 42);
			Assert.Equal(4, copy.Count);
			Assert.All(copy.Items, value => Assert.Equal(KValue.I32(-1), value));
		}
		finally
		{
			FfiModule.Free(address);
		}
	}

	[Theory]
	[InlineData("i32[]()")]
	[InlineData("i32[0]()")]
	[InlineData("i32[-1]()")]
	[InlineData("i32[1048577]()")]
	[InlineData("i32[4294967297]()")]
	[InlineData("str[1]()")]
	[InlineData("void[1]()")]
	[InlineData("[i32][2]()")]
	[InlineData("i32(i32[3])")]
	[InlineData("void(fn()->i32[3])")]
	public void Invalid_array_signatures_are_rejected(string signature)
	{
		using var library = NativeLibApi.Open(PlatformLibrary);
		Assert.Throws<KernPanic>(() => NativeLibApi.Fn(new KNativeBox(library), "strlen", signature));
	}
}
