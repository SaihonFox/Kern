using System.Runtime.InteropServices;
using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Lib.Ffi.Native;

/// <summary>
/// Загруженная C/C++ библиотека (<c>native_lib lib("sqlite3")</c>).
/// </summary>
[KernType("native_lib")]
public sealed class KernNativeLib : IDisposable
{
	private readonly nint _handle;
	private readonly Dictionary<string, KernNativeStruct> _structs = new(StringComparer.Ordinal);
	private bool _closed;

	internal KernNativeLib(string name, nint handle, TypeFactory? types)
	{
		Name = name;
		_handle = handle;
		Types = types;
	}

	public string Name { get; }

	internal nint Handle => _handle;

	internal TypeFactory? Types { get; }

	internal bool IsClosed => _closed;

	internal IReadOnlyDictionary<string, KernNativeStruct> Structs => _structs;

	internal nint Export(string symbol)
	{
		ThrowIfClosed();
		if (!NativeLibrary.TryGetExport(_handle, symbol, out nint address))
			throw new KernPanic($"ffi: в библиотеке '{Name}' нет функции '{symbol}'");
		return address;
	}

	internal bool HasExport(string symbol)
	{
		ThrowIfClosed();
		return NativeLibrary.TryGetExport(_handle, symbol, out _);
	}

	internal bool HasStruct(string name) => _structs.ContainsKey(name);

	internal bool TryGetStruct(string name, out KernNativeStruct structure) =>
		_structs.TryGetValue(name, out structure!);

	internal void RegisterStruct(KernNativeStruct structure)
	{
		if (!_structs.TryAdd(structure.Name, structure))
			throw new KernPanic(
				$"ffi: структура '{structure.Name}' уже объявлена в библиотеке '{Name}'");
	}

	internal void ThrowIfClosed()
	{
		if (_closed)
			throw new KernPanic($"ffi: библиотека '{Name}' уже закрыта");
	}

	public void Dispose()
	{
		if (_closed)
			return;
		_closed = true;
		NativeLibrary.Free(_handle);
	}

	internal static KernNativeLib Open(string name, TypeFactory? types = null)
	{
		if (string.IsNullOrWhiteSpace(name))
			throw new KernPanic("ffi: имя библиотеки не может быть пустым");
		foreach (string candidate in Candidates(name))
		{
			if (NativeLibrary.TryLoad(candidate, out nint handle))
				return new KernNativeLib(name, handle, types);
		}

		throw new KernPanic(
			$"ffi: не удалось загрузить библиотеку '{name}' (пробовали: {string.Join(", ", Candidates(name))})");
	}

	private static IEnumerable<string> Candidates(string name)
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string candidate in RawCandidates(name))
		{
			if (seen.Add(candidate))
				yield return candidate;
		}
	}

	private static IEnumerable<string> RawCandidates(string name)
	{
		if (File.Exists(name))
			yield return Path.GetFullPath(name);
		yield return name;
		if (Path.HasExtension(name))
			yield break;
		yield return name + ".dll";
		yield return "lib" + name + ".dll";
		yield return name + ".so";
		yield return "lib" + name + ".so";
		yield return "lib" + name + ".so.6";
		yield return name + ".dylib";
		yield return "lib" + name + ".dylib";
	}

	internal static KernNativeLib Require(KNativeBox self) => self.Value switch
	{
		KernNativeLib library => library,
		_ => throw new KernPanic($"native_lib: ожидалась библиотека, получено {self.Value.GetType().Name}"),
	};
}

/// <summary>Члены типа <c>native_lib</c>.</summary>
[KernType("native_lib")]
public static class NativeLibApi
{
	[KernCtor]
	[KernName("native_lib")]
	public static KernNativeLib Open(Interpreter interpreter, string name) =>
		KernNativeLib.Open(name, interpreter.Types);

	[KernIgnore]
	public static KernNativeLib Open(string name) => KernNativeLib.Open(name);

	[KernProperty]
	public static string Name(KNativeBox self) => KernNativeLib.Require(self).Name;

	/// <summary><c>lib.fn("strlen", "i64(str)")</c>: найти символ и разобрать сигнатуру.</summary>
	[KernMember]
	public static KernNativeFn Fn(KNativeBox self, string symbol, string signature)
	{
		KernNativeLib library = KernNativeLib.Require(self);
		NativeSignature parsed = NativeSignature.Parse(signature, library.Structs);
		return new KernNativeFn(library, symbol, library.Export(symbol), parsed);
	}

	/// <summary>
	/// Объявить C-структуру: <c>lib.struct("Point", "f64 x, f64 y")</c>.
	/// Вложенные структуры должны быть объявлены раньше.
	/// </summary>
	[KernMember]
	public static KernNativeStruct Struct(KNativeBox self, string name, string layout) =>
		KernNativeStruct.Create(KernNativeLib.Require(self), name, layout, 0);

	/// <summary>Структура с явным <c>#pragma pack</c>: 0 — естественное выравнивание.</summary>
	[KernMember]
	public static KernNativeStruct Struct(KNativeBox self, string name, string layout, int pack) =>
		KernNativeStruct.Create(KernNativeLib.Require(self), name, layout, pack);

	[KernMember]
	public static bool Has(KNativeBox self, string symbol) =>
		KernNativeLib.Require(self).HasExport(symbol);

	[KernMember]
	public static void Close(KNativeBox self) => KernNativeLib.Require(self).Dispose();
}
