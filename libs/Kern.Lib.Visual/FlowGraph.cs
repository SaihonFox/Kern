using System.Globalization;
using System.Text;
using System.Text.Json;
using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Visual;

[KernModule("kern.visual.graph")]
public static class GraphModule
{
	[KernMember]
	public static string Version() => "0.1.0";
}

/// <summary>Каждый узел задаёт функцию от одного i32. Порт тела цикла получает текущее значение.</summary>
[KernType("flow_graph")]
public sealed class FlowGraph
{
	private sealed record Signature(string Output, params string[] Inputs);

	private static readonly Dictionary<string, Signature> Operations = new()
	{
		["number"] = new("i32"),
		["truth"] = new("bool"),
		["arg"] = new("i32"),
		["add"] = new("i32", "i32", "i32"),
		["sub"] = new("i32", "i32", "i32"),
		["mul"] = new("i32", "i32", "i32"),
		["lt"] = new("bool", "i32", "i32"),
		["eq"] = new("bool", "i32", "i32"),
		["branch"] = new("i32", "bool", "i32", "i32"),
		["call"] = new("i32", "i32", "i32"),
		["repeat"] = new("i32", "i32", "i32", "i32")
	};

	private sealed record Node(string Op, int Value, int[] Inputs);
	private List<Node> _nodes = [];

	[KernCtor]
	[KernName("flow_graph")]
	public static FlowGraph Create() => new();

	private static FlowGraph Get(KNativeBox self) => (FlowGraph)self.Value;

	private Node At(int id) => (uint)id < (uint)_nodes.Count
		? _nodes[id] : throw new KernPanic($"Граф: неизвестный узел {id}");

	private int Add(string operation, int value)
	{
		if (!Operations.TryGetValue(operation, out var signature))
			throw new KernPanic($"Граф: неизвестная операция «{operation}»");
		_nodes.Add(new Node(operation, value, [.. Enumerable.Repeat(-1, signature.Inputs.Length)]));
		return _nodes.Count - 1;
	}

	[KernMember]
	public static int Number(KNativeBox self, int value) => Get(self).Add("number", value);

	[KernMember]
	public static int Truth(KNativeBox self, bool value) => Get(self).Add("truth", value ? 1 : 0);

	[KernMember]
	public static int NodeOf(KNativeBox self, string operation) => Get(self).Add(operation, 0);

	[KernMember]
	public static string OutputType(KNativeBox self, int id) => Operations[Get(self).At(id).Op].Output;

	[KernMember]
	public static string InputType(KNativeBox self, int id, int port)
	{
		var signature = Operations[Get(self).At(id).Op];
		if ((uint)port >= (uint)signature.Inputs.Length)
			throw new KernPanic($"Граф: у узла {id} нет входа {port}");
		return signature.Inputs[port];
	}

	[KernMember]
	public static void Connect(KNativeBox self, int source, int target, int port)
	{
		string expected = InputType(self, target, port);
		string actual = OutputType(self, source);
		if (expected != actual)
			throw new KernPanic($"Граф: вход {target}.{port} ожидает {expected}, получен {actual}");
		Get(self).At(target).Inputs[port] = source;
	}

	[KernMember]
	public static string Validate(KNativeBox self) => Check(Get(self)._nodes, out _);

	// Проверяем также неиспользуемые узлы. Сортировка без рекурсии безопасна для длинных цепочек.
	private static string Check(List<Node> nodes, out List<int> order)
	{
		order = [];
		var outgoing = new List<int>?[nodes.Count];
		var pending = new int[nodes.Count];
		for (int i = 0; i < nodes.Count; i++)
		{
			Node node = nodes[i];
			if (node?.Op is null || !Operations.TryGetValue(node.Op, out var signature)
				|| node.Inputs?.Length != signature.Inputs.Length)
				return $"Некорректное описание узла {i}";
			pending[i] = node.Inputs.Length;
			if (pending[i] == 0)
				order.Add(i);
		}
		for (int i = 0; i < nodes.Count; i++)
		{
			Node node = nodes[i];
			for (int port = 0; port < node.Inputs.Length; port++)
			{
				int source = node.Inputs[port];
				if ((uint)source >= (uint)nodes.Count)
					return $"Нет источника для входа {i}.{port}";
				if (Operations[nodes[source].Op].Output != Operations[node.Op].Inputs[port])
					return $"Несовместимый тип входа {i}.{port}";
				(outgoing[source] ??= []).Add(i);
			}
		}
		for (int i = 0; i < order.Count; i++)
			if (outgoing[order[i]] is { } targets)
				foreach (int target in targets)
					if (--pending[target] == 0)
						order.Add(target);
		return order.Count == nodes.Count ? "" : "Граф содержит цикл связей";
	}

	[KernMember]
	public static string ToJson(KNativeBox self) => JsonSerializer.Serialize(Get(self)._nodes);

	[KernMember]
	public static string LoadJson(KNativeBox self, string json)
	{
		try
		{
			var candidate = JsonSerializer.Deserialize<List<Node>>(json);
			if (candidate is null)
				return "Ожидается массив узлов";
			string error = Check(candidate, out _);
			if (error == "")
				Get(self)._nodes = candidate;
			return error;
		}
		catch (JsonException)
		{
			return "Некорректный JSON графа";
		}
	}

	[KernMember]
	public static string Generate(KNativeBox self, int output)
	{
		string type = OutputType(self, output);
		List<Node> nodes = Get(self)._nodes;
		string error = Check(nodes, out var order);
		if (error != "")
			throw new KernPanic("Граф: " + error);

		var code = new StringBuilder();
		foreach (int id in order)
		{
			Node node = nodes[id];
			string Call(int port, string arg = "x") => $"vg_{node.Inputs[port]}({arg})";
			code.Append($"fun vg_{id}(i32 x) -> {Operations[node.Op].Output} {{\n");
			if (node.Op == "repeat")
			{
				code.Append($"\tvar acc = {Call(0)}\n\tvar count = {Call(1)}\n");
				code.Append($"\tloop i32 i in 0..count {{\n\t\tacc = {Call(2, "acc")}\n\t}}\n\tacc\n");
			}
			else
			{
				string expression = node.Op switch
				{
					"arg" => "x",
					"number" => node.Value == int.MinValue ? "(-2147483647 - 1)" : node.Value.ToString(CultureInfo.InvariantCulture),
					"truth" => node.Value == 0 ? "false" : "true",
					"add" => $"{Call(0)} + {Call(1)}",
					"sub" => $"{Call(0)} - {Call(1)}",
					"mul" => $"{Call(0)} * {Call(1)}",
					"lt" => $"{Call(0)} < {Call(1)}",
					"eq" => $"{Call(0)} == {Call(1)}",
					"branch" => $"var condition = {Call(0)}\n\tif condition {{ {Call(1)} }} else {{ {Call(2)} }}",
					"call" => Call(1, Call(0)),
					_ => throw new KernPanic("Граф: неизвестная операция")
				};
				code.Append($"\t{expression}\n");
			}
			code.Append("}\n");
		}
		code.Append($"fun run_graph(i32 x) -> {type} {{ vg_{output}(x) }}\n");
		return code.Append("fun main {\n\tprintln(run_graph(0))\n}\n").ToString();
	}
}
