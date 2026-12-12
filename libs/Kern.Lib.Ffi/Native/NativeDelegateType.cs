using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;

namespace Kern.Lib.Ffi.Native;

/// <summary>
/// Создаёт канонический cdecl-делегат для сигнатуры. Одним и тем же типом
/// вызывается нативная функция и создаётся обратный вызов, поэтому сигнатуры
/// кэшируются по текстовому виду.
/// </summary>
internal static class NativeDelegateType
{
	private static readonly ModuleBuilder Module = AssemblyBuilder.DefineDynamicAssembly(
		new AssemblyName("Kern.Lib.Ffi.Delegates"), AssemblyBuilderAccess.Run)
		.DefineDynamicModule("Kern.Lib.Ffi.Delegates");
	private static readonly ConstructorInfo ConventionConstructor =
		typeof(UnmanagedFunctionPointerAttribute).GetConstructor([typeof(CallingConvention)])!;
	private static readonly Lock Gate = new();
	private static readonly Dictionary<string, Type> Types = new(StringComparer.Ordinal);

	public static Type For(NativeSignature signature)
	{
		string key = signature.ToString();
		lock (Gate)
		{
			if (Types.TryGetValue(key, out Type? type))
				return type;
			type = Build(signature, Types.Count);
			Types.Add(key, type);
			return type;
		}
	}

	private static Type Build(NativeSignature signature, int index)
	{
		// Флаги и HideBySig повторяют обычный C#-делегат: без них среда может
		// сгенерировать некорректный thunk и потерять регистры аргументов.
		TypeBuilder builder = Module.DefineType(
			$"KernFfiDelegate_{index}",
			TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.AutoClass |
				TypeAttributes.AnsiClass,
			typeof(MulticastDelegate));
		builder.SetCustomAttribute(new CustomAttributeBuilder(
			ConventionConstructor, [CallingConvention.Cdecl]));

		ConstructorBuilder constructor = builder.DefineConstructor(
			MethodAttributes.Public | MethodAttributes.HideBySig |
				MethodAttributes.SpecialName | MethodAttributes.RTSpecialName,
			CallingConventions.Standard,
			[typeof(object), typeof(nint)]);
		constructor.SetImplementationFlags(MethodImplAttributes.Runtime);

		MethodBuilder invoke = builder.DefineMethod(
			"Invoke",
			MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.NewSlot |
				MethodAttributes.HideBySig,
			signature.Return.Clr,
			[.. signature.Params.Select(parameter => parameter.Clr)]);
		invoke.SetImplementationFlags(MethodImplAttributes.Runtime);
		return builder.CreateType()!;
	}
}
