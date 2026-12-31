using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Kern.Binding.Catalog;
using Kern.Binding.Generation;
using Kern.Bytecode;
using Kern.Runtime.Core;
using Kern.Runtime.Reflection;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Cli.Build.Tiny;

/// <summary>Прямая линковка используемых функций Kern.Runtime с объектным файлом Tiny.</summary>
internal sealed class TinyStdLinks
{
	private static readonly Lazy<NativeCatalog> Catalog = new(() => NativeCatalog.Scan(typeof(CoreModule).Assembly));
	private static readonly Lazy<HashSet<string>> Standard = new(() => Catalog.Value.Functions
		.Where(f => f.IsBound).Select(f => f.NativeKey).ToHashSet(StringComparer.Ordinal));
	private readonly Dictionary<int, string> _calls = [];
	private string? _source;

	internal bool Required => _calls.Count != 0;

	internal void Require(string key)
	{
		if (!Standard.Value.Contains(key))
			throw TinyCompiler.Unsupported($"вызов {key}");
	}

	internal void Add(int index, string key)
	{
		Require(key);
		_calls.Add(index, key);
	}

	internal void Generate(KbcModule module)
	{
		var keys = _calls.Values.ToHashSet(StringComparer.Ordinal);
		if (keys.Any(k => k.Split('|') is ["object", "get_method" or "get_methods" or "get_property" or "methods" or "properties", ..]))
			foreach (var f in module.FunctionPool)
				if (f.NativeKey != null && f.Attributes.Any(a => a.Name is "kern.native_method" or "kern.native_property"))
					keys.Add(f.NativeKey);
		var properties = keys.Where(k => k.StartsWith("kern.test|for_all|", StringComparison.Ordinal)).ToArray();
		keys.ExceptWith(properties);
		var table = StaticNativeTableGenerator.Generate(Catalog.Value, d => keys.Contains(d.NativeKey),
			"Kern.Tiny.Std", "EntryTable", emitEmpty: true, nativeAot: true);
		if (table.Diagnostics.Count > 0 || !keys.SetEquals(table.Keys))
			throw TinyCompiler.Unsupported(table.Diagnostics.FirstOrDefault() ?? "генерацию таблицы std");

		var code = new StringBuilder(table.Source);
		code.AppendLine("internal static class Library {");
		code.AppendLine("internal static NativeTable Create() { var table = EntryTable.Create();");
		// for_all извлекает Raw из KFunc и не использует CLR-представление T.
		foreach (string key in properties)
		{
			int count = 2 + key.Split(",i32", StringSplitOptions.None).Length - 1;
			string extra = string.Concat(Enumerable.Range(2, count - 2).Select(i => $", a[{i}].AsI32"));
			code.AppendLine($"table.Add({Literal(key)}, {count}, static (vm, a, _) => {{ " +
				$"Kern.Runtime.Test.TestModule.ForAll<object>(vm, a[0], new Kern.Binding.Values.KFunc<object, bool>(a[1]){extra}); " +
				"return KValue.Void; });");
		}
		code.AppendLine("return table; }");
		// В контексте std нет точки входа и тел функций приложения.
		// Позиции методов сохраняются для прокси и вызовов через рефлексию.
		bool reflection = keys.Any(k => k.StartsWith("reflect|", StringComparison.Ordinal) ||
			k.StartsWith("method_info|", StringComparison.Ordinal));
		var schema = new KbcModule
		{
			Name = module.Name,
			TypeSigPool = [.. module.TypeSigPool],
			TypeSigListPool = [.. module.TypeSigListPool],
			TypePool = [.. module.TypePool],
			PropertyPool = [.. module.PropertyPool],
			FieldPool = [.. module.FieldPool],
			Attributes = [.. module.Attributes],
			FunctionPool = [.. module.FunctionPool.Select(f => new FunctionDef
			{
				Name = f.Name, Flags = f.Flags, OwnerType = f.OwnerType, NativeKey = f.NativeKey, NativeTypeArgs = f.NativeTypeArgs,
				ParamTypes = f.ParamTypes, ReturnType = f.ReturnType, LocalCount = f.LocalCount,
				Attributes = [.. f.Attributes], SourceFile = reflection ? f.SourceFile : null,
				LineTable = reflection && f.LineTable.Count > 0 ? [new LineEntry(0, f.LineTable[0].Line)] : [],
				Code = f.IsNative ? [] : [(int)OpCode.Stop],
			})],
		};
		code.AppendLine("internal static KValue Expression(int index) => index switch {");
		if (keys.Contains("method_info|expression|g|1|method_info"))
		{
			var reader = new Interpreter(module);
			foreach (var (index, function) in module.FunctionPool.Index())
			{
				var info = new KNativeBox(new KernMethodInfo(null, function));
				if (MethodInfoApi.Expression(reader, info).Ref is KNativeBox { Value: ExpressionNode expression })
					code.AppendLine($"{index} => KValue.Obj(new KNativeBox({Expression(expression)})),");
			}
		}
		code.AppendLine("_ => KValue.Nil };");
		string metadata = Convert.ToBase64String(KbcWriter.Write(schema));
		code.AppendLine($"internal static Kern.Bytecode.KbcModule Metadata() => Kern.Bytecode.KbcReader.Read(Convert.FromBase64String(\"{metadata}\"));");
		_source = code.AppendLine("}").ToString();
	}

	private static string Expression(ExpressionNode node) =>
		$"new Kern.Runtime.Reflection.ExpressionNode({Literal(node.Kind)}, {Literal(node.Value)}, {node.Line}, " +
		$"[{string.Join(", ", node.Children.Select(Expression))}])";

	private static string Literal(string value) => JsonSerializer.Serialize(value);

	internal void Publish(string scratch, string output, TextWriter stderr, bool verbose)
	{
		var assembly = typeof(TinyStdLinks).Assembly;
		string root = Path.Combine(scratch, "runtime");
		Directory.CreateDirectory(root);
		File.WriteAllText(Path.Combine(root, "Directory.Build.targets"), """
			<Project>
				<PropertyGroup>
					<DefineConstants>$(DefineConstants);KERN_TINY</DefineConstants>
				</PropertyGroup>
			</Project>
			""");
		foreach (string resource in assembly.GetManifestResourceNames())
		{
			string path = resource.Replace('\\', '/');
			const string wasm = "wasm/../", extra = "tiny-runtime/../";
			if (path.StartsWith(extra, StringComparison.Ordinal))
				path = path[extra.Length..];
			else if (path.StartsWith(wasm, StringComparison.Ordinal) && !path.StartsWith(wasm + "Kern.WasmHost/", StringComparison.Ordinal))
				path = path[wasm.Length..];
			else
				continue;
			string target = Path.Combine(root, path);
			Directory.CreateDirectory(Path.GetDirectoryName(target)!);
			using var input = assembly.GetManifestResourceStream(resource)!;
			using var file = File.Create(target);
			input.CopyTo(file);
		}
		foreach (string resource in assembly.GetManifestResourceNames().Where(n => n.StartsWith("TinyStd.", StringComparison.Ordinal)))
		{
			using var input = assembly.GetManifestResourceStream(resource)!;
			using var file = File.Create(Path.Combine(scratch, resource[8..]));
			input.CopyTo(file);
		}
		File.WriteAllText(Path.Combine(scratch, "Library.g.cs"), _source!);
		var project = XElement.Parse("""
			<Project Sdk="Microsoft.NET.Sdk">
				<PropertyGroup>
					<TargetFramework>net11.0</TargetFramework>
					<OutputType>Exe</OutputType>
					<Nullable>enable</Nullable>
					<ImplicitUsings>enable</ImplicitUsings>
					<AllowUnsafeBlocks>true</AllowUnsafeBlocks>
					<PublishAot>true</PublishAot>
					<OptimizationPreference>Size</OptimizationPreference>
					<InvariantGlobalization>true</InvariantGlobalization>
					<DebugType>None</DebugType>
					<NuGetAudit>false</NuGetAudit>
				</PropertyGroup>
				<ItemGroup>
					<Compile Remove="runtime/**" />
					<ProjectReference Include="runtime/Kern.Runtime/Kern.Runtime.csproj" />
					<DirectPInvoke Include="kern_tiny" />
					<NativeLibrary Include="vm.obj" />
					<LinkerArg Include="/STACK:8388608" />
				</ItemGroup>
			</Project>
			""");
		project.Save(Path.Combine(scratch, "app.csproj"));
		if (verbose) stderr.WriteLine($"native: Tiny VM, линковка std через NativeAOT ({_calls.Count} вызовов)");
		TinyCompiler.Execute(new ProcessStartInfo("dotnet")
		{
			WorkingDirectory = scratch,
			ArgumentList = { "publish", "app.csproj", "-c", "Release", "-r", "win-x64", "-o", "publish", "-v:q", "-p:NuGetAudit=false" },
		});
		string publish = Path.Combine(scratch, "publish");
		if (_calls.Values.Any(k => k.StartsWith("kern.image|", StringComparison.Ordinal) || k.StartsWith("bitmap|", StringComparison.Ordinal)))
		{
			Directory.CreateDirectory(output);
			File.Copy(Path.Combine(publish, "libSkiaSharp.dll"), Path.Combine(output, "libSkiaSharp.dll"), true);
		}
		File.Copy(Path.Combine(publish, "app.exe"), Path.Combine(scratch, "app.exe"));
	}
}
