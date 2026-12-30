#pragma once
#include <unordered_map>

struct MemoKey {
	int id;
	Values args;
	bool operator==(const MemoKey& other) const {
		return id == other.id && std::equal(args.begin(), args.end(), other.args.begin(), other.args.end(),
			[](const Value& a, const Value& b) { return a.kind == b.kind && a.n == b.n && equal(a, b); });
	}
};

struct MemoHash {
	size_t operator()(const MemoKey& key) const {
		U64 hash = key.id;
		for (auto& arg : key.args) hash = mix(hash, valueHash(arg));
		return hash;
	}
};

Value memoized(int id, Values args, Value closure, FrameTypes types) {
	static std::unordered_map<MemoKey, Value, MemoHash> cache;
	static std::mutex gate;
	MemoKey key{id, args};
	{
		std::lock_guard lock(gate);
		auto it = cache.find(key);
		if (it != cache.end()) return it->second.kind == Kind::Unit ? copyUnit(it->second) : it->second;
	}
	// Вызов может обратиться к этой же функции рекурсивно.
	auto result = Frame(functions[id], move(args), move(closure), move(types)).run();
	std::lock_guard lock(gate);
	cache.emplace(move(key), result.kind == Kind::Unit ? copyUnit(result) : result);
	return result;
}
