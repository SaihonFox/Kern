// Стековая VM для статически проверенного подмножества KBC2.
// Заголовок image.h создаёт TinyImage из скомпонованного модуля.
#include "value.h"
#ifdef HAS_THREADS
#include "threads.h"
#endif

Value nativeCall(Native key, const Values& args) {
	switch (key) {
	case kern_core_print: case kern_core_println: case kern_core_eprintln: {
		string s = args.empty() ? "" : format(args[0]);
		if (key != kern_core_print) s += '\n';
		FILE* stream = key == kern_core_eprintln ? stderr : stdout;
		fwrite(s.data(), 1, s.size(), stream);
		fflush(stream);
		return {Kind::Void};
	}
	case kern_core_panic: throw runtime_error(args.at(0).s);
	case kern_core_format: return text(format(args.at(0)));
	case list_len: case list_add: {
		auto& node = args.at(0).node();
		std::lock_guard lock(node.gate);
		if (key == list_len) return {Kind::Int, I64(node.items.size())};
		node.items.push_back(args.at(1));
		return {Kind::Void};
	}
	}
#ifdef HAS_TIME
	if (isTime(key))
		return clock_api::timeCall(key, args);
#endif
#ifdef HAS_THREADS
	return threadCall(key, args);
#else
	throw runtime_error("Неизвестный нативный вызов");
#endif
}

Value binary(int op, const Value& a, const Value& b) {
	if (op == op_Eq || op == op_Ne) return boolean(equal(a, b) == (op == op_Eq));
	if (op == op_Add && a.kind == Kind::Text && b.kind == Kind::Text) return text(a.s + b.s);
	I64 x = a.n, y = b.n;
	if ((a.kind == Kind::Text || a.kind == Kind::Char) && a.kind == b.kind) { x = a.s.compare(b.s); y = 0; }
	else if (a.kind != Kind::Int && a.kind != Kind::Long) throw runtime_error("Ожидалось число");
	switch (op) {
	case op_Lt: return boolean(x < y);
	case op_Le: return boolean(x <= y);
	case op_Gt: return boolean(x > y);
	case op_Ge: return boolean(x >= y);
	case op_Add: return number(a.kind, U64(x) + y);
	case op_Sub: return number(a.kind, U64(x) - y);
	case op_Mul: return number(a.kind, U64(x) * y);
	case op_Div: case op_Mod:
		if (!y) throw runtime_error("Деление на ноль");
		if (x == INT64_MIN && y == -1) throw runtime_error("Переполнение");
		return number(a.kind, op == op_Div ? x / y : x % y);
	default: throw runtime_error("Неизвестная операция");
	}
}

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

	Value run(const Function& fn, Values locals, Value closure) {
		locals.resize(fn.locals);
		const int* code = fn.code;
		int pc = 0;
		while (true) {
			int op = code[pc++];
			switch (op) {
			case op_Nop: break;
			case op_Pop: pop(); break;
			case op_Dup: push(stack.at(stack.size() - 1)); break;
			case op_Swap: std::swap(stack.at(stack.size() - 1), stack.at(stack.size() - 2)); break;
			case op_PushConst: push(constants[code[pc++]]); break;
			case op_PushI32: push({Kind::Int, code[pc++]}); break;
			case op_PushI64: {
				auto bits = uint32_t(code[pc]) | (U64(code[pc + 1]) << 32);
				pc += 2;
				push({Kind::Long, I64(bits)});
				break;
			}
			case op_PushFalse: case op_PushTrue: push(boolean(op == op_PushTrue)); break;
			case op_PushNone: push({}); break;
			case op_PushVoid: push({Kind::Void}); break;
			case op_PushNil: push({Kind::Nil}); break;
			case op_LoadLocal: push(locals.at(code[pc++])); break;
			case op_StoreLocal: locals.at(code[pc++]) = pop(); break;
			case op_Add: case op_Sub: case op_Mul: case op_Div: case op_Mod:
			case op_Eq: case op_Ne: case op_Lt: case op_Le: case op_Gt: case op_Ge: {
				auto right = pop();
				push(binary(op, pop(), right));
				break;
			}
			case op_Not: push(boolean(!pop().n)); break;
			case op_Neg: { auto v = pop(); push(number(v.kind, 0 - U64(v.n))); break; }
			case op_ConvI32: case op_ConvI64: push(number(op == op_ConvI32 ? Kind::Int : Kind::Long, pop().n)); break;
			case op_Jmp: pc = code[pc]; break;
			case op_JmpIf: case op_JmpIfNot: pc = (pop().n != 0) == (op == op_JmpIf) ? code[pc] : pc + 1; break;
			case op_Call: case op_CallVirtual: {
				int id = code[pc++];
				push(invoke(id, take(code[pc++])));
				break;
			}
			case op_TailCall: {
				const auto& next = functions[code[pc++]];
				locals = take(code[pc++]);
				locals.resize(next.locals);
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
			case op_Ret: {
				auto v = pop();
				if (!stack.empty()) throw runtime_error("Нарушен баланс стека");
				return v;
			}
			case op_NewObject: {
				int tag = code[pc++];
				int type = tag < 0 ? ~tag : tag;
				push(object(tag < 0 ? Kind::Unit : Kind::Object, Values(fieldCounts[type]), type));
				break;
			}
			case op_CopyUnit: push(copyUnit(pop())); break;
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
			case op_NewList: ++pc; push(object(Kind::List, take(code[pc++]))); break;
			case op_ListGet: case op_ListSet: {
				Value item = op == op_ListSet ? pop() : Value{};
				auto index = pop().n;
				auto list = pop();
				auto& node = list.node();
				std::lock_guard lock(node.gate);
				if (index < 0) index += I64(node.items.size());
				if (index < 0 || index >= node.items.size()) throw runtime_error("Индекс за границами списка");
				if (op == op_ListSet) node.items[index] = move(item);
				else push(node.items[index]);
				break;
			}
			case op_ListLen: push(nativeCall(list_len, {pop()})); break;
			case op_NewCell: push(object(Kind::Cell, {pop()})); break;
			case op_LoadCell: push(load(pop(), 0)); break;
			case op_StoreCell: { auto v = pop(); store(pop(), 0, move(v)); break; }
			case op_MakeFunc: case op_MakeClosure: {
				int id = code[pc++];
				push(object(Kind::Func, op == op_MakeFunc ? Values{} : take(code[pc++]), id));
				break;
			}
			case op_LoadCapture: push(load(closure, code[pc++])); break;
			case op_NewRange: {
				auto items = take(4);
				auto count = rangeLength(items);
				push(object(Kind::Range, move(items), count.n));
				break;
			}
			case op_RangeLength: push({Kind::Int, pop().n}); break;
			case op_RangeAt: {
				auto i = pop().n;
				auto range = pop();
				auto& items = range.node().items;
				if (i < 0 || i >= range.n) throw runtime_error("Индекс за границами диапазона");
				push(number(items[0].kind, items[0].n + U64(i) * items[2].n));
				break;
			}
			case op_IsType: {
				auto v = pop();
				int tag = code[pc++];
				push(boolean(v.kind == Kind::Result && v.n == tag));
				break;
			}
#ifdef HAS_THREADS
			case op_Await: push(waitFor(pop())); break;
#endif
			default: throw runtime_error("Неизвестная инструкция");
			}
		}
	}
};

Value invoke(int id, Values args, Value closure) {
	const auto& fn = functions[id];
	if (fn.argc != args.size()) throw runtime_error("Неверное число аргументов");
	if (fn.key != managed) return nativeCall(fn.key, args);
#ifdef HAS_THREADS
	if (fn.async) return launch([id, args = move(args), closure = move(closure)]() mutable {
		return Frame{}.run(functions[id], move(args), closure);
	});
#endif
	return Frame{}.run(fn, move(args), closure);
}

int wmain(int argc, wchar_t** argv) {
	SetConsoleOutputCP(CP_UTF8);
	try {
		Values args;
		if (functions[entry].argc) {
			Values list;
			for (int i = 1; i < argc; ++i) {
				int size = WideCharToMultiByte(CP_UTF8, 0, argv[i], -1, nullptr, 0, nullptr, nullptr);
				string s(size, '\0');
				if (!size || !WideCharToMultiByte(CP_UTF8, 0, argv[i], -1, s.data(), size, nullptr, nullptr))
					throw runtime_error("Ошибка чтения аргумента");
				s.pop_back();
				list.push_back(text(move(s)));
			}
			args.push_back(object(Kind::List, move(list)));
		}
		auto result = invoke(entry, move(args));
#ifdef HAS_THREADS
		if (result.kind == Kind::Task) result = waitFor(result);
#endif
		return result.kind == Kind::Int ? int(result.n) : 0;
	}
	catch (const std::exception& e) {
		fprintf(stderr, "Паника Kern: %s\n", e.what());
		return 1;
	}
}
