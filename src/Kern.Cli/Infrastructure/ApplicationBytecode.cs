using Kern.Bytecode;
using Kern.Cli.Build;
using Kern.Compiler.Optimization;

namespace Kern.Cli.Infrastructure;

internal static class ApplicationBytecode
{
	/// <summary>Сокращаем каталог только после линковки. Рефлексия видит и невызванные методы.</summary>
	public static byte[] Write(CompiledProgram program)
	{
		KbcModule module = program.Module;
		if (module.EntryPoint >= 0)
		{
			// reflect.functions() перечисляет только вызываемые функции. Для поиска
			// методов и свойств дополнительно нужны сами описания членов.
			bool reflectMembers = NativeCompiler.UsedDescriptors(program).Any(pair =>
				pair.Descriptor?.Method?.DeclaringType?.Namespace is null or "Kern.Runtime.Reflection");
			DeadFunctionEliminator.CompactNatives(module, reflectMembers);
		}
		return KbcWriter.Write(module);
	}
}
