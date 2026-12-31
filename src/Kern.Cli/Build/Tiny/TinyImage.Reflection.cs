using System.Text;
using Kern.Bytecode;
using static Kern.Cli.Build.Tiny.TinyCompiler;

namespace Kern.Cli.Build.Tiny;

internal static partial class TinyImage
{
	private static bool ReflectionOwner(string? key) => key?.Split('|')[0] is "object" or "field_info" or
		"method_info" or "property_info" or "attribute_info" or "reflect" or "type_builder";

	// Поиск у встроенных и унаследованных типов использует каталог Kern.Runtime.
	private static bool NeedsNativeLookup(KbcModule module, HashSet<int> used)
	{
		bool dynamicTypes = used.Any(i => module.FunctionPool[i].NativeKey == "reflect|define_type|m|1|str");
		foreach (var method in module.FunctionPool)
		{
			int[] code = method.Code;
			for (int pc = 0; pc < code.Length;)
			{
				var op = (OpCode)code[pc++];
				if (op == OpCode.TypeOfSig)
				{
					var sig = module.TypeSigPool[code[pc]];
					var type = module.TypePool.Find(t => t.FullName == sig.Canonical);
					if (type == null ? !dynamicTypes : type.Parents.Count > 0 || type.Methods.Any(i => module.FunctionPool[i].IsNative))
						return true;
				}
				pc += OpCodeInfo.OperandCount(op);
			}
		}
		return false;
	}

	// Дескрипторы для разрешённых типов. Внешние методы и CLR требуют полного каталога.
	private static void EmitReflection(StringBuilder data, KbcModule module, HashSet<int> typeValues, HashSet<int> elements, bool extended)
	{
		bool lookup = !extended && module.FunctionPool.Any(f => f.NativeKey is "object|get_method|m|1|object,str"
			or "object|get_property|m|1|object,str");
		bool dynamicTypes = module.FunctionPool.Any(f => f.NativeKey == "reflect|define_type|m|1|str");
		data.AppendLine("#define HAS_REFLECTION");
		data.AppendLine("#include \"schema.h\"");
		data.AppendLine("constexpr bool isReflection(Native key) { return");
		data.AppendLine(string.Join(" || ", Bindings.Where(p => ReflectionOwner(p.Key)).Select(p => "key == " + p.Value)));
		data.AppendLine("; }");
		data.AppendLine($"const Attributes moduleAttributes = {Attributes(module.Attributes)};");
		data.AppendLine("void loadSchemas() {");
		for (int i = 0; i < module.TypePool.Count; ++i)
		{
			var type = module.TypePool[i];
			if (type.Fields.Count == 0 && type.Methods.Count == 0 && type.Ctors.Count == 0 &&
				type.Attributes.Count == 0 && !typeValues.Any(j => module.TypeSigPool[j].Canonical == type.FullName))
				continue;
			if (type.Parents.Count > 0 && lookup)
				throw Unsupported("поиск методов через рефлексию с наследованием");
			var unit = type.Kind is TypeDefKind.Unit or TypeDefKind.ImmutableUnit ? 1 : 0;
			data.AppendLine($"{{ auto& t = schemas[{i}]; t.id = {i}; t.name = {Literal(type.Name)};");
			data.AppendLine($"t.unit = {unit}; t.size = {type.Fields.Count}; t.ctor = {type.Ctors.FirstOrDefault(-1)};");
			data.AppendLine($"t.attributes = {Attributes(type.Attributes)};");
			foreach (var field in type.Fields.Where(f => (f.Flags & (MemberFlags.Padding | MemberFlags.Static)) == 0))
			{
				string name = field.Type is TypeSig.NamedSig named ? named.FullName.Split('.')[^1] : field.Type.Canonical;
				data.AppendLine($"t.fields.push_back({{ {Literal(field.Name)}, {field.Slot}, {Literal(name)}, {Attributes(field.Attributes)} }});");
			}
			foreach (int index in type.Methods)
			{
				var method = module.FunctionPool[index];
				if (!extended && method.IsNative)
					throw Unsupported("рефлексию над нативным методом");
				int instance = method.Flags.HasFlag(MemberFlags.Static) ? 0 : 1;
				data.AppendLine($"t.methods.push_back({{ {Literal(method.Name)}, {index}, {instance}, {Attributes(method.Attributes)} }});");
			}
			data.AppendLine("}");
		}
		data.AppendLine("}");
		data.AppendLine("TypeRef resolveType(int index, const TypeArgs& context) { switch(index) {");
		foreach (int index in typeValues.Union(elements))
		{
			var sig = module.TypeSigPool[index];
			int id = module.TypePool.FindIndex(t => t.FullName == sig.Canonical);
			if (id < 0 && lookup && !dynamicTypes && typeValues.Contains(index))
				throw Unsupported($"рефлексию над {sig.Canonical}");
			data.AppendLine($"case {index}: return {Descriptor(module, sig)};");
		}
		data.AppendLine("default: throw runtime_error(\"Неизвестный тип\"); } }");
	}

	private static void EmitTypeArguments(StringBuilder data, KbcModule module, HashSet<int> lists)
	{
		data.AppendLine("#define HAS_TYPES");
		EmitOwners(data, module);
		data.AppendLine("TypeArgs typeArguments(int index, const TypeArgs& context) { switch(index) {");
		foreach (int index in lists)
		{
			var arguments = module.TypeSigListPool[index].Select(i => Descriptor(module, module.TypeSigPool[i]));
			data.AppendLine($"case {index}: return {{ {string.Join(", ", arguments)} }};");
		}
		data.AppendLine("default: throw runtime_error(\"Неизвестный список типов\"); } }");
	}

	private static string Descriptor(KbcModule module, TypeSig sig)
	{
		if (sig is TypeSig.ParamSig param)
			return $"context.at({param.Index})";
		if (sig is not TypeSig.NamedSig named)
			return $"TypeRef{{ -1, {Literal(sig.Canonical)} }}";
		int id = module.TypePool.FindIndex(t => t.FullName == named.FullName);
		string args = string.Join(", ", named.Args.Select(arg => Descriptor(module, arg)));
		return $"TypeRef{{ {id}, {Literal(named.FullName)}, {{ {args} }} }}";
	}

	private static string Attributes(IEnumerable<AttributeUse> attrs) =>
		"{" + string.Join(", ", attrs.Select(attr =>
			"{ " + Literal(attr.Name) + ", {" + string.Join(", ", attr.Args.Select(Constant)) + "} }")) + "}";

	private static string Constant(KConst value) => value.Kind switch
	{
		KConstKind.Str => $"text(string({Literal(value.AsStr)}, {Encoding.UTF8.GetByteCount(value.AsStr)}))",
		KConstKind.Char => $"Value{{ Kind::Char, {(int)value.AsChar}, string({Literal(value.AsChar.ToString())}, {Encoding.UTF8.GetByteCount(value.AsChar.ToString())}) }}",
		KConstKind.Bool => $"boolean({(value.AsBool ? 1 : 0)})",
		KConstKind.I64 => $"Value{{ Kind::Long, I64(0x{value.Bits:X}ULL) }}",
		KConstKind.F64 => $"Value{{ Kind::Real, I64(0x{value.Bits:X}ULL) }}",
		KConstKind.Nil => "Value{ Kind::Nil }",
		KConstKind.Void => "Value{ Kind::Void }",
		_ => "Value{}",
	};
}
