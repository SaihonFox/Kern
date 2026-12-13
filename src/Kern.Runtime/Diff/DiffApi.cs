using System.Text.Json.Nodes;
using DiffPlex;
using DiffPlex.Renderer;
using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Runtime.Json;
using Kern.Vm.Values;

namespace Kern.Runtime.Diff;

[KernType("line_diff")]
public sealed record LineDiff(string Before, string After);

[KernType("field_change")]
public sealed record FieldChange(string Name, string Kind, string Before, string After);

[KernType("field_change")]
public static class FieldMembers
{
	[KernProperty] public static string Name(KNativeBox self) => ((FieldChange)self.Value).Name;
	[KernProperty] public static string Kind(KNativeBox self) => ((FieldChange)self.Value).Kind;
	[KernProperty] public static string Before(KNativeBox self) => ((FieldChange)self.Value).Before;
	[KernProperty] public static string After(KNativeBox self) => ((FieldChange)self.Value).After;
}

[KernType("line_diff")]
public static class LineMembers
{
	[KernMember]
	public static string Unified(KNativeBox self) => Unified(self, "before", "after");

	[KernMember]
	public static string Unified(KNativeBox self, string oldName, string newName)
	{
		var pair = (LineDiff)self.Value;
		return pair.Before == pair.After ? "" :
			UnidiffRenderer.Instance.Generate(pair.Before, pair.After, oldName, newName, false, false);
	}

	[KernProperty]
	public static bool Changed(KNativeBox self)
	{
		var pair = (LineDiff)self.Value;
		return pair.Before != pair.After;
	}
}

[KernModule("kern.diff")]
public static class DiffApi
{
	[KernMember]
	public static LineDiff Lines(string before, string after) => new(before, after);

	/// <summary>Сравнивает поля сериализуемых значений. Значения представлены JSON, отсутствующее поле — пустой строкой.</summary>
	[KernMember]
	public static KList<FieldChange> Objects(KValue before, KValue after)
	{
		var changes = new List<KValue>();
		void Compare(string path, JsonNode? a, JsonNode? b, bool hasA, bool hasB)
		{
			if (hasA && hasB && JsonNode.DeepEquals(a, b)) return;
			if (a is JsonObject left && b is JsonObject right)
			{
				foreach (string name in left.Select(p => p.Key).Union(right.Select(p => p.Key), StringComparer.Ordinal))
					Compare(path == "" ? name : path + "." + name, left[name], right[name],
						left.ContainsKey(name), right.ContainsKey(name));
				return;
			}
			if (a is JsonArray xs && b is JsonArray ys)
			{
				for (int i = 0; i < System.Math.Max(xs.Count, ys.Count); i++)
					Compare($"{path}[{i}]", i < xs.Count ? xs[i] : null, i < ys.Count ? ys[i] : null,
						i < xs.Count, i < ys.Count);
				return;
			}
			changes.Add(KValue.Obj(new KNativeBox(new FieldChange(path == "" ? "$" : path,
				!hasA ? "added" : !hasB ? "removed" : "changed",
				hasA ? a?.ToJsonString() ?? "null" : "", hasB ? b?.ToJsonString() ?? "null" : ""))));
		}
		Compare("", JsonApi.ToNode(before), JsonApi.ToNode(after), true, true);
		return new(KValue.Obj(new Kern.Vm.Values.KList(null, changes)));
	}
}
