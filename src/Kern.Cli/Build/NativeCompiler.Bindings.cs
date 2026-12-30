using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Kern.Binding.Generation;
using Kern.Bytecode;
using Kern.Cli.Infrastructure;
using Kern.Runtime.Core;

namespace Kern.Cli.Build;

internal static partial class NativeCompiler
{
	private static Assembly[] LinkedAssemblies(CompiledProgram program) =>
		[.. program.Catalog.Modules.Select(m => m.ClrType.Assembly)
			.Concat(program.Catalog.Types.Select(t => t.ClrType.Assembly))
			.Where(a => !a.IsDynamic && a.GetName().Name?.StartsWith("Kern.Lib.", StringComparison.Ordinal) == true)
			.Distinct()];

	// В одиночном хосте нет каталога libs. Передаём сборщику точные DLL, уже выбранные LibraryResolver.
	private static string? WriteReferences(CompiledProgram program, string scratch)
	{
		var libraries = LinkedAssemblies(program);
		if (libraries.Length == 0) return null;
		string manifest = Path.Combine(scratch, "KernLinked.g.cs");
		string props = Path.Combine(scratch, "KernLinked.props");
		var items = new XElement("ItemGroup", new XElement("Compile", new XAttribute("Include", manifest)));
		var source = new StringBuilder("""
			namespace Kern.Cli.Infrastructure;
			internal static partial class EmbeddedProgram
			{
				static partial void AddLinkedLibraries(List<System.Reflection.Assembly> assemblies)
				{
			""");
		foreach (var library in libraries)
		{
			string name = library.GetName().Name!;
			if (name.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '_' or '-')))
				throw new BuildException($"Недопустимое имя внешней сборки: {name}");
			items.Add(new XElement("Reference", new XAttribute("Include", name), new XElement("HintPath", LibraryResolver.RequireExternalPath(library))));
			items.Add(new XElement("TrimmerRootAssembly", new XAttribute("Include", name)));
			source.AppendLine($"assemblies.Add(System.Reflection.Assembly.Load({Literal(name)}));");
		}
		File.WriteAllText(manifest, source.AppendLine("} }").ToString());
		new XElement("Project", items).Save(props);
		return props;
	}

	private static string Literal(string value) => "\"" + JsonEncodedText.Encode(value) + "\"";

	// Для закрытого набора вызовов триммер может удалить неиспользуемые части std.
	internal static string? StaticHostBindings(CompiledProgram program)
	{
		if (LinkedAssemblies(program).Length != 0)
			return null;
		var keys = new HashSet<string>(StringComparer.Ordinal);
		foreach (var (key, descriptor) in UsedDescriptors(program))
		{
			if (descriptor?.Method is null || key.StartsWith("dotnet:", StringComparison.Ordinal) ||
				descriptor is { Owner: "method_info", Name: "call" or "call_static" } or { Owner: "property_info", Name: "get" or "set" })
				return null;
			keys.Add(key);
		}
		var table = StaticNativeTableGenerator.Generate(program.Catalog, d => keys.Contains(d.NativeKey),
			"Kern.Cli.Infrastructure", "KernDirectBindings", emitEmpty: true, nativeAot: true);
		return table.Diagnostics.Count == 0 && keys.SetEquals(table.Keys) ? table.Source : null;
	}

	private static string? WriteBindings(CompiledProgram program, string scratch)
	{
		if (!TryGenerateBindings(program, out string? source, out string? reason))
			throw new BuildException(reason!);
		if (source == null) return null;
		string file = Path.Combine(scratch, "KernDirectBindings.g.cs");
		File.WriteAllText(file, source);
		return file;
	}

	internal static bool TryGenerateBindings(CompiledProgram program, out string? source, out string? reason)
	{
		source = reason = null;
		var generated = new StringBuilder();
		Specializations? known = null;
		var direct = new HashSet<string>(StringComparer.Ordinal);
		foreach (var (key, descriptor) in UsedDescriptors(program).DistinctBy(x => x.Key))
		{
			if (key.StartsWith("dotnet:", StringComparison.Ordinal))
			{
				if (known is null)
				{
					known = new Specializations(program.Module);
					if (!known.Collect(out reason))
						return false;
				}
				if (!TryAppendClr(generated, program, key, descriptor, known, out reason))
					return false;
				continue;
			}
			if (descriptor?.Method is { IsGenericMethodDefinition: true } method)
			{
				if (StaticNativeTableGenerator.RequiresInstantiation(method))
				{
					reason = $"NativeAOT: generic-натив {method.Name} требует динамических типов";
					return false;
				}
				direct.Add(key);
			}
		}

		// Встроенные таблицы уже содержат часть стёртых обобщённых методов std.
		direct.ExceptWith(CoreNativeTable.Create().Keys);
		direct.ExceptWith(StdNativeTable.Create().Keys);
		if (direct.Count == 0 && generated.Length == 0)
			return true;

		var table = StaticNativeTableGenerator.Generate(program.Catalog, d => direct.Contains(d.NativeKey),
			"Kern.Cli.Infrastructure", "KernDirectBindings", emitEmpty: true);
		if (table.Diagnostics.Count > 0)
		{
			reason = "NativeAOT: " + table.Diagnostics[0];
			return false;
		}

		string addTable = table.Keys.Count > 0 ? "\t\ttable.AddRange(KernDirectBindings.Create());\n" : string.Empty;
		source = table.Source + """
			internal sealed partial class ProgramNatives
			{
				static partial void AddPublished(NativeTable table)
				{
			""" + Environment.NewLine + addTable + generated + "} }";
		return true;
	}
}
