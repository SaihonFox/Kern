// Стековая VM для статически проверенного подмножества KBC2.
// Заголовок image.h создаёт TinyImage из скомпонованного модуля.
#include "value.h"
#include <io.h>
#include <fcntl.h>
#include "collections.h"
#include "arithmetic.h"
#include "primitives.h"
#ifdef HAS_THREADS
#include "threads.h"
#endif

Value load(const Value& obj, size_t index);
#ifdef HAS_PROTOCOLS
#include "protocols.h"
#endif
#ifdef HAS_REFLECTION
#include "reflection.h"
#endif

#ifdef HAS_STD
#include "std_bridge.h"
#endif

#ifdef HAS_SEQ
Value seqCall(Native key, const Values& args);
#endif

Value nativeCall(Native key, const Values& args) {
#ifdef HAS_REFLECTION
	if (isReflection(key)) return reflection::dispatch(key, args);
#endif
#ifdef HAS_MATH
	if (isMath(key)) return mathCall(key, args);
#endif
#ifdef HAS_STRINGS
	if (isString(key)) return stringCall(key, args);
#endif
	switch (key) {
	case kern_core_print: case kern_core_println: case kern_core_eprintln: {
		string s = args.empty() ? "" : format(args[0]);
		if (key != kern_core_print) s += "\r\n";
		FILE* stream = key == kern_core_eprintln ? stderr : stdout;
		fwrite(s.data(), 1, s.size(), stream);
		fflush(stream);
		return {Kind::Void};
	}
	case io_flush: fflush(stdout); fflush(stderr); return {Kind::Void};
	case io_eof: {
		int c = fgetc(stdin);
		if (c != EOF) ungetc(c, stdin);
		return boolean(c == EOF);
	}
	case io_line: case io_read: {
		string result;
		for (int c; (c = fgetc(stdin)) != EOF;) {
			if (key == io_line && (c == '\n' || c == '\r')) {
				if (c == '\r') {
					int next = fgetc(stdin);
					if (next != EOF && next != '\n') ungetc(next, stdin);
				}
				break;
			}
			result += char(c);
		}
		return text(move(result));
	}
	case math_clamp: {
		auto lo = args.at(1).n, hi = args.at(2).n;
		if (lo > hi) throw runtime_error("Неверные границы clamp");
		return {Kind::Int, std::clamp(args.at(0).n, lo, hi)};
	}
	case test_assert:
		if (!args.at(0).n) throw runtime_error(args.size() > 1 ? args[1].s : "утверждение не выполнено");
		return {Kind::Void};
	case test_eq:
		if (!equal(args.at(0), args.at(1))) throw runtime_error("assert_eq не выполнено");
		return {Kind::Void};
	case test_near: {
		double a = decimalValue(args.at(0)), b = decimalValue(args.at(1));
		double epsilon = args.size() > 2 ? decimalValue(args[2]) : 1e-9;
		if (!(epsilon >= 0 && (a == b || std::abs(a - b) <= epsilon))) throw runtime_error("assert_near не выполнено");
		return {Kind::Void};
	}
#ifdef HAS_PROTOCOLS
	case slots_count: case slots_name: case slots_order: case slots_mix: case slots_compare:
	case slots_digest: case slots_field: case slots_repr: case slots_seed: return derive(key, args);
#endif
	case kern_core_panic: throw runtime_error(args.at(0).s);
	case kern_core_format: return text(format(args.at(0)));
	case kern_core_format_spec: return text(interpolate(args.at(0), args.at(1).s));
#ifdef HAS_SEQ
	case seq_iter: case seq_len: case seq_to_list: case seq_next:
	case seq_map: case seq_filter: case seq_take: case seq_skip: return seqCall(key, args);
#endif
	case span_get: case span_empty: case span_len: case span_set: case span_create: case span_list: return spanCall(key, args);
	case list_len: case list_add: case list_join: case list_map: case list_contains: return listCall(key, args);
	case dict_keys: case dict_len: case dict_contains_key: case dict_get_or: return dictCall(key, args);
	case char_code: return {Kind::Int, args.at(0).n};
	case char_to_str: return text(args.at(0).s);
	case text_from_code: return character(wchar_t(args.at(0).n));
	case str_to_i32: return parseScalar(args.at(0).s, Kind::Int);
	}
#ifdef HAS_TIME
	if (isTime(key)) return clock_api::timeCall(key, args);
#endif
#ifdef HAS_THREADS
	return threadCall(key, args);
#else
	throw runtime_error("Неизвестный нативный вызов");
#endif
}

Value statics = object(Kind::Object, Values(globals));

Value load(const Value& obj, size_t index) {
	auto& node = obj.node();
	std::lock_guard lock(node.gate);
	return node.items.at(index);
}

void store(const Value& obj, size_t index, Value item) {
	auto& node = obj.node();
	std::lock_guard lock(node.gate);
	node.items.at(index) = move(item);
}

Value rangeLength(const Values& range) {
	if (range.size() != 4) throw runtime_error("Ожидался диапазон");
	if (range[0].kind == Kind::Nil || range[1].kind == Kind::Nil)
		throw runtime_error("Для перебора диапазона нужны обе границы");
	I64 x = range[0].n, y = range[1].n, step = range[2].n;
	if (!step) throw runtime_error("Шаг диапазона равен нулю");
	if ((step > 0 && x > y) || (step < 0 && x < y)) return {Kind::Int};
	U64 distance = step > 0 ? U64(y) - x : U64(x) - y;
	U64 stride = step > 0 ? U64(step) : 0 - U64(step);
	U64 length = distance / stride;
	if (length > INT32_MAX || (length += (range[3].n || distance % stride)) > INT32_MAX)
		throw runtime_error("Слишком длинный диапазон");
	return {Kind::Int, I64(length)};
}

struct Frame {
	Values stack;
	Value pop() {
		if (stack.empty()) throw runtime_error("Пустой стек");
		auto v = move(stack.back());
		stack.pop_back();
		return v;
	}
	void push(Value value) { stack.push_back(move(value)); }
	Values take(size_t count) {
		if (count > stack.size()) throw runtime_error("Недостаточно аргументов");
		auto start = stack.end() - count;
		Values result(std::make_move_iterator(start), std::make_move_iterator(stack.end()));
		stack.erase(start, stack.end());
		return result;
	}

	Values locals;
	Value closure, slots;
	FrameTypes types;
	const int* code;
	int pc = 0, length;
	bool yielded = false;

	Frame(const Function& fn, Values args, Value captures, FrameTypes context)
		: locals(move(args)), closure(move(captures)), types(move(context)), code(fn.code), length(fn.length) {
		locals.resize(fn.locals);
	}

	Value run() {
		yielded = false;
		while (true) {
			if (!code || pc < 0 || pc >= length) throw runtime_error("Выход за границы байткода");
			int op = code[pc++];
			switch (op) {
			case op_Nop: break;
			case op_Stop: return {Kind::Void};
			case op_MatchFail: throw runtime_error("Ни одна ветвь match не подошла");
			case op_Pop: pop(); break;
			case op_Dup: push(stack.at(stack.size() - 1)); break;
			case op_Swap: std::swap(stack.at(stack.size() - 1), stack.at(stack.size() - 2)); break;
			case op_PushConst: push(constants[code[pc++]]); break;
			case op_PushI32: push({Kind::Int, code[pc++]}); break;
			case op_PushI64: case op_PushF64: {
				auto bits = uint32_t(code[pc]) | (U64(code[pc + 1]) << 32);
				pc += 2;
				push({op == op_PushF64 ? Kind::Real : Kind::Long, I64(bits)});
				break;
			}
			case op_PushFalse: case op_PushTrue: push(boolean(op == op_PushTrue)); break;
			case op_PushNone: push({}); break;
			case op_PushVoid: push({Kind::Void}); break;
			case op_PushNil: push({Kind::Nil}); break;
			case op_LoadLocal: push(slots.ref ? load(slots, code[pc++]) : locals.at(code[pc++])); break;
			case op_StoreLocal: case op_SaveSp: {
				auto value = op == op_SaveSp ? Value{Kind::Int, I64(stack.size())} : pop();
				if (slots.ref) store(slots, code[pc++], move(value));
				else locals.at(code[pc++]) = move(value);
				break;
			}
			case op_RestoreSp: {
				auto count = slots.ref ? load(slots, code[pc++]) : locals.at(code[pc++]);
				if (count.kind != Kind::Int || U64(count.n) > stack.size()) throw runtime_error("Неверная глубина стека");
				stack.resize(count.n);
				break;
			}
			case op_LoadStatic: push(load(statics, code[pc++])); break;
			case op_StoreStatic: store(statics, code[pc++], pop()); push({Kind::Void}); break;
			case op_RefLocal:
				if (!slots.ref) slots = object(Kind::Object, move(locals));
				push(object(Kind::Ref, {slots}, code[pc++]));
				break;
			case op_RefStatic: push(object(Kind::Ref, {statics}, code[pc++])); break;
			case op_RefField: push(object(Kind::Ref, {pop()}, code[pc++])); break;
			case op_LoadRef: case op_StoreRef: {
				auto item = op == op_StoreRef ? pop() : Value{};
				auto ref = pop();
				auto owner = ref.kind == Kind::Cell ? ref : load(ref, 0);
				if (op == op_StoreRef) store(owner, ref.n, move(item));
				else push(load(owner, ref.n));
				break;
			}
			case op_BitAnd: case op_BitOr: case op_BitXor: case op_Shl: case op_Shr:
			case op_And: case op_Or: case op_Pow:
			case op_PercentAdd: case op_PercentSub: case op_PercentMul: case op_PercentDiv:
			case op_Add: case op_Sub: case op_Mul: case op_Div: case op_Mod:
			case op_Eq: case op_Ne: case op_Lt: case op_Le: case op_Gt: case op_Ge: {
				auto right = pop();
				push(binary(op, pop(), right));
				break;
			}
			case op_Not: push(boolean(!pop().n)); break;
#ifdef HAS_PROTOCOLS
			case op_ValueHash: case op_ValueHashFields:
				push(number(Kind::ULong, valueHash(pop(), op == op_ValueHashFields)));
				break;
			case op_ValueCompare: case op_ValueCompareFields: {
				auto b = pop(), a = pop();
				push({Kind::Int, compare(a, b, op == op_ValueCompareFields)});
				break;
			}
#endif
			case op_BitNot: { auto v = pop(); push(number(v.kind, ~v.n)); break; }
			case op_Neg: { auto v = pop(); push(fractional(v.kind) ? real(-decimalValue(v), v.kind) : number(v.kind, 0 - U64(v.n))); break; }
			case op_ConvBool: push(boolean(decimalValue(pop()) != 0)); break;
			case op_ConvChar: push(character(wchar_t(integer(pop(), Kind::UShort).n))); break;
			case op_ConvF16: push(real(decimalValue(pop()), Kind::HalfReal)); break;
			case op_ConvF32: push(real(decimalValue(pop()), Kind::Single)); break;
			case op_ConvF64: push(real(decimalValue(pop()))); break;
			case op_ConvI8: push(integer(pop(), Kind::SignedByte)); break;
			case op_ConvI16: push(integer(pop(), Kind::Short)); break;
			case op_ConvU16: push(integer(pop(), Kind::UShort)); break;
			case op_ConvU32: push(integer(pop(), Kind::UInt)); break;
			case op_ConvU64: push(integer(pop(), Kind::ULong)); break;
			case op_ConvU8: push(integer(pop(), Kind::Byte)); break;
			case op_ConvI32: case op_ConvI64: push(integer(pop(), op == op_ConvI32 ? Kind::Int : Kind::Long)); break;
			case op_Jmp: pc = code[pc]; break;
			case op_JmpIf: case op_JmpIfNot: pc = (pop().n != 0) == (op == op_JmpIf) ? code[pc] : pc + 1; break;
			case op_Call: case op_CallBase: case op_CallVirtual: case op_CallGeneric: case op_CallVirtualGeneric: {
				int id = code[pc++];
				auto args = take(code[pc++]);
				FrameTypes arguments;
				if (op == op_CallGeneric || op == op_CallVirtualGeneric) {
#ifdef HAS_TYPES
					arguments = typeArguments(code[pc], types);
#endif
					++pc;
				}
				if ((op == op_CallVirtual || op == op_CallVirtualGeneric) && !args.empty() &&
					(args[0].kind == Kind::Object || args[0].kind == Kind::Unit))
					id = dispatch(int(args[0].n), id);
				if (op == op_CallBase && functions[id].owner >= 0) {
					auto& node = args.at(0).node();
					std::lock_guard lock(node.gate);
					auto& done = node.constructed;
					if (std::find(done.begin(), done.end(), functions[id].owner) != done.end()) {
						push({Kind::Void});
						break;
					}
					done.push_back(functions[id].owner);
				}
				push(invoke(id, move(args), {}, move(arguments)));
				break;
			}
			case op_TailCall: {
				const auto& next = functions[code[pc++]];
				locals = take(code[pc++]);
				locals.resize(next.locals);
				slots = {};
				length = next.length;
				if (code != next.code) closure = {};
				code = next.code;
				pc = 0;
				break;
			}
			case op_CallValue: {
				auto args = take(code[pc++]);
				push(call(pop(), move(args)));
				break;
			}
			case op_Yield: yielded = true; return pop();
			case op_Ret: {
				auto v = pop();
				if (!stack.empty()) throw runtime_error("Нарушен баланс стека");
				return v;
			}
			case op_NewObject: case op_NewObjectGeneric: {
				int tag = code[pc++];
				int type = tag < 0 ? ~tag : tag;
				auto value = object(tag < 0 ? Kind::Unit : Kind::Object, Values(fieldCounts[type]), type);
				if (op == op_NewObjectGeneric) {
#ifdef HAS_TYPES
					value.node().types = typeArguments(code[pc], types);
#endif
					++pc;
				}
				push(move(value));
				break;
			}
			case op_CloneObject: case op_CopyUnit: push(copyUnit(pop())); break;
			case op_Repeat: {
				auto b = pop(), a = pop();
				if (a.kind == Kind::Long) std::swap(a, b);
				if (b.n < 0 || b.n > 1000000) throw runtime_error("Недопустимое число повторений");
				string result;
				for (I64 i = 0; i < b.n; i++) result += a.s;
				push(text(move(result)));
				break;
			}
			case op_LoadField: push(load(pop(), code[pc++])); break;
			case op_StoreField: {
				auto v = pop();
				store(pop(), code[pc++], move(v));
				push({Kind::Void});
				break;
			}
			case op_NewList: case op_NewArray: {
				int element = code[pc++];
				auto value = object(op == op_NewList ? Kind::List : Kind::Array, take(code[pc++]));
#ifdef HAS_REFLECTION
				if (element >= 0) value.node().types = {resolveType(element, types)};
#endif
				push(move(value));
				break;
			}
			case op_ListAppend: case op_ListAppendRange: {
				auto item = pop(), list = pop();
				if (op == op_ListAppend) listCall(list_add, {list, item});
				else {
					auto more = valuesOf(item);
					auto& node = list.node();
					std::lock_guard lock(node.gate);
					for (const auto& value : more) checkWrite(node, value);
					node.items.insert(node.items.end(), more.begin(), more.end());
				}
				push(move(list));
				break;
			}
			case op_NewTuple: push(object(Kind::Tuple, take(code[pc++]))); break;
			case op_TupleGet: push(load(pop(), code[pc++])); break;
			case op_ListToArray: push(object(Kind::Array, valuesOf(pop()))); break;
			case op_NewDict: {
				auto value = object(Kind::Dictionary);
#ifdef HAS_REFLECTION
				value.node().types = {resolveType(code[pc], types), resolveType(code[pc + 1], types)};
#endif
				pc += 2;
				push(move(value));
				break;
			}
			case op_DictEmpty: case op_DictClone: case op_DictSet: case op_DictMerge:
			case op_DictGet: case op_DictTake: {
				auto value = op == op_DictSet ? pop() : Value{};
				auto key = op == op_DictEmpty || op == op_DictClone ? Value{} : pop();
				push(dictionary(op, pop(), key, value));
				break;
			}
			case op_SafeIndex: case op_StrGet: case op_ListGet: case op_ListSet: {
				Value item = op == op_ListSet ? pop() : Value{};
				auto index = pop();
				auto result = indexed(op, pop(), index, item);
				if (op != op_ListSet) push(move(result));
				break;
			}
			case op_Slice: case op_SliceStep: case op_SliceFrom: case op_SliceStepFrom: case op_ListSlice: {
				bool inclusive = (op == op_Slice || op == op_SliceStep) && code[pc++];
				auto step = op == op_SliceStep || op == op_SliceStepFrom ? pop().n : 1;
				if (step <= 0) throw runtime_error("Шаг среза должен быть положительным");
				auto end = op == op_SliceFrom || op == op_SliceStepFrom ? Value{Kind::Nil} : pop();
				auto start = pop();
				push(slice(pop(), start, end, step, inclusive));
				break;
			}
			case op_StrChars: {
				Values chars;
				for (wchar_t c : wide(pop().s)) chars.push_back(character(c));
				push(object(Kind::List, move(chars)));
				break;
			}
			case op_CharsToStr: {
				std::wstring result;
				for (auto& c : valuesOf(pop())) result += wchar_t(c.n);
				push(text(utf8(result)));
				break;
			}
			case op_TryParseScalar: push(parseScalar(pop().s, Kind(code[pc++]))); break;
			case op_ListLen: push(nativeCall(list_len, {pop()})); break;
			case op_NewCell: push(object(Kind::Cell, {pop()})); break;
			case op_LoadCell: push(load(pop(), 0)); break;
			case op_StoreCell: { auto v = pop(); store(pop(), 0, move(v)); break; }
			case op_MakeFunc: case op_MakeClosure: {
				int id = code[pc++];
				auto fn = object(Kind::Func, op == op_MakeFunc ? Values{} : take(code[pc++]), id);
#ifdef HAS_TYPES
				if (op == op_MakeClosure) fn.node().types = types;
#endif
				push(move(fn));
				break;
			}
			case op_LoadCapture: push(load(closure, code[pc++])); break;
			case op_NewRange: {
				auto items = take(4);
				if (items[2].n == 0) throw runtime_error("Шаг диапазона равен нулю");
				push(object(Kind::Range, move(items)));
				break;
			}
			case op_RangeStart: case op_RangeEnd: case op_RangeStep: case op_RangeInclusive:
				push(load(pop(), op - op_RangeStart));
				break;
			case op_RangeLength: push(rangeLength(pop().node().items)); break;
			case op_RangeContains: {
				auto range = pop();
				push(boolean(contains(range.node().items, pop().n)));
				break;
			}
			case op_RangeSlice: {
				auto range = pop();
				auto& items = range.node().items;
				push(slice(pop(), items.at(0), items.at(1), items.at(2).n, items.at(3).n != 0));
				break;
			}
			case op_RangeAt: {
				auto i = pop().n;
				auto range = pop();
				auto& items = range.node().items;
				if (i < 0 || i >= rangeLength(items).n) throw runtime_error("Индекс за границами диапазона");
				push(number(items[0].kind, items[0].n + U64(i) * items[2].n));
				break;
			}
#ifdef HAS_REFLECTION
			case op_TypeOfSig: push(reflection::type(resolveType(code[pc++], types))); break;
			case op_TypeOfValue: push(reflection::typeOf(pop())); break;
			case op_TypeOfParam: push(reflection::type(types.at(code[pc++]))); break;
#endif
			case op_RefEq: case op_RefNe: {
				auto b = pop(), a = pop();
				push(boolean((a.ref && a.ref == b.ref) == (op == op_RefEq)));
				break;
			}
			case op_GuardListElement: {
				if (stack.empty() || stack.back().kind != Kind::List) throw runtime_error("Ожидался список чисел");
				auto& list = stack.back().node();
				std::lock_guard lock(list.gate);
				if (list.guard < 0) list.guard = code[pc];
				++pc;
				break;
			}
			case op_IsType: case op_CastType: case op_TryCastType: {
				auto v = pop();
				bool ok = matches(v, code[pc++]);
				if (op == op_IsType) push(boolean(ok));
				else if (ok) push(move(v));
				else if (op == op_TryCastType) push({Kind::Nil});
				else throw runtime_error("Невозможно привести значение к указанному типу");
				break;
			}
			case op_ArraySumI32: case op_ArraySubtract: case op_ArrayProduct:
			case op_ArraySumSquares: case op_ArraySubtractSquares: case op_ArrayProductSquares: {
				auto last = pop(), acc = pop(), array = pop();
				int action = op == op_ArraySubtract || op == op_ArraySubtractSquares ? op_Sub :
					op == op_ArrayProduct || op == op_ArrayProductSquares ? op_Mul : op_Add;
				bool square = op == op_ArraySumSquares || op == op_ArraySubtractSquares || op == op_ArrayProductSquares;
				auto& node = array.node();
				std::lock_guard lock(node.gate);
				for (const auto& item : node.items) {
					last = item;
					acc = binary(action, acc, square ? binary(op_Mul, item, item) : item);
				}
				push(move(acc));
				push(move(last));
				break;
			}
#ifdef HAS_THREADS
			case op_Await: {
				auto task = pop();
#ifdef HAS_STD
				if (task.kind == Kind::Native) push(stdBridge::invokeStd(-1, {task}));
				else
#endif
					push(waitFor(task));
				break;
			}
#endif
			default: throw runtime_error("Неизвестная инструкция");
			}
		}
	}
};

#ifdef HAS_SEQ
#include "sequence.h"
#endif

#ifdef HAS_MEMO
#include "memo.h"
#endif

Value invoke(int id, Values args, Value closure, FrameTypes types) {
	const auto& fn = functions[id];
	if (fn.argc != args.size()) throw runtime_error("Неверное число аргументов");
#ifdef HAS_STD
	if (isAbstract(id) && !args.empty() && args[0].kind == Kind::Native)
		return stdBridge::invokeStd(-5 - id, args, types);
	if (fn.key == std_call) return stdBridge::invokeStd(id, args, types);
#endif
	if (fn.key != managed) return nativeCall(fn.key, args);
#ifdef HAS_TYPES
	if (fn.instance && !args.empty() && (args[0].kind == Kind::Object || args[0].kind == Kind::Unit)) {
		auto owner = ownerTypes(int(args[0].n), fn.owner, args[0].node().types);
		types.insert(types.end(), owner.begin(), owner.end());
	}
#endif
#ifdef HAS_MEMO
	if (fn.memo) return memoized(id, move(args), move(closure), move(types));
#endif
#ifdef HAS_SEQ
	if (fn.generator) {
		auto core = std::make_shared<Sequence>();
		core->frame = std::make_unique<Frame>(fn, move(args), move(closure), move(types));
		return sequenceView(move(core));
	}
#endif
#ifdef HAS_THREADS
	if (fn.async) return launch([id, args = move(args), closure = move(closure), types = move(types)]() mutable {
		return Frame(functions[id], move(args), move(closure), move(types)).run();
	});
#endif
	return Frame(fn, move(args), move(closure), move(types)).run();
}

#ifdef HAS_STD
extern "C" int tiny_start(int argc, wchar_t** argv, stdBridge::Dispatch dispatch, stdBridge::Release release) {
	stdBridge::dispatch = dispatch;
	stdBridge::release = release;
	struct Shutdown { ~Shutdown() { stdBridge::release = nullptr; } } shutdown;
#else
int wmain(int argc, wchar_t** argv) {
#endif
	// Не преобразовываем переводы строк повторно при выводе текста из файлов.
	if (_fileno(stdout) >= 0) _setmode(_fileno(stdout), _O_BINARY);
	if (_fileno(stderr) >= 0) _setmode(_fileno(stderr), _O_BINARY);
	SetConsoleOutputCP(CP_UTF8);
	SetConsoleCP(CP_UTF8);
	try {
		if (argc > 1 && (!wcscmp(argv[1], L"--debug") || !wcscmp(argv[1], L"--debug-wait") ||
			!wcscmp(argv[1], L"--debug-port"))) {
			fprintf(stderr, "Для отладки пересоберите программу с --full.\n");
			return 2;
		}
		Values args;
		if (functions[entry].argc) {
			Values list;
			for (int i = argc > 1 && !wcscmp(argv[1], L"--") ? 2 : 1; i < argc; ++i) {
				int size = WideCharToMultiByte(CP_UTF8, 0, argv[i], -1, nullptr, 0, nullptr, nullptr);
				string s(size, '\0');
				if (!size || !WideCharToMultiByte(CP_UTF8, 0, argv[i], -1, s.data(), size, nullptr, nullptr))
					throw runtime_error("Ошибка чтения аргумента");
				s.pop_back();
				list.push_back(text(move(s)));
			}
			args.push_back(object(Kind::List, move(list)));
		}
#ifdef HAS_REFLECTION
		loadSchemas();
#endif
		if (init >= 0) invoke(init, {});
		auto result = invoke(entry, move(args));
#ifdef HAS_THREADS
		if (result.kind == Kind::Task) result = waitFor(result);
#endif
		return result.kind == Kind::Int ? int(result.n) : 0;
	}
	catch (const std::exception& e) {
		fprintf(stderr, "ошибка выполнения: %s\n", e.what());
		return 1;
	}
}
