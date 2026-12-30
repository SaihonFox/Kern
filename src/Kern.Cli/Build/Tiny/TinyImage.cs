using System.Globalization;
using System.Text;
using Kern.Bytecode;
using static Kern.Cli.Build.Tiny.TinyCompiler;

namespace Kern.Cli.Build.Tiny;

/// <summary>Только числовые данные и экранированный UTF-8. Имена из программы не попадают в код C++.</summary>
internal static class TinyImage
{
	private static readonly Dictionary<string, string> Bindings = new(StringComparer.Ordinal)
	{
		["amutex|amutex|c|1|"] = "amutex_amutex",
		["amutex|lock|m|1|amutex"] = "amutex_lock",
		["atomic|atomic|c|1|i64"] = "atomic_atomic",
		["atomic|increment|m|1|atomic"] = "atomic_increment",
		["atomic|value|g|1|atomic"] = "atomic_value",
		["conc_dict|conc_dict|c|1|"] = "conc_dict_conc_dict",
		["conc_dict|get|m|1|conc_dict<object,object>,object"] = "conc_dict_get",
		["conc_dict|update|m|1|conc_dict<object,object>,object,object,object"] = "conc_dict_update",
		["conc_list|add|m|1|conc_list<object>,object"] = "conc_list_add",
		["conc_list|conc_list|c|1|"] = "conc_list_conc_list",
		["conc_list|len|g|1|conc_list<object>"] = "conc_list_len",
		["conc_list|snapshot|m|1|conc_list<object>"] = "conc_list_snapshot",
		["conc_queue|conc_queue|c|1|"] = "conc_queue_conc_queue",
		["conc_queue|pop|m|1|conc_queue<object>"] = "conc_queue_pop",
		["conc_queue|push|m|1|conc_queue<object>,object"] = "conc_queue_push",
		["datetime|add_months|m|1|datetime,i64"] = "datetime_add_months",
		["datetime|add|m|1|datetime,duration"] = "datetime_add",
		["datetime|day|g|1|datetime"] = "datetime_day",
		["datetime|format|m|1|datetime,str"] = "datetime_format",
		["datetime|hour|g|1|datetime"] = "datetime_hour",
		["datetime|minute|g|1|datetime"] = "datetime_minute",
		["datetime|month|g|1|datetime"] = "datetime_month",
		["datetime|of|m|1|i64,i64,i64"] = "datetime_of",
		["datetime|of|m|1|i64,i64,i64,i64"] = "datetime_of",
		["datetime|of|m|1|i64,i64,i64,i64,i64"] = "datetime_of",
		["datetime|of|m|1|i64,i64,i64,i64,i64,i64"] = "datetime_of",
		["datetime|second|g|1|datetime"] = "datetime_second",
		["datetime|subtract|m|1|datetime,datetime"] = "datetime_subtract",
		["datetime|weekday|g|1|datetime"] = "datetime_weekday",
		["datetime|year|g|1|datetime"] = "datetime_year",
		["duration|add|m|1|duration,duration"] = "duration_add",
		["duration|equal|m|1|duration,duration"] = "duration_equal",
		["duration|from_hours|m|1|i64"] = "duration_from_hours",
		["duration|from_minutes|m|1|i64"] = "duration_from_minutes",
		["duration|from_ms|m|1|i64"] = "duration_from_ms",
		["duration|from_seconds|m|1|i64"] = "duration_from_seconds",
		["duration|greater_or_equal|m|1|duration,duration"] = "duration_greater_or_equal",
		["duration|greater|m|1|duration,duration"] = "duration_greater",
		["duration|less_or_equal|m|1|duration,duration"] = "duration_less_or_equal",
		["duration|less|m|1|duration,duration"] = "duration_less",
		["duration|multiply|m|1|duration,i64"] = "duration_multiply",
		["duration|not_equal|m|1|duration,duration"] = "duration_not_equal",
		["duration|parse|m|1|str"] = "duration_parse",
		["duration|subtract|m|1|duration,duration"] = "duration_subtract",
		["duration|total_days|g|1|duration"] = "duration_total_days",
		["duration|total_hours|g|1|duration"] = "duration_total_hours",
		["duration|total_minutes|g|1|duration"] = "duration_total_minutes",
		["duration|total_ms|g|1|duration"] = "duration_total_ms",
		["duration|total_seconds|g|1|duration"] = "duration_total_seconds",
		["kern.core|println|m|1|"] = "kern_core_println",
		["kern.core|eprintln|m|1|object"] = "kern_core_eprintln",
		["kern.core|to_str|m|1|object"] = "kern_core_format",
		["kern.core|delay|m|1|i32"] = "kern_core_delay",
		["kern.core|format|m|1|object"] = "kern_core_format",
		["kern.core|panic|m|1|str"] = "kern_core_panic",
		["kern.core|println|m|1|object"] = "kern_core_println",
		["kern.core|print|m|1|object"] = "kern_core_print",
		["kern.time|measure|m|1|object"] = "kern_time_measure",
		["kern.time|sleep|m|1|i32"] = "kern_time_sleep",
		["list|add|m|1|list<object>,object"] = "list_add",
		["list|len|g|1|list<object>"] = "list_len",
		["lock_guard|dispose|m|1|lock_guard"] = "lock_guard_dispose",
		["mutex|guard|m|1|mutex"] = "mutex_guard",
		["mutex|mutex|c|1|"] = "mutex_mutex",
		["parallel|each|m|1|list<object>,fun(T)->void"] = "parallel_each",
		["parallel|for_range|m|1|i32,i32,fun(i32)->void"] = "parallel_for_range",
		["parallel|map|m|1|list<object>,fun(T)->R"] = "parallel_map",
		["parallel|reduce|m|1|list<object>,object,fun(T,T)->T"] = "parallel_reduce",
		["rw_lock|read|m|1|rw_lock"] = "rw_lock_read",
		["rw_lock|rw_lock|c|1|"] = "rw_lock_rw_lock",
		["rw_lock|write|m|1|rw_lock"] = "rw_lock_write",
		["shared|get|m|1|shared<object>"] = "shared_get",
		["shared|set|m|1|shared<object>,object"] = "shared_set",
		["shared|shared|c|1|object"] = "shared_shared",
		["stopwatch|elapsed|g|1|stopwatch"] = "stopwatch_elapsed",
		["stopwatch|stopwatch|c|1|"] = "stopwatch_stopwatch",
		["tasks|all|m|1|list<task<object>>"] = "tasks_all",
		["thread|run|m|1|fun()->T"] = "thread_run",
		["thread|spawn|m|1|fun()->T"] = "thread_spawn",
		["worker|wait|m|1|worker<object>"] = "worker_wait",
	};

	private static readonly HashSet<OpCode> Supported =
	[
		OpCode.Nop, OpCode.Pop, OpCode.Dup, OpCode.Swap, OpCode.PushConst, OpCode.PushI32, OpCode.PushI64,
		OpCode.PushTrue, OpCode.PushFalse, OpCode.PushVoid, OpCode.PushNil, OpCode.PushNone,
		OpCode.LoadLocal, OpCode.StoreLocal, OpCode.Add, OpCode.Sub, OpCode.Mul, OpCode.Div, OpCode.Mod,
		OpCode.Neg, OpCode.Not, OpCode.Lt, OpCode.Le, OpCode.Gt, OpCode.Ge, OpCode.Eq, OpCode.Ne,
		OpCode.ConvI32, OpCode.ConvI64, OpCode.Jmp, OpCode.JmpIf, OpCode.JmpIfNot, OpCode.Call,
		OpCode.CallVirtual, OpCode.CallValue, OpCode.TailCall, OpCode.Ret, OpCode.NewObject, OpCode.LoadField,
		OpCode.StoreField, OpCode.CopyUnit, OpCode.Repeat, OpCode.NewList, OpCode.ListGet, OpCode.ListSet,
		OpCode.ListLen, OpCode.NewCell, OpCode.LoadCell,
		OpCode.StoreCell, OpCode.MakeFunc, OpCode.MakeClosure, OpCode.LoadCapture, OpCode.NewRange,
		OpCode.RangeLength, OpCode.RangeAt, OpCode.Await, OpCode.IsType,
	];

	internal static string Generate(KbcModule module)
	{
		if (module.StaticInit >= 0 || module.EntryPoint < 0 || module.References.Count != 0)
			throw Unsupported("статическую инициализацию или несвязанные модули");
		if (module.FunctionPool[module.EntryPoint].ParamTypes is not ([] or [{ Canonical: "list<str>" }]))
			throw Unsupported("эту сигнатуру main");

		var data = new StringBuilder();
		data.AppendLine("enum Op {");
		foreach (var op in Supported.Order())
			data.AppendLine($"op_{op} = {(int)op},");
		data.AppendLine("};");
		data.AppendLine($"enum Native {{ managed, {string.Join(", ", Bindings.Values.Distinct())} }};");
		data.AppendLine("struct Function { Native key; int argc, locals; bool async; const int* code; };");
		data.AppendLine($"constexpr int entry = {module.EntryPoint};");
		data.AppendLine("constexpr int fieldCounts[] = {");
		foreach (var type in module.TypePool)
			data.Append(type.Fields.Count).Append(',');
		data.AppendLine("0 };");
		HashSet<string> time = [];
		bool threads = false;
		var functions = new StringBuilder("constexpr Function functions[] = {\n");
		for (int i = 0; i < module.FunctionPool.Count; i++)
		{
			var fn = module.FunctionPool[i];
			var key = "managed";
			var code = "nullptr";
			if (fn.IsNative)
			{
				if (!Bindings.TryGetValue(fn.NativeKey ?? "", out key))
					throw Unsupported($"вызов {fn.NativeKey ?? fn.Name}");
				switch (fn.NativeKey!.Split('|')[0])
				{
					case "kern.time" or "duration" or "datetime" or "stopwatch": time.Add(key); break;
					case "kern.core": threads |= fn.Name == "delay"; break;
					case "list": break;
					default: threads = true; break;
				}
			}
			else
			{
				if (fn.Code.Length == 0)
					throw Unsupported("функцию без тела");
				code = $"code{i}";
				data.AppendLine($"constexpr int {code}[] = {{");
				EmitCode(data, fn.Code, module);
				data.AppendLine("};");
			}
			int async = fn.Flags.HasFlag(MemberFlags.Async) ? 1 : 0;
			threads |= async != 0;
			functions.AppendLine($"{{ {key}, {fn.ParamCount}, {fn.LocalCount}, {async}, {code} }},");
		}
		if (threads)
			data.AppendLine("#define HAS_THREADS");
		if (time.Count > 0)
		{
			data.AppendLine("#define HAS_TIME");
			data.AppendLine("constexpr bool isTime(Native key) { return");
			data.AppendLine(string.Join(" || ", time.Select(key => "key == " + key)));
			data.AppendLine("; }");
		}
		data.Append(functions).AppendLine("};");
		data.AppendLine("const Value constants[] = {");
		foreach (KConst value in module.ConstPool)
		{
			if (value.Kind is not (KConstKind.Str or KConstKind.Char))
				throw Unsupported($"константу {value.Kind}");
			bool character = value.Kind == KConstKind.Char;
			byte[] bytes = Encoding.UTF8.GetBytes(character ? value.AsChar.ToString() : (string)value.Ref!);
			data.Append("text(std::string(\"");
			for (int i = 0; i < bytes.Length; i++)
			{
				if (i > 0 && i % 1024 == 0)
					data.AppendLine("\"").Append('"');
				data.Append("\\x").Append(bytes[i].ToString("X2", CultureInfo.InvariantCulture));
			}
			data.AppendLine($"\", {bytes.Length}), Kind::{(character ? "Char" : "Text")}),");
		}
		return data.AppendLine("Value{} };").ToString();
	}

	private static void EmitCode(StringBuilder data, int[] code, KbcModule module)
	{
		for (int pc = 0; pc < code.Length;)
		{
			var op = (OpCode)code[pc++];
			if (!Supported.Contains(op))
				throw Unsupported($"инструкцию {op}");
			data.Append((int)op).Append(',');
			// Сохраняем идентичность типов без имён и метаданных рефлексии.
			for (int j = 0; j < OpCodeInfo.OperandCount(op); j++)
			{
				int arg = code[pc++];
				if (op == OpCode.NewObject)
				{
					var type = module.TypePool[arg];
					if (type.Parents.Count != 0)
						throw Unsupported("наследование");
					// Отрицательный дескриптор отличает unit от ссылочного объекта.
					if (type.Kind is TypeDefKind.Unit or TypeDefKind.ImmutableUnit)
						arg = ~arg;
				}
				if (op == OpCode.IsType)
				{
					arg = module.TypeSigPool[arg] switch
					{
						TypeSig.NamedSig n when n.FullName == module.Name + ".Err" => 1,
						TypeSig.NamedSig n when n.FullName == module.Name + ".Ok" => 0,
						_ => throw Unsupported("проверку типа кроме Ok/Err"),
					};
				}
				data.Append(arg.ToString(CultureInfo.InvariantCulture)).Append(',');
			}
			data.AppendLine();
		}
	}
}
