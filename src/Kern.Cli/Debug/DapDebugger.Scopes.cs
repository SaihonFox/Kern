using System.Text.Json.Nodes;
using Kern.Vm.Execution;

namespace Kern.Cli.Debug;

internal sealed partial class DapDebugger
{
	private const int ScopesPerFrame = 3;

	private JsonObject Scopes(int frameId)
	{
		var scopes = new JsonArray();
		if (Frame(frameId) is { } frame)
		{
			int reference = frameId * ScopesPerFrame;
			scopes.Add(Scope("Локальные", reference + 1, "locals"));
			if (frame.ParamCount > 0)
				scopes.Add(Scope("Аргументы", reference + 2, "arguments"));
			scopes.Add(Scope("Выполнение", reference + 3));
		}
		return new JsonObject { ["scopes"] = scopes };
	}

	private static JsonObject Scope(string name, int reference, string? hint = null) =>
		new() { ["name"] = name, ["variablesReference"] = reference, ["expensive"] = false, ["presentationHint"] = hint };

	private JsonObject Variables(int reference)
	{
		var variables = new JsonArray();
		if (reference <= 0 || Frame((reference - 1) / ScopesPerFrame) is not { } frame)
			return new JsonObject { ["variables"] = variables };

		switch ((reference - 1) % ScopesPerFrame)
		{
			case 0:
				for (int slot = frame.ParamCount; slot < frame.Locals.Count; slot++)
					if (slot < frame.LocalNames.Count && frame.LocalNames[slot] is { Length: > 0 } name &&
						!name.StartsWith('#'))
						AddLocal(slot, name);
				break;
			case 1:
				for (int slot = 0; slot < frame.ParamCount && slot < frame.Locals.Count; slot++)
					AddLocal(slot, slot < frame.LocalNames.Count && frame.LocalNames[slot].Length > 0
						? frame.LocalNames[slot] : $"param{slot}");
				break;
			case 2:
				variables.Add(Value("Функция", frame.Function));
				variables.Add(Value("Строка", frame.Line > 0 ? frame.Line.ToString() : "—"));
				variables.Add(Value("Смещение байткода", $"0x{frame.Offset:x}"));
				if (frame.Instruction is { } operation)
					variables.Add(Value("Следующая инструкция", operation.ToString()));
				break;
		}
		return new JsonObject { ["variables"] = variables };

		void AddLocal(int slot, string name)
		{
			var value = frame.Locals[slot];
			variables.Add(Value(name, Format(value), value.TypeName, evaluateName: name));
		}
	}

	private static JsonObject Value(string name, string value, string? type = null, string? evaluateName = null)
	{
		var result = new JsonObject { ["name"] = name, ["value"] = value, ["type"] = type, ["variablesReference"] = 0 };
		if (evaluateName is not null)
			result["evaluateName"] = evaluateName;
		return result;
	}

	private DebugFrameInfo? Frame(int index)
	{
		lock (_stateLock)
			return _current is { } pause && (uint)index < (uint)pause.Stack.Count ? pause.Stack[index] : null;
	}
}
