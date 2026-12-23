using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Cli.Debug;

/// <summary>
/// Присваивания в отладочной консоли (docs/DEBUGGER.md): цели — локальные переменные и
/// параметры текущего кадра по имени или номеру слота. Синтетические (<c>#…</c>) и
/// безымянные временные слоты недоступны. Числовое значение приводится к числовому виду,
/// который уже хранит слот (например, литерал <c>i64</c> в переменную <c>i32</c>).
/// </summary>
internal static class DebugAssignment
{
	/// <summary>Разобрать <c>цель = выражение</c>. Цель — простое имя или номер слота.</summary>
	public static bool TrySplit(string text, out string target, out string expression)
	{
		target = string.Empty;
		expression = string.Empty;
		int equals = text.IndexOf('=');
		if (equals <= 0 || (equals + 1 < text.Length && text[equals + 1] == '='))
			return false;
		if (text[equals - 1] is '=' or '!' or '<' or '>' or '+' or '-' or '*' or '/' or '%' or '&' or '|' or '^')
			return false;
		string left = text[..equals].Trim();
		if (!IsTargetText(left))
			return false;
		string right = text[(equals + 1)..].Trim();
		if (right.Length == 0)
			return false;
		target = left;
		expression = right;
		return true;
	}

	/// <summary>Разобрать <c>[set ]цель = выражение</c> (консоль и DAP <c>evaluate</c>).</summary>
	public static bool TrySplitStatement(string text, out string target, out string expression)
	{
		text = text.Trim();
		if (text.StartsWith("set ", StringComparison.OrdinalIgnoreCase))
			text = text[4..].TrimStart();
		return TrySplit(text, out target, out expression);
	}

	public static bool TryAssign(
		string target,
		string expression,
		DebugPauseInfo pause,
		out KValue value,
		out string? error)
	{
		value = KValue.Nil;
		if (!TryResolve(target, pause.LocalNames, pause.ParamCount, pause.Locals.Count, out int slot, out error))
			return false;
		if (!DebugExpression.TryEvaluate(expression, pause, out KValue raw, out error))
			return false;
		return TryWrite(pause.Locals, slot, raw, pause.TrySetLocal, out value, out error);
	}

	/// <summary>Присвоить по уже найденному слоту кадра (DAP <c>setVariable</c>).</summary>
	public static bool TryAssignFrameSlot(
		DebugPauseInfo pause,
		DebugFrameInfo frame,
		int slot,
		string expression,
		out KValue value,
		out string? error)
	{
		value = KValue.Nil;
		var framePause = new DebugPauseInfo
		{
			Function = frame.Function,
			SourceFile = frame.SourceFile,
			Line = frame.Line,
			Offset = frame.Offset,
			FrameCount = pause.FrameCount,
			Stack = pause.Stack,
			Locals = frame.Locals,
			LocalNames = frame.LocalNames,
			Interpreter = pause.Interpreter,
			ParamCount = frame.ParamCount,
		};
		if (!DebugExpression.TryEvaluate(expression, framePause, out KValue raw, out error))
			return false;
		return TryWrite(frame.Locals, slot, raw, frame.TrySetLocal, out value, out error);
	}

	private static bool TryResolve(
		string target,
		IReadOnlyList<string> names,
		int paramCount,
		int localCount,
		out int slot,
		out string? error)
	{
		slot = -1;
		error = null;
		if (localCount == 0)
		{
			error = "в текущем кадре нет локальных слотов";
			return false;
		}
		if (int.TryParse(target, out int number))
		{
			if (number < 0 || number >= localCount)
			{
				error = $"укажите слот 0..{localCount - 1}";
				return false;
			}
			if (!IsWritableName(names, number, paramCount))
			{
				error = $"слот {number} — временный, запись недоступна";
				return false;
			}
			slot = number;
			return true;
		}
		for (var index = 0; index < names.Count && index < localCount; index++)
		{
			if (!string.Equals(names[index], target, StringComparison.Ordinal))
				continue;
			if (!IsWritableName(names, index, paramCount))
			{
				error = $"'{target}' — синтетический слот, запись недоступна";
				return false;
			}
			slot = index;
			return true;
		}
		for (var index = 0; index < paramCount && index < localCount; index++)
		{
			if (!string.Equals(target, $"param{index}", StringComparison.Ordinal) ||
				index < names.Count && names[index].Length > 0)
				continue;
			slot = index;
			return true;
		}
		error = $"нет локальной переменной '{target}'";
		return false;
	}

	private static bool IsWritableName(IReadOnlyList<string> names, int slot, int paramCount)
	{
		if (slot >= names.Count || names[slot].Length == 0)
			return slot < paramCount;
		return !names[slot].StartsWith('#');
	}

	private static bool IsTargetText(string text)
	{
		if (text.Length == 0)
			return false;
		if (int.TryParse(text, out _))
			return true;
		if (!(char.IsLetter(text[0]) || text[0] is '_' or '$' or '#'))
			return false;
		for (var index = 1; index < text.Length; index++)
			if (!(char.IsLetterOrDigit(text[index]) || text[index] is '_' or '$'))
				return false;
		return true;
	}

	private static bool TryWrite(
		IReadOnlyList<KValue> locals,
		int slot,
		KValue raw,
		Func<int, KValue, bool> set,
		out KValue value,
		out string? error)
	{
		value = KValue.Nil;
		error = null;
		if ((uint)slot >= (uint)locals.Count)
		{
			error = $"слот {slot} вне диапазона";
			return false;
		}
		KValue current = locals[slot];
		KCell? cell = current.Kind == ValueKind.Ref ? current.Ref as KCell : null;
		KValue target = cell?.Value ?? current;
		if (raw.Kind == ValueKind.Ref && raw.Ref is KCell rawCell)
			raw = rawCell.Value;
		if (!TryAdapt(raw, target, out KValue adapted, out error))
			return false;
		if (cell is not null)
		{
			cell.Value = adapted;
			value = adapted;
			return true;
		}
		if (!set(slot, adapted))
		{
			error = "слот недоступен для записи";
			return false;
		}
		value = adapted;
		return true;
	}

	private static bool TryAdapt(KValue raw, KValue current, out KValue adapted, out string? error)
	{
		adapted = raw;
		error = null;
		if (current.Kind == ValueKind.None)
		{
			error = "переменная ещё не инициализирована";
			return false;
		}
		if (current.Kind == ValueKind.Nil)
			return true;
		if (IsNumeric(raw) && IsNumeric(current))
		{
			try
			{
				adapted = raw.Kind == current.Kind ? raw : KValueMath.Convert(raw, current.Kind);
				return true;
			}
			catch (KernPanic exception)
			{
				error = exception.Message;
				return false;
			}
		}
		if (current.Kind == raw.Kind)
			return true;
		error = $"нельзя записать значение типа {raw.TypeName} в переменную типа {current.TypeName}";
		return false;
	}

	private static bool IsNumeric(KValue value) => value.Kind is
		ValueKind.I8 or ValueKind.I16 or ValueKind.I32 or ValueKind.I64 or
		ValueKind.U8 or ValueKind.U16 or ValueKind.U32 or ValueKind.U64 or
		ValueKind.F16 or ValueKind.F32 or ValueKind.F64;
}
