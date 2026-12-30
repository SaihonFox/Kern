#pragma once

// Те же порядковые номера примитивов и формулы, что в KValueMath.StructuralHash64.
static_assert(int(Kind::Char) == 4 && int(Kind::Text) == 16);
constexpr U64 hashSeed = 14695981039346656037ULL;
U64 mix(U64 state, U64 value) {
	U64 x = state ^ (value + 0x9E3779B97F4A7C15ULL);
	x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9ULL;
	x = (x ^ (x >> 27)) * 0x94D049BB133111EBULL;
	return x ^ (x >> 31);
}

U64 stringHash(const string& s) {
	U64 h = hashSeed;
	for (wchar_t c : wide(s)) h = (h ^ c) * 1099511628211ULL;
	return h;
}

string typeName(const Value& v) {
	return TypeRef{int(v.n), shapes[v.n].full, v.node().types}.canonical();
}

bool byFields(const Value& v, bool fields) {
	return v.kind == Kind::Unit || (fields && v.kind == Kind::Object);
}

U64 valueHash(const Value& v, bool fields = false) {
	if (v.kind == Kind::Text) return mix(stringHash(v.s), U64(v.kind));
	if (v.kind == Kind::Tuple || byFields(v, fields)) {
		auto items = valuesOf(v);
		U64 h = mix(v.kind == Kind::Tuple ? hashSeed : stringHash(typeName(v)), items.size());
		for (auto& item : items) h = mix(h, valueHash(item));
		return h;
	}
	if (v.ref) return mix(hashSeed, uintptr_t(v.ref.get()));
	return mix(U64(v.kind), v.n);
}

template<class T> int order(const T& a, const T& b) { return (a > b) - (a < b); }

int compare(const Value& a, const Value& b, bool fields = false) {
	if ((byFields(a, fields) && byFields(b, fields)) || (a.kind == Kind::Tuple && b.kind == Kind::Tuple)) {
		if (a.kind != Kind::Tuple) {
			int result = order(wide(typeName(a)), wide(typeName(b)));
			if (result) return result;
		}
		auto x = valuesOf(a), y = valuesOf(b);
		for (size_t i = 0; i < std::min(x.size(), y.size()); ++i) {
			int result = compare(x[i], y[i]);
			if (result) return result;
		}
		return order(x.size(), y.size());
	}
	if (a.ref && b.ref) return order(a.ref, b.ref);
	if (integral(a.kind) && integral(b.kind)) {
		if (a.kind == Kind::ULong && b.kind == Kind::ULong) return order(U64(a.n), U64(b.n));
		if (a.kind == Kind::ULong && a.n < 0 && b.kind != Kind::ULong) return 1;
		if (b.kind == Kind::ULong && b.n < 0 && a.kind != Kind::ULong) return -1;
		return order(a.n, b.n);
	}
	if ((integral(a.kind) || fractional(a.kind)) && (integral(b.kind) || fractional(b.kind)))
		return order(decimalValue(a), decimalValue(b));
	if (a.kind != b.kind) return order(a.kind, b.kind);
	if (a.kind == Kind::Text) return order(wide(a.s), wide(b.s));
	return order(a.n, b.n);
}

Value derive(Native key, const Values& args) {
	auto& v = args.at(0);
	if (key == slots_mix) return number(Kind::ULong, mix(v.n, args.at(1).n));
	if (!byFields(v, true)) throw runtime_error("derive: ожидался экземпляр типа");
	auto& shape = shapes[v.n];
	switch (key) {
	case slots_count: return {Kind::Int, fieldCounts[v.n]};
	case slots_name: return text(shape.name);
	case slots_seed: return number(Kind::ULong, stringHash(typeName(v)));
	case slots_order: return {Kind::Int, order(wide(typeName(v)), wide(typeName(args.at(1))))};
	case slots_compare: return {Kind::Int, compare(load(v, args.at(2).n), load(args.at(1), args.at(2).n))};
	}
	auto i = args.at(1).n;
	auto field = load(v, i);
	if (key == slots_digest) return number(Kind::ULong, valueHash(field));
	if (key == slots_repr) return text(format(field, 1));
	auto name = fields[shape.start + i];
	return text(name ? name : "");
}
