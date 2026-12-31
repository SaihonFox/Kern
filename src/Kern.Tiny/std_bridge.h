#pragma once
#include <atomic>
// ABI для статически слинкованных вызовов Kern.Runtime. За границу не передаём
// ни layout C++-объектов, ни управляемые адреса. Доступ к Value только через access.
#ifdef HAS_SEQ
bool nextItem(const Value& view, Value& item);
#endif
namespace stdBridge {
using Access = I64 (*)(int, Value*, I64, void*);
using Dispatch = int (*)(Access, int, Value*, Value*);
Dispatch dispatch;
using Release = void (*)(void*);
std::atomic<Release> release;
enum Operation {
	Tag, Bits, Data, Length, Count, Element, Identity, Copy, Destroy, Scalar, String, Container,
	Append, Assign, Replace, Handle, SetHandle, Invoke, Allocate, SchemaName, TypeCount, TypeArgument, Cache, WaitTask, Ready, Method, Next, AddType, TypeDescriptor, TimeScalar
};
static_assert(int(Kind::Text) == 16 && int(Kind::Func) == 22 && int(Kind::Dictionary) == 35);
I64 access(int operation, Value* target, I64 index, void* pointer) noexcept {
	auto other = static_cast<Value*>(pointer);
	try {
		switch (operation) {
		case Allocate: return I64(new Value{});
		case Tag: return int(target->kind);
		case Bits: return target->n;
		case Data: return I64(target->s.data());
		case Length: return I64(target->s.size());
		case Count: {
			auto& n = target->node();
			std::lock_guard lock(n.gate);
			return I64(n.items.size());
		}
		case Element: return I64(new Value(load(*target, index)));
		case Identity: return I64(target->ref.get());
		case Copy: return I64(new Value(*target));
		case Destroy: delete target; break;
#ifdef HAS_TIME
		case TimeScalar: *target = Value{Kind(index), I64(pointer)}; break;
#endif
		case Scalar:
			*target = Kind(index) == Kind::Char ? character(wchar_t(I64(pointer))) : Value{Kind(index), I64(pointer)};
			break;
		case String: *target = text(string(index ? static_cast<const char*>(pointer) : "", size_t(index))); break;
		case Container: *target = object(Kind(index), {}, I64(pointer)); break;
		case Append: target->node().items.push_back(*other); break;
		case Assign: *target = *other; break;
		case Replace: {
			auto& n = target->node();
			std::lock_guard lock(n.gate);
			auto& items = other->node().items;
			for (auto& item : items) checkWrite(n, item);
			n.items = move(items);
			break;
		}
		case Handle: return I64(target->node().handle.get());
		case SetHandle: case Cache: {
			std::shared_ptr<void> handle(pointer, [](void* h) { if (auto freeHandle = release.load()) freeHandle(h); });
			if (operation == SetHandle) *target = object(Kind::Native);
			target->node().handle = move(handle);
			break;
		}
#ifdef HAS_THREADS
		case Ready: return target->node().task.wait_for(std::chrono::milliseconds(0)) == std::future_status::ready;
		case WaitTask: *other = waitFor(*target); break;
#endif
		case Method:
			if (index < 0 || size_t(index) >= std::size(functions)) throw runtime_error("Неизвестный метод Tiny VM");
			*other = invoke(int(index), move(other->node().items));
			break;
		case TypeDescriptor:
			*target = object(Kind::Tuple);
			target->s.assign(static_cast<const char*>(pointer), size_t(index));
			break;
		case AddType: target->node().types.push_back({int(index), other->s, move(other->node().types)}); break;
#ifdef HAS_SEQ
		case Next: return nextItem(*target, *other) ? 1 : 2;
#endif
		case Invoke: *other = call(*target, move(other->node().items)); break;
#ifdef HAS_REFLECTION
		case SchemaName: return target->node().schema ? I64(target->node().schema->name.c_str()) : 0;
#endif
		case TypeCount: return I64(target->node().types.size());
		case TypeArgument: {
			const auto& type = target->node().types.at(index);
			auto arg = object(Kind::Tuple);
			arg.s = type.name;
			arg.node().types = type.args;
			return I64(new Value(move(arg)));
		}
		default: return 0;
		}
		return 1;
	} catch (const std::exception& ex) {
		if (operation == Invoke || operation == WaitTask || operation == Method || operation == Next) *other = text(ex.what());
		return 0;
	} catch (...) { return 0; }
}

Value invokeStd(int id, const Values& args, const TypeArgs& types) {
	auto input = object(Kind::Tuple, args);
	input.node().types = types;
	Value result;
	if (!dispatch(access, id, &input, &result)) throw runtime_error(result.s);
	return result;
}
}

bool nativeMatches(const Value& value, int id) {
	return stdBridge::invokeStd(-4, {value, {Kind::Int, id}}).n != 0;
}
