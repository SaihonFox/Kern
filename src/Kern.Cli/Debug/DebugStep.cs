using Kern.Bytecode;
using Kern.Vm.Execution;

namespace Kern.Cli.Debug;

internal enum DebugStepMode { Into, Over, Out }

/// <summary>Шаг по точкам исходника после текущей остановки.</summary>
internal sealed record DebugStep(DebugPauseInfo Start, DebugStepMode Mode, bool Instruction = false)
{
	public bool ShouldStop(FunctionDef function, int offset, int? line, int depth)
	{
		if (Mode == DebugStepMode.Over && depth > Start.FrameCount ||
			Mode == DebugStepMode.Out && depth >= Start.FrameCount)
			return false;
		if (Instruction)
			return true;
		if (line is null || !IsSourcePoint(function, offset, line.Value))
			return false;
		return depth != Start.FrameCount || function.Name != Start.Function ||
			function.SourceFile != Start.SourceFile || line != Start.Line || offset <= Start.Offset;
	}

	public static bool IsSourcePoint(FunctionDef function, int offset, int line)
	{
		int first = 0, last = function.LineTable.Count - 1;
		while (first <= last)
		{
			int middle = first + (last - first) / 2;
			var point = function.LineTable[middle];
			if (point.Offset == offset)
				return point.Line == line;
			if (point.Offset < offset)
				first = middle + 1;
			else
				last = middle - 1;
		}
		return false;
	}
}
