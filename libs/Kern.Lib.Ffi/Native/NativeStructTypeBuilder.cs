using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Threading;

namespace Kern.Lib.Ffi.Native;

/// <summary>
/// Создаёт CLR-структуру с явной раскладкой для передачи C-структуры через
/// P/Invoke-вызов. Поля-массивы раскладываются в отдельные поля с суффиксами.
/// </summary>
internal static class NativeStructTypeBuilder
{
	private static readonly AssemblyBuilder Assembly =
		AssemblyBuilder.DefineDynamicAssembly(
			new AssemblyName("Kern.Lib.Ffi.Dynamic"),
			AssemblyBuilderAccess.Run);
	private static readonly ModuleBuilder Module =
		Assembly.DefineDynamicModule("Kern.Lib.Ffi.Dynamic");
	private static readonly Lock Gate = new();
	private static int _next;

	public static Type Build(
		string name,
		IReadOnlyList<NativeStructField> fields,
		int size,
		int pack)
	{
		lock (Gate)
		{
			string typeName = $"KernFfiStruct_{Sanitize(name)}_{Interlocked.Increment(ref _next)}";
			TypeBuilder builder = Module.DefineType(
				typeName,
				TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.ExplicitLayout,
				typeof(ValueType));

			ConstructorInfo layoutConstructor =
				typeof(StructLayoutAttribute).GetConstructor([typeof(LayoutKind)])!;
			FieldInfo sizeField = typeof(StructLayoutAttribute).GetField(
				nameof(StructLayoutAttribute.Size))!;
			FieldInfo packField = typeof(StructLayoutAttribute).GetField(
				nameof(StructLayoutAttribute.Pack))!;
			builder.SetCustomAttribute(new CustomAttributeBuilder(
				layoutConstructor,
				[LayoutKind.Explicit],
				[sizeField, packField],
				[size, pack]));

			foreach (NativeStructField field in fields)
			{
				if (field.Type.Kind == NativeKind.Array)
				{
					for (var index = 0; index < field.Type.FixedLength; index++)
					{
						FieldBuilder element = builder.DefineField(
							$"{field.Name}_{index}",
							field.Type.Element!.Clr,
							FieldAttributes.Public);
						element.SetOffset(field.Offset + index * field.Type.Element.SizeOf());
					}
					continue;
				}

				FieldBuilder single = builder.DefineField(
					field.Name,
					field.Type.Clr,
					FieldAttributes.Public);
				single.SetOffset(field.Offset);
			}

			return builder.CreateType()!;
		}
	}

	private static string Sanitize(string name)
	{
		var characters = new char[name.Length];
		for (var index = 0; index < name.Length; index++)
			characters[index] = char.IsLetterOrDigit(name[index]) || name[index] == '_'
				? name[index]
				: '_';
		return new string(characters);
	}
}
