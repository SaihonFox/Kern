#pragma once
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <algorithm>
#include <chrono>
#include <thread>
#include <cmath>
#include <cstdio>
#include <future>
#include <memory>
#include <mutex>
#include <condition_variable>
#include <stdexcept>
#include <string>
#include <vector>

using I64 = int64_t;
using U64 = uint64_t;
using std::string;
using std::to_string;
using std::move;
using std::runtime_error;

enum class Kind { None, Nil, Void, Bool, Int, Long, Text, Char, Unit, Object, List, Func, Range, Cell,
	Duration, Date, Watch, Lock, Guard, Task, Worker, Result, Shared, Dictionary };
struct Node;
struct Value {
	Kind kind = Kind::None;
	I64 n = 0;
	string s;
	std::shared_ptr<Node> ref;
	Node& node() const {
		if (!ref) throw runtime_error("Ожидался объект");
		return *ref;
	}
};
using Values = std::vector<Value>;
Value text(string s, Kind kind = Kind::Text) { return {kind, 0, move(s)}; }
Value boolean(bool b) { return {Kind::Bool, b}; }
Value number(Kind kind, U64 n) { return {kind, kind == Kind::Int ? int32_t(n) : I64(n)}; }

#include "image.h"

struct Node {
	Values items;
#ifdef HAS_THREADS
	std::recursive_mutex gate;
	std::condition_variable_any changed;
	int readers = 0;
	int writers = 0;
	std::thread::id ownerThread;
	std::shared_future<Value> task;
	std::once_flag released;
	int mode = 0;
	void release() {
		std::call_once(released, [&] {
			auto& owner = items.at(0).node();
			std::lock_guard lock(owner.gate);
			if (mode == rw_lock_read) --owner.readers;
			else if (!--owner.writers) owner.ownerThread = {};
			owner.changed.notify_all();
		});
	}
	~Node() { if (mode) release(); }
#else
	struct NoLock { void lock() {} void unlock() {} } gate;
#endif
};

Value object(Kind kind, Values items = {}, I64 n = 0) {
	Value v{kind, n};
	v.ref = std::make_shared<Node>();
	v.ref->items = move(items);
	return v;
}

Value copyUnit(const Value& unit) {
	Values fields;
	{ std::lock_guard lock(unit.node().gate); fields = unit.node().items; }
	for (auto& field : fields)
		if (field.kind == Kind::Unit) field = copyUnit(field);
	return object(Kind::Unit, move(fields), unit.n);
}

bool equal(const Value& a, const Value& b) {
	if ((a.kind == Kind::Int || a.kind == Kind::Long) && (b.kind == Kind::Int || b.kind == Kind::Long))
		return a.n == b.n;
	if (a.kind != b.kind || a.n != b.n) return false;
	if (a.kind == Kind::Unit && a.ref != b.ref) {
		Values left, right;
		{ std::lock_guard lock(a.node().gate); left = a.node().items; }
		{ std::lock_guard lock(b.node().gate); right = b.node().items; }
		return std::equal(left.begin(), left.end(), right.begin(), right.end(), equal);
	}
	return a.s == b.s && a.ref == b.ref;
}

Value invoke(int id, Values args, Value closure = {});
Value call(const Value& fn, Values args = {}) {
	if (fn.kind != Kind::Func) throw runtime_error("Ожидалась функция");
	return invoke(int(fn.n), move(args), fn);
}

#ifdef HAS_TIME
#include "time_api.h"
#endif

string quotedText(const string& s) {
	string out = "\"";
	for (char c : s) {
		switch (c) {
		case '\n': out += "\\n"; break;
		case '\t': out += "\\t"; break;
		case '\r': out += "\\r"; break;
		case '\\': case '"': out += '\\'; [[fallthrough]];
		default: out += c;
		}
	}
	return out + '"';
}

string format(const Value& v, int depth = 0) {
	if (depth > 64) throw runtime_error("Слишком глубокая вложенность списка");
	switch (v.kind) {
	case Kind::Int: case Kind::Long: return to_string(v.n);
	case Kind::Char: return depth ? "'" + v.s + "'" : v.s;
	case Kind::Text: return depth ? quotedText(v.s) : v.s;
	case Kind::Bool: return v.n ? "true" : "false";
	case Kind::Nil: return "nil";
	case Kind::None: return "none";
	case Kind::Void: return "void";
#ifdef HAS_TIME
	case Kind::Duration: return durationText(v.n);
	case Kind::Date: return dateText(v.n, "yyyy-MM-ddTHH:mm:ss.fffZ");
#endif
	case Kind::List: {
		Values items;
		{ std::lock_guard lock(v.node().gate); items = v.node().items; }
		string result = "[";
		for (auto& item : items) {
			if (result.size() > 1) result += ", ";
			result += format(item, depth + 1);
		}
		return result + "]";
	}
	default: throw runtime_error("--tiny: вывод этого типа не поддерживается");
	}
}
