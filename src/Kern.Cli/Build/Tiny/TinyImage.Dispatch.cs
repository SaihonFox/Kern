using System.Text;
using Kern.Bytecode;

namespace Kern.Cli.Build.Tiny;

internal static partial class TinyImage
{
	/// <summary>Порядок обхода родителей совпадает с Interpreter.FindVirtualMethod.</summary>
	private static IEnumerable<int> Layout(KbcModule module, int id)
	{
		var seen = new HashSet<int>();
		var pending = new Stack<int>();
		pending.Push(id);
		while (pending.TryPop(out int type))
		{
			if (!seen.Add(type))
				continue;
			yield return type;
			foreach (var parent in module.TypePool[type].Parents.OfType<TypeSig.NamedSig>().Reverse())
			{
				int index = module.TypePool.FindIndex(t => t.FullName == parent.FullName);
				if (index >= 0)
					pending.Push(index);
			}
		}
	}

	// Аргументы метода идут перед аргументами его владельца (Interpreter.FrameTypeArguments).
	// Для унаследованного метода подставляем типы по пути к объявившему его предку.
	private static void EmitOwners(StringBuilder data, KbcModule module)
	{
		data.AppendLine("TypeArgs ownerTypes(int type, int owner, const TypeArgs& context, int depth = 0) {");
		data.AppendLine("if (type == owner) return context;");
		data.AppendLine("if (depth >= 32) return {};");
		data.AppendLine("switch (type) {");
		for (int i = 0; i < module.TypePool.Count; i++)
		{
			var parents = module.TypePool[i].Parents.OfType<TypeSig.NamedSig>()
				.Select(p => (Id: module.TypePool.FindIndex(t => t.FullName == p.FullName), Signature: p))
				.Where(p => p.Id >= 0).ToArray();
			if (parents.Length == 0)
				continue;
			data.AppendLine($"case {i}:");
			foreach (var parent in parents)
			{
				string args = string.Join(", ", parent.Signature.Args.Select(arg => Descriptor(module, arg)));
				data.AppendLine($"if (auto a = ownerTypes({parent.Id}, owner, {{ {args} }}, depth + 1); !a.empty()) return a;");
			}
			data.AppendLine("break;");
		}
		data.AppendLine("} return {}; }");
	}

	private static void EmitDispatch(StringBuilder data, KbcModule module, HashSet<int> virtualCalls)
	{
		data.AppendLine("int dispatch(int type, int target) { switch(type) {");
		for (int i = 0; i < module.TypePool.Count; ++i)
		{
			if (module.TypePool[i].Parents.Count == 0)
				continue;
			var methods = Layout(module, i).SelectMany(t => module.TypePool[t].Methods)
				.Where(m => !module.FunctionPool[m].Flags.HasFlag(MemberFlags.Static)).ToArray();
			if (methods.Length == 0)
				continue;
			data.AppendLine($"case {i}:");
			foreach (int target in virtualCalls)
			{
				var declared = module.FunctionPool[target];
				int actual = Array.FindIndex(methods, m => module.FunctionPool[m].Name == declared.Name &&
					module.FunctionPool[m].ParamCount == declared.ParamCount);
				if (actual >= 0 && methods[actual] != target)
					data.AppendLine($"if (target == {target}) return {methods[actual]};");
			}
			data.AppendLine("break;");
		}
		data.AppendLine("} return target; }");
	}
}
