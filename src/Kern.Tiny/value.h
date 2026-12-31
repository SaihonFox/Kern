#pragma once
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <algorithm>
#include <bit>
#include <charconv>
#include <string_view>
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

enum class Kind { None, Nil, Void, Bool, Char, SignedByte, Short, Int, Long, Byte, UShort, UInt, ULong,
	HalfReal, Single, Real, Text, Unit, Object, List, Array, Tuple, Func, Range, Cell, Ref,
	Duration, Date, Watch, Lock, Guard, Task, Worker, Result, Shared, Dictionary,
	Sequence, Type, Dynamic, Attribute, Method, Property, Field, Native, Span }; // Числа тегов синхронизированы с Std/Bridge.cs.
struct Sequence;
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
Value number(Kind kind, U64 n) {
	switch (kind) {
	case Kind::SignedByte: return {kind, int8_t(n)};
	case Kind::Short: return {kind, int16_t(n)};
	case Kind::Int: return {kind, int32_t(n)};
	case Kind::Byte: return {kind, uint8_t(n)};
	case Kind::UShort: return {kind, uint16_t(n)};
	case Kind::UInt: return {kind, uint32_t(n)};
	default: return {kind, I64(n)};
	}
}

bool integral(Kind k) { return k >= Kind::SignedByte && k <= Kind::ULong; }
bool fractional(Kind k) { return k >= Kind::HalfReal && k <= Kind::Real; }

// Храним дробные числа как double, с округлением в целевой формат после каждой операции.
Value real(double d, Kind kind = Kind::Real) {
	if (kind == Kind::Single) d = double(float(d));
	if (kind == Kind::HalfReal && std::isfinite(d) && d != 0) {
		if (std::abs(d) >= 65520) d = std::copysign(HUGE_VAL, d);
		else {
			int shift = std::max(-24, std::ilogb(d) - 10);
			d = std::ldexp(std::nearbyint(std::ldexp(d, -shift)), shift);
		}
	}
	return {kind, std::bit_cast<I64>(d)};
}

double decimalValue(const Value& v) {
	if (fractional(v.kind)) return std::bit_cast<double>(v.n);
	return v.kind == Kind::ULong ? double(U64(v.n)) : double(v.n);
}

struct TypeRef {
	int id;
	string name;
	std::vector<TypeRef> args;
	bool operator==(const TypeRef&) const = default;
	string canonical() const {
		string result = name;
		for (size_t i = 0; i < args.size(); ++i)
			result += (i ? ", " : "<") + args[i].canonical();
		return args.empty() ? result : result + ">";
	}
};
using TypeArgs = std::vector<TypeRef>;
#include "image.h"
#ifndef HAS_TYPES
struct EmptyArgs {};
using FrameTypes = EmptyArgs;
#else
using FrameTypes = TypeArgs;
#endif

struct Node {
	Values items;
#ifdef HAS_STD
	std::shared_ptr<void> handle;
#endif
	int guard = -1;
#ifdef HAS_SEQ
	std::shared_ptr<Sequence> sequence;
	size_t cursor = 0;
#endif
	std::vector<int> constructed;
#ifdef HAS_TYPES
	TypeArgs types;
#endif
#ifdef HAS_REFLECTION
	std::shared_ptr<Schema> schema;
#endif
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
	auto copy = object(unit.kind, move(fields), unit.n);
#ifdef HAS_TYPES
	copy.node().types = unit.node().types;
#endif
	return copy;
}

bool equal(const Value& a, const Value& b) {
	if (integral(a.kind) && integral(b.kind))
		return a.n == b.n && (a.n >= 0 || (a.kind == Kind::ULong) == (b.kind == Kind::ULong));
	if ((integral(a.kind) || fractional(a.kind)) && (integral(b.kind) || fractional(b.kind)))
		return decimalValue(a) == decimalValue(b);
	if (a.kind != b.kind || a.n != b.n) return false;
	if ((a.kind == Kind::Unit || a.kind == Kind::Tuple) && a.ref != b.ref) {
#ifdef HAS_TYPES
		if (a.node().types != b.node().types) return false;
#endif
		Values left, right;
		{ std::lock_guard lock(a.node().gate); left = a.node().items; }
		{ std::lock_guard lock(b.node().gate); right = b.node().items; }
		return std::equal(left.begin(), left.end(), right.begin(), right.end(), equal);
	}
	return a.s == b.s && a.ref == b.ref;
}

#ifdef HAS_STD
namespace stdBridge { Value invokeStd(int id, const Values& args, const TypeArgs& types = {}); }
#endif
Value invoke(int id, Values args, Value closure = {}, FrameTypes types = {});
Value call(const Value& fn, Values args = {}) {
	#ifdef HAS_STD
	if (fn.kind == Kind::Native) {
		args.insert(args.begin(), fn);
		return stdBridge::invokeStd(-3, args);
	}
#endif
	if (fn.kind != Kind::Func) throw runtime_error("Ожидалась функция");
#ifdef HAS_TYPES
	return invoke(int(fn.n), move(args), fn, fn.node().types);
#else
	return invoke(int(fn.n), move(args), fn);
#endif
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

#ifdef HAS_REAL
string realString(double x, int precision = -1, bool single = false) {
	if (std::isnan(x)) return "NaN";
	if (std::isinf(x)) return x < 0 ? "-Infinity" : "Infinity";
	char buf[1400];
	auto end = buf + sizeof(buf);
	auto result = precision < 0 ? (single ? std::to_chars(buf, end, float(x)) : std::to_chars(buf, end, x)) :
		std::to_chars(buf, end, x, std::chars_format::fixed, precision);
	if (result.ec != std::errc{}) throw runtime_error("Слишком длинное число");
	string s(buf, result.ptr);
	if (auto pos = s.find('e'); pos != string::npos) {
		int e = atoi(s.c_str() + pos + 1);
		if (e >= -4 && e < (single ? 9 : 17)) {
			auto fixed = single ? std::to_chars(buf, end, float(x), std::chars_format::fixed) :
				std::to_chars(buf, end, x, std::chars_format::fixed);
			return string(buf, fixed.ptr);
		}
		s[pos] = 'E';
	}
	return s;
}

#endif

Values valuesOf(const Value& v) {
	std::lock_guard lock(v.node().gate);
	return v.node().items;
}

string format(const Value& v, int depth = 0) {
	if (depth > 64) throw runtime_error("Слишком глубокая вложенность списка");
	switch (v.kind) {
	case Kind::ULong: return to_string(U64(v.n));
	case Kind::SignedByte: case Kind::Short: case Kind::UShort: case Kind::UInt:
	case Kind::Int: case Kind::Long: case Kind::Byte: return to_string(v.n);
#ifdef HAS_REAL
	case Kind::HalfReal: case Kind::Single: case Kind::Real: return realString(decimalValue(v), -1, v.kind == Kind::Single);
#endif
#ifdef HAS_REFLECTION
	case Kind::Type: return v.node().schema->name;
	case Kind::Dynamic: {
		auto& schema = *v.node().schema;
		auto values = valuesOf(v);
		string result = schema.name + "(";
		for (auto& f : schema.fields) {
			if (f.slot) result += ", ";
			result += f.name + "=" + format(values.at(f.slot), depth + 1);
		}
		return result + ")";
	}
#endif
	case Kind::Char: return depth ? "'" + v.s + "'" : v.s;
	case Kind::Span: return "span(" + to_string(v.n) + ")";
#ifdef HAS_STD
	case Kind::Native: return stdBridge::invokeStd(-2, {v}).s;
#endif
	case Kind::Text: return depth ? quotedText(v.s) : v.s;
	case Kind::Bool: return v.n ? "true" : "false";
	case Kind::Nil: return "nil";
	case Kind::None: return "none";
	case Kind::Void: return "void";
#ifdef HAS_TIME
	case Kind::Duration: return durationText(v.n);
	case Kind::Date: return dateText(v.n, "yyyy-MM-ddTHH:mm:ss.fffZ");
#endif
	case Kind::Object: case Kind::Unit: {
		auto& shape = shapes[v.n];
		string result = string(shape.name) + "(";
		auto items = valuesOf(v);
		bool first = true;
		for (size_t i = 0; i < items.size(); ++i) {
			auto name = fields[shape.start + i];
			if (!name) continue;
			if (!first) result += ", ";
			first = false;
			result += string(name) + "=" + format(items[i], depth + 1);
		}
		return result + ")";
	}
	case Kind::Array: case Kind::Tuple: case Kind::List: case Kind::Dictionary: {
		auto items = valuesOf(v);
		bool dict = v.kind == Kind::Dictionary;
		bool tuple = v.kind == Kind::Tuple;
		string result = dict ? "{" : tuple ? "(" : "[";
		for (size_t i = 0; i < items.size(); ++i) {
			if (i) result += dict && i % 2 ? ": " : ", ";
			result += format(items[i], depth + 1);
		}
		return result + (dict ? "}" : tuple ? ")" : "]");
	}
	default: throw runtime_error("--tiny: вывод этого типа не поддерживается");
	}
}
