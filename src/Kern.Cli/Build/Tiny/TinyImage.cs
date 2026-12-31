using System.Globalization;
using System.Text;
using Kern.Bytecode;
using static Kern.Cli.Build.Tiny.TinyCompiler;

namespace Kern.Cli.Build.Tiny;

/// <summary>Только числовые данные и экранированный UTF-8. Имена из программы не попадают в код C++.</summary>
internal static partial class TinyImage
{
	private static readonly Dictionary<string, string> Bindings = new(StringComparer.Ordinal)
	{
		["kern.io|readln|m|1|"] = "io_line",
		["kern.io|read|m|1|"] = "io_read",
		["kern.io|flush|m|1|"] = "io_flush",
		["kern.io|eof|m|1|"] = "io_eof",
		["kern.math|abs|m|1|f64"] = "math_abs",
		["kern.math|abs|m|1|i32"] = "math_abs",
		["kern.math|abs|m|1|i64"] = "math_abs",
		["kern.math|acos|m|1|f64"] = "math_acos",
		["kern.math|asin|m|1|f64"] = "math_asin",
		["kern.math|atan2|m|1|f64,f64"] = "math_atan2",
		["kern.math|atan|m|1|f64"] = "math_atan",
		["kern.math|cbrt|m|1|f64"] = "math_cbrt",
		["kern.math|ceil|m|1|f64"] = "math_ceil",
		["kern.math|clamp|m|1|f64,f64,f64"] = "math_clamp_real",
		["kern.math|cos|m|1|f64"] = "math_cos",
		["kern.math|exp|m|1|f64"] = "math_exp",
		["kern.math|e|m|1|"] = "math_e",
		["kern.math|floor|m|1|f64"] = "math_floor",
		["kern.math|hypot|m|1|f64,f64"] = "math_hypot",
		["kern.math|is_inf|m|1|f64"] = "math_is_inf",
		["kern.math|is_nan|m|1|f64"] = "math_is_nan",
		["kern.math|log10|m|1|f64"] = "math_log10",
		["kern.math|log2|m|1|f64"] = "math_log2",
		["kern.math|log|m|1|f64"] = "math_log",
		["kern.math|max|m|1|f64,f64"] = "math_max",
		["kern.math|max|m|1|i32,i32"] = "math_max",
		["kern.math|max|m|1|i64,i64"] = "math_max",
		["kern.math|min|m|1|f64,f64"] = "math_min",
		["kern.math|min|m|1|i32,i32"] = "math_min",
		["kern.math|min|m|1|i64,i64"] = "math_min",
		["kern.math|pi|m|1|"] = "math_pi",
		["kern.math|pow|m|1|f64,f64"] = "math_pow",
		["kern.math|round|m|1|f64"] = "math_round",
		["kern.math|round|m|1|f64,i32"] = "math_round",
		["kern.math|sign|m|1|f64"] = "math_sign",
		["kern.math|sign|m|1|i32"] = "math_sign",
		["kern.math|sin|m|1|f64"] = "math_sin",
		["kern.math|sqrt|m|1|f64"] = "math_sqrt",
		["kern.math|tan|m|1|f64"] = "math_tan",
		["kern.math|to_f64|m|1|i32"] = "math_to_f64",
		["kern.math|to_i32|m|1|f64"] = "math_to_i32",
		["kern.math|truncate|m|1|f64"] = "math_truncate",
		["str|chars|m|1|str"] = "str_chars",
		["str|contains|m|1|str,str"] = "str_contains",
		["str|ends_with|m|1|str,str"] = "str_ends_with",
		["str|index_of|m|1|str,str"] = "str_index_of",
		["str|is_blank|m|1|str"] = "str_is_blank",
		["str|is_empty|g|1|str"] = "str_is_empty",
		["str|last_index_of|m|1|str,str"] = "str_last_index_of",
		["str|len|g|1|str"] = "str_len",
		["str|lines|m|1|str"] = "str_lines",
		["str|pad_left|m|1|str,i32,char"] = "str_pad_left",
		["str|pad_right|m|1|str,i32,char"] = "str_pad_right",
		["str|repeat|m|1|str,i32"] = "str_repeat",
		["str|replace|m|1|str,str,str"] = "str_replace",
		["str|split|m|1|str,str"] = "str_split",
		["str|starts_with|m|1|str,str"] = "str_starts_with",
		["str|substring|m|1|str,i32"] = "str_substring",
		["str|substring|m|1|str,i32,i32"] = "str_substring",
		["str|to_bool|m|1|str"] = "str_to_bool",
		["str|to_f64|m|1|str"] = "str_to_f64",
		["str|to_i64|m|1|str"] = "str_to_i64",
		["str|trim_end|m|1|str"] = "str_trim_end",
		["str|trim_start|m|1|str"] = "str_trim_start",
		["str|trim|m|1|str"] = "str_trim",
		["char|code|g|1|char"] = "char_code",
		["char|to_str|m|1|char"] = "char_to_str",
		["kern.text|from_code|m|1|i32"] = "text_from_code",
		["kern.math|clamp|m|1|i32,i32,i32"] = "math_clamp",
		["kern.test|assert|m|1|bool"] = "test_assert",
		["kern.test|assert|m|1|bool,str"] = "test_assert",
		["kern.test|assert_eq|m|1|object,object"] = "test_eq",
		["kern.test|assert_near|m|1|f64,f64"] = "test_near",
		["kern.test|assert_near|m|1|f64,f64,f64"] = "test_near",
		["derive_slots|compare_at|m|1|object,object,i32"] = "slots_compare",
		["derive_slots|count|m|1|object"] = "slots_count",
		["derive_slots|digest|m|1|object,i32"] = "slots_digest",
		["derive_slots|field|m|1|object,i32"] = "slots_field",
		["derive_slots|mix|m|1|u64,u64"] = "slots_mix",
		["derive_slots|name|m|1|object"] = "slots_name",
		["derive_slots|order|m|1|object,object"] = "slots_order",
		["derive_slots|repr|m|1|object,i32"] = "slots_repr",
		["derive_slots|seed|m|1|object"] = "slots_seed",
		["object|args|g|1|object"] = "object_args",
		["span|get|m|1|span<object>,i32"] = "span_get",
		["span|is_empty|g|1|span<object>"] = "span_empty",
		["span|len|g|1|span<object>"] = "span_len",
		["span|set|m|1|span<object>,i32,object"] = "span_set",
		["span|span|c|1|list<T>"] = "span_create",
		["span|span|c|1|list<T>,i32,i32"] = "span_create",
		["span|to_list|m|1|span<object>"] = "span_list",
		["seq|filter|m|1|seq<object>,fun(T)->bool"] = "seq_filter",
		["seq|iter|m|1|seq<object>"] = "seq_iter",
		["seq|len|g|1|seq<object>"] = "seq_len",
		["seq|map|m|1|seq<object>,fun(T)->U"] = "seq_map",
		["seq|next|m|1|seq<object>"] = "seq_next",
		["seq|skip|m|1|seq<object>,i32"] = "seq_skip",
		["seq|take|m|1|seq<object>,i32"] = "seq_take",
		["seq|to_list|m|1|seq<object>"] = "seq_to_list",
		["attribute_info|args|g|1|attribute_info"] = "attribute_info_args",
		["attribute_info|instantiate|m|1|attribute_info"] = "attribute_info_instantiate",
		["attribute_info|matches|m|1|attribute_info,str"] = "attribute_info_matches",
		["attribute_info|named|m|1|attribute_info,str"] = "attribute_info_named",
		["field_info|attributes|g|1|field_info"] = "field_info_attributes",
		["field_info|get|m|1|field_info,object"] = "field_info_get",
		["field_info|name|g|1|field_info"] = "field_info_name",
		["field_info|type|g|1|field_info"] = "field_info_type",
		["method_info|attributes|g|1|method_info"] = "method_info_attributes",
		["method_info|call|m|1|method_info,object,object"] = "method_info_call",
		["method_info|name|g|1|method_info"] = "method_info_name",
		["object|attribute|m|1|object,str"] = "object_attribute",
		["object|create|m|1|object,object"] = "object_create",
		["object|fields|g|1|object"] = "object_fields",
		["object|get_method|m|1|object,str"] = "object_get_method",
		["object|get_property|m|1|object,str"] = "object_get_property",
		["object|get|m|1|object,object,str"] = "object_get",
		["object|name|g|1|object"] = "object_name",
		["property_info|get|m|1|property_info,object"] = "property_info_get",
		["property_info|set|m|1|property_info,object,object"] = "property_info_set",
		["reflect|define_type|m|1|str"] = "reflect_define_type",
		["reflect|find_type|m|1|str"] = "reflect_find_type",
		["reflect|module_attributes|m|1|"] = "reflect_module_attributes",
		["reflect|types_with_attribute|m|1|str"] = "reflect_types_with_attribute",
		["type_builder|as_unit|m|1|type_builder"] = "type_builder_as_unit",
		["type_builder|build|m|1|type_builder"] = "type_builder_build",
		["type_builder|field|m|1|type_builder,str,object"] = "type_builder_field",
		["type_builder|method|m|1|type_builder,str,object,object,object"] = "type_builder_method",
		["type_builder|property|m|1|type_builder,str,object,object,object"] = "type_builder_property",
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
		["kern.core|format|m|1|object,str"] = "kern_core_format_spec",
		["str|to_i32|m|1|str"] = "str_to_i32",
		["list|contains|m|1|list<object>,object"] = "list_contains",
		["list|join|m|1|list<object>,str"] = "list_join",
		["list|map|m|1|list<object>,object"] = "list_map",
		["dict|keys|g|1|dict<object,object>"] = "dict_keys",
		["dict|keys|m|1|dict<object,object>"] = "dict_keys",
		["dict|len|g|1|dict<object,object>"] = "dict_len",
		["dict|contains_key|m|1|dict<object,object>,object"] = "dict_contains_key",
		["dict|get_or|m|1|dict<object,object>,object,object"] = "dict_get_or",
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
		OpCode.ConvI8, OpCode.ConvI16, OpCode.ConvU16, OpCode.ConvU32, OpCode.ConvU64,
		OpCode.ConvF16, OpCode.ConvF32, OpCode.ConvChar, OpCode.ConvBool,
		OpCode.ConvI32, OpCode.ConvI64, OpCode.Jmp, OpCode.JmpIf, OpCode.JmpIfNot, OpCode.Call,
		OpCode.CallVirtual, OpCode.CallValue, OpCode.TailCall, OpCode.Ret, OpCode.NewObject, OpCode.LoadField,
		OpCode.StoreField, OpCode.CopyUnit, OpCode.Repeat, OpCode.NewList, OpCode.ListGet, OpCode.ListSet,
		OpCode.ListLen, OpCode.NewCell, OpCode.LoadCell, OpCode.Yield, OpCode.RefEq, OpCode.RefNe,
		OpCode.TypeOfParam, OpCode.TypeOfValue, OpCode.ValueHash, OpCode.ValueHashFields, OpCode.ValueCompareFields,
		OpCode.CastType, OpCode.TryCastType, OpCode.GuardListElement,
		OpCode.ArraySumI32, OpCode.ArraySubtract, OpCode.ArrayProduct, OpCode.ArraySumSquares,
		OpCode.ArraySubtractSquares, OpCode.ArrayProductSquares,
		OpCode.StoreCell, OpCode.MakeFunc, OpCode.MakeClosure, OpCode.LoadCapture, OpCode.NewRange,
		OpCode.RangeLength, OpCode.RangeAt, OpCode.Await, OpCode.IsType, OpCode.MatchFail, OpCode.TypeOfSig,
		OpCode.RangeStart, OpCode.RangeEnd, OpCode.RangeStep, OpCode.RangeInclusive, OpCode.RangeContains, OpCode.RangeSlice,
		OpCode.PushF64, OpCode.ConvU8, OpCode.ConvF64, OpCode.Pow, OpCode.And, OpCode.Or,
		OpCode.BitAnd, OpCode.BitOr, OpCode.BitXor, OpCode.BitNot, OpCode.Shl, OpCode.Shr,
		OpCode.LoadStatic, OpCode.StoreStatic, OpCode.RefLocal, OpCode.RefField, OpCode.RefStatic, OpCode.LoadRef, OpCode.StoreRef,
		OpCode.NewTuple, OpCode.TupleGet, OpCode.NewArray, OpCode.ListToArray, OpCode.ListAppend, OpCode.ListAppendRange,
		OpCode.NewDict, OpCode.DictSet, OpCode.DictGet, OpCode.DictMerge, OpCode.DictClone, OpCode.DictTake, OpCode.DictEmpty,
		OpCode.SafeIndex, OpCode.TryParseScalar, OpCode.Slice, OpCode.SliceStep, OpCode.SliceFrom, OpCode.SliceStepFrom,
		OpCode.ListSlice, OpCode.StrGet, OpCode.StrChars, OpCode.CharsToStr, OpCode.NewObjectGeneric, OpCode.CloneObject,
		OpCode.CallGeneric, OpCode.CallVirtualGeneric, OpCode.CallBase, OpCode.ValueCompare, OpCode.SaveSp, OpCode.RestoreSp, OpCode.Stop,
		OpCode.PercentAdd, OpCode.PercentSub, OpCode.PercentMul, OpCode.PercentDiv,
	];

	internal static string Generate(KbcModule module) => Generate(module, new TinyStdLinks());

	internal static string Generate(KbcModule module, TinyStdLinks links)
	{
		if (module.EntryPoint < 0 || module.References.Count != 0)
			throw Unsupported("библиотеки без main или несвязанные модули");
		if (module.FunctionPool[module.EntryPoint].ParamTypes is not ([] or [{ Canonical: "list<str>" }]))
			throw Unsupported("эту сигнатуру main");

		// Для поиска по имени сохраняем каталог. В остальных случаях оставляем только
		// используемые функции и не меняем исходный модуль.
		var used = NativeCompiler.UsedNativeFunctions(module).ToHashSet();
		foreach (int index in used.Order())
		{
			var fn = module.FunctionPool[index];
			if (fn.IsNative && !Bindings.ContainsKey(fn.NativeKey ?? ""))
				links.Require(fn.NativeKey ?? fn.Name);
		}
		bool reflection = used.Any(i => ReflectionOwner(module.FunctionPool[i].NativeKey));
		bool extended = used.Any(i => module.FunctionPool[i].NativeKey is { } key && ReflectionOwner(key) && !Bindings.ContainsKey(key));
		bool lookup = used.Any(i => module.FunctionPool[i].NativeKey?.Split('|') is
			["object", "get_methods" or "get_method" or "methods" or "properties" or "get_property", ..]);
		extended |= lookup && NeedsNativeLookup(module, used);
		bool catalog = extended && lookup;
		if (!catalog && (reflection || module.FunctionPool.Any(f => f.Attributes.Any(a => a.Name is "kern.native_method" or "kern.native_property") &&
			!Bindings.ContainsKey(f.NativeKey ?? ""))))
			module = Kern.Compiler.Optimization.DeadFunctionEliminator.CompactNatives(
				KbcReader.Read(KbcWriter.Write(module)));
		// Все операции над одним ресурсом должны получать одно и то же представление.
		var groups = module.FunctionPool.Where(f => f.IsNative && !Bindings.ContainsKey(f.NativeKey ?? ""))
			.Select(f => ResourceGroup(f.NativeKey)).Where(g => g != null).ToHashSet();
		if (catalog) groups.UnionWith(["threads", "seq"]);
		var data = new StringBuilder();
		data.AppendLine("enum Op {");
		foreach (var op in Supported.Order())
			data.AppendLine($"op_{op} = {(int)op},");
		data.AppendLine("};");
		data.AppendLine($"enum Native {{ managed, std_call, {string.Join(", ", Bindings.Values.Distinct())} }};");
		data.AppendLine("struct Function { Native key; int argc, locals; bool async, generator, memo, instance; const int* code; int length, owner; };");
		data.AppendLine($"constexpr int entry = {module.EntryPoint};");
		data.AppendLine($"constexpr int init = {module.StaticInit}, globals = {module.FieldPool.Count};");
		data.AppendLine("constexpr int fieldCounts[] = {");
		foreach (var type in module.TypePool)
			data.Append(type.Fields.Count).Append(',');
		data.AppendLine("0 };");
		HashSet<string> time = [], math = [], strings = [];
		bool threads = false, sequences = false, slots = false, memo = false;
		HashSet<int> tests = [], typeValues = [], virtualCalls = [], lists = [], elements = [];
		HashSet<OpCode> emitted = [];
		var functions = new StringBuilder("constexpr Function functions[] = {\n");
		for (int i = 0; i < module.FunctionPool.Count; i++)
		{
			var fn = module.FunctionPool[i];
			int cache = fn.Flags.HasFlag(MemberFlags.Memo) &&
				(fn.Flags & (MemberFlags.Async | MemberFlags.Ctor | MemberFlags.Generator | MemberFlags.Native)) == 0 ? 1 : 0;
			memo |= cache != 0;
			int instance = fn.OwnerType >= 0 && module.TypePool[fn.OwnerType].GenericParams.Count > 0 &&
				!fn.Flags.HasFlag(MemberFlags.Static) ? 1 : 0;
			int generator = fn.Flags.HasFlag(MemberFlags.Generator) ? 1 : 0;
			sequences |= generator != 0;
			var key = "managed";
			var code = "nullptr";
			if (fn.IsNative)
			{
				if (extended && ReflectionOwner(fn.NativeKey) || groups.Contains(ResourceGroup(fn.NativeKey)) ||
					!Bindings.TryGetValue(fn.NativeKey ?? "", out key))
				{
					links.Add(i, fn.NativeKey ?? fn.Name);
					key = "std_call";
				}
				else switch (fn.NativeKey!.Split('|')[0])
				{
					case "kern.time" or "duration" or "datetime" or "stopwatch": time.Add(key); break;
					case "kern.core": threads |= fn.Name == "delay"; break;
					case "derive_slots": slots = true; break;
					case "kern.math": if (key != "math_clamp") math.Add(key); break;
					case "str": if (key != "str_to_i32") strings.Add(key); break;
					case "kern.io" or "kern.test" or "char" or "kern.text": break;
					case "seq": sequences = true; break;
					case "list" or "dict" or "span": break;
					case "object" or "field_info" or "method_info" or "property_info" or "attribute_info"
						or "reflect" or "type_builder": break;
					default: threads = true; break;
				}
			}
			else
			{
				if (fn.Code.Length == 0)
					throw Unsupported("функцию без тела");
				code = $"code{i}";
				data.AppendLine($"constexpr int {code}[] = {{");
				EmitCode(data, fn.Code, module, tests, typeValues, virtualCalls, lists, elements, emitted, generator != 0);
				data.AppendLine("};");
			}
			int async = fn.Flags.HasFlag(MemberFlags.Async) ? 1 : 0;
			threads |= async != 0;
			functions.AppendLine($"{{ {key}, {fn.ParamCount}, {fn.LocalCount}, {async}, {generator}, {cache}, {instance}, {code}, {fn.Code.Length}, {fn.OwnerType} }},");
		}
		if (links.Required)
		{
			data.AppendLine("#define HAS_STD");
			var proxies = module.FunctionPool.Index().Where(p => p.Item.Flags.HasFlag(MemberFlags.Abstract)).Select(p => $"id == {p.Index}");
			data.AppendLine($"constexpr bool isAbstract(int id) {{ return {string.Join(" || ", proxies.DefaultIfEmpty("false"))}; }}");
			links.Generate(module);
		}
		if (memo)
			data.AppendLine("#define HAS_MEMO");
		if (memo || slots || emitted.Overlaps([OpCode.ValueHash, OpCode.ValueHashFields, OpCode.ValueCompareFields, OpCode.ValueCompare]))
		{
			slots = true;
			data.AppendLine("#define HAS_PROTOCOLS");
		}
		if (sequences)
			data.AppendLine("#define HAS_SEQ");
		EmitDispatch(data, module, virtualCalls);
		if (math.Count > 0)
		{
			data.AppendLine("#define HAS_MATH");
			data.AppendLine($"constexpr bool isMath(Native key) {{ return {string.Join(" || ", math.Select(key => "key == " + key))}; }}");
		}
		if (strings.Count > 0)
		{
			data.AppendLine("#define HAS_STRINGS");
			data.AppendLine($"constexpr bool isString(Native key) {{ return {string.Join(" || ", strings.Select(key => "key == " + key))}; }}");
		}
		bool parseFloat = strings.Contains("str_to_f64") || emitted.Contains(OpCode.TryParseScalar) && module.TypeSigPool.Any(t => t.Canonical is "f16" or "f32" or "f64");
		if (parseFloat)
			data.AppendLine("#define HAS_PARSE_REAL");
		if (emitted.Overlaps([OpCode.PushF64, OpCode.ConvF16, OpCode.ConvF32, OpCode.ConvF64]) || reflection || parseFloat || math.Count > 0 ||
			module.ConstPool.Any(c => c.Kind == KConstKind.F64))
			data.AppendLine("#define HAS_REAL");
		if (links.Required) data.AppendLine("bool nativeMatches(const Value& v, int id);");
		data.AppendLine("bool matches(const Value& v, int id) {");
		if (links.Required) data.AppendLine("if (v.kind == Kind::Native) return nativeMatches(v, id);");
		data.AppendLine("switch (id) {");
		foreach (int id in tests)
		{
			var sig = module.TypeSigPool[id];
			string test = links.Required && sig is TypeSig.NamedSig { Args.Length: > 0 } named &&
				named.FullName != module.Name + ".Ok" && named.FullName != module.Name + ".Err"
				? "nativeMatches(v, id)" : TypeCheck(sig, module);
			data.AppendLine($"case {id}: return {test};");
		}
		data.AppendLine("default: return false; } }");
		if (threads || emitted.Contains(OpCode.Await))
			data.AppendLine("#define HAS_THREADS");
		if (time.Count > 0)
		{
			data.AppendLine("#define HAS_TIME");
			data.AppendLine("constexpr bool isTime(Native key) { return");
			data.AppendLine(string.Join(" || ", time.Select(key => "key == " + key)));
			data.AppendLine("; }");
		}
		data.Append(functions).AppendLine("};");
		data.AppendLine("struct Shape { const char* name; int start; const char* full; };");
		data.AppendLine("constexpr Shape shapes[] = {");
		bool fullNames = slots || module.FunctionPool.Any(f => f.NativeKey == "reflect|find_type|m|1|str");
		int start = 0;
		foreach (var type in module.TypePool)
		{
			data.AppendLine($"{{ {Literal(type.Name)}, {start}, {(fullNames ? Literal(type.FullName) : "nullptr")} }},");
			start += type.Fields.Count;
		}
		data.AppendLine("{ nullptr, 0 } };");
		data.AppendLine("constexpr const char* fields[] = {");
		foreach (var field in module.TypePool.SelectMany(t => t.Fields))
			data.AppendLine(field.Flags.HasFlag(MemberFlags.Padding) ? "nullptr," : Literal(field.Name) + ",");
		data.AppendLine("nullptr };");
		data.AppendLine("const Value constants[] = {");
		foreach (KConst value in module.ConstPool)
		{
			if (value.Kind is not (KConstKind.Str or KConstKind.Char))
			{
				data.AppendLine(Constant(value) + ",");
				continue;
			}
			bool character = value.Kind == KConstKind.Char;
			byte[] bytes = Encoding.UTF8.GetBytes(character ? value.AsChar.ToString() : (string)value.Ref!);
			data.Append(character ? $"Value{{ Kind::Char, {(int)value.AsChar}, std::string(\"" : "text(std::string(\"");
			for (int i = 0; i < bytes.Length; i++)
			{
				if (i > 0 && i % 1024 == 0)
					data.AppendLine("\"").Append('"');
				data.Append("\\x").Append(bytes[i].ToString("X2", CultureInfo.InvariantCulture));
			}
			data.AppendLine(character ? $"\", {bytes.Length}) }}," : $"\", {bytes.Length})),");
		}
		data.AppendLine("Value{} };");
		reflection |= typeValues.Count > 0 || emitted.Overlaps([OpCode.TypeOfValue, OpCode.TypeOfParam]);
		if (reflection || slots || links.Required)
			EmitTypeArguments(data, module, lists);
		if (reflection)
			EmitReflection(data, module, typeValues, elements, extended);
		return data.ToString();
	}

	private static string? ResourceGroup(string? key) => key?.Split('|')[0] switch
	{
		"thread" or "worker" or "channel" or "shared" or "atomic" or "mutex" or "amutex" or "semaphore"
			or "rw_lock" or "lock_guard" or "conc_list" or "conc_dict" or "conc_queue" => "threads",
		"duration" or "datetime" or "stopwatch" or "kern.time" => "time",
		"tasks" or "task" => "tasks",
		"seq" => "seq",
		_ => null,
	};

	private static string Literal(string value) =>
		"\"" + string.Concat(Encoding.UTF8.GetBytes(value).Select(b => $"\\x{b:X2}")) + "\"";

	private static string TypeCheck(TypeSig sig, KbcModule module)
	{
		if (sig is TypeSig.NullableSig optional)
			return $"(v.kind == Kind::Nil || {TypeCheck(optional.Inner, module)})";
		if (sig is TypeSig.UnionSig union)
			return "(" + string.Join(" || ", union.Members.Select(member => TypeCheck(member, module))) + ")";
		if (sig is TypeSig.NamedSig named)
		{
			int id = module.TypePool.FindIndex(t => t.FullName == named.FullName);
			if (id >= 0)
			{
				var types = Enumerable.Range(0, module.TypePool.Count).Where(i => Layout(module, i).Contains(id));
				string test = "((v.kind == Kind::Unit || v.kind == Kind::Object) && (" +
					string.Join(" || ", types.Select(i => $"v.n == {i}")) + "))";
				if (named.FullName == module.Name + ".Err") return $"((v.kind == Kind::Result && v.n == 1) || {test})";
				if (named.FullName == module.Name + ".Ok") return $"((v.kind == Kind::Result && v.n == 0) || {test})";
				if (named.Args.Length == 0) return test;
			}
		}
		if (sig.Canonical == "object") return "true";
		if (sig.Canonical == "num") return "(integral(v.kind) || fractional(v.kind))";
		if (sig.Canonical == "inum") return "integral(v.kind)";
		if (sig.Canonical == "fnum") return "fractional(v.kind)";
		string kind = sig.Canonical switch
		{
			"i8" => "SignedByte", "i16" => "Short", "u16" => "UShort", "u32" => "UInt", "u64" => "ULong",
			"f16" => "HalfReal", "f32" => "Single", "bool" => "Bool", "i32" => "Int", "i64" => "Long", "u8" => "Byte", "f64" => "Real",
			"type" => "Type", "str" => "Text", "char" => "Char", "nil" => "Nil", "none" => "None", "void" => "Void",
			_ => throw Unsupported($"проверку типа {sig.Canonical}"),
		};
		return "v.kind == Kind::" + kind;
	}

	private static void EmitCode(StringBuilder data, int[] code, KbcModule module, HashSet<int> tests, HashSet<int> typeValues,
		HashSet<int> virtualCalls, HashSet<int> lists, HashSet<int> elements, HashSet<OpCode> emitted, bool generator)
	{
		for (int pc = 0; pc < code.Length;)
		{
			var op = (OpCode)code[pc++];
			emitted.Add(op);
			if (!Supported.Contains(op) || op == OpCode.Yield && !generator)
				throw Unsupported($"инструкцию {op}");
			data.Append((int)op).Append(',');
			// Сохраняем идентичность типов без имён и метаданных рефлексии.
			for (int j = 0; j < OpCodeInfo.OperandCount(op); j++)
			{
				int arg = code[pc++];
				if (j == 0 && op is OpCode.NewObject or OpCode.NewObjectGeneric)
				{
					var type = module.TypePool[arg];
					// Отрицательный дескриптор отличает unit от ссылочного объекта.
					if (type.Kind is TypeDefKind.Unit or TypeDefKind.ImmutableUnit)
						arg = ~arg;
				}
				if (j == 0 && op is OpCode.CallVirtual or OpCode.CallVirtualGeneric)
					virtualCalls.Add(arg);
				if (j == 1 && op == OpCode.NewObjectGeneric || j == 2 && op is OpCode.CallGeneric or OpCode.CallVirtualGeneric)
					lists.Add(arg);
				if (arg >= 0 && (op == OpCode.NewDict || j == 0 && op is OpCode.NewArray or OpCode.NewList))
					elements.Add(arg);
				if (op == OpCode.TypeOfSig)
					typeValues.Add(arg);
				if (op is OpCode.IsType or OpCode.CastType or OpCode.TryCastType or OpCode.GuardListElement)
					tests.Add(arg);
				if (op == OpCode.NewTuple)
					arg = module.TypeSigListPool[arg].Length;
				if (op == OpCode.TryParseScalar)
				{
					if (module.TypeSigPool[arg] is not TypeSig.PrimSig { Kind: var kind } ||
						kind is not (PrimKind.Char or PrimKind.Bool or >= PrimKind.I8 and <= PrimKind.F64))
						throw Unsupported($"разбор {module.TypeSigPool[arg].Canonical}");
					arg = (int)Enum.Parse<Kern.Vm.Values.ValueKind>(kind.ToString());
				}
				data.Append(arg.ToString(CultureInfo.InvariantCulture)).Append(',');
			}
			data.AppendLine();
		}
	}
}
